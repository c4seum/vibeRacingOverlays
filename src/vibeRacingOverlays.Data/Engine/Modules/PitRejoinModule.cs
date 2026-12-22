using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>What a stop consists of: the widget's settings.</summary>
    public struct PitPlan
    {
        /// <summary>Seconds the pit lane costs without standing still; only used until one is measured (or when UseMeasured is off).</summary>
        public double LaneLoss;
        public bool UseMeasured;
        public bool Refuel;
        /// <summary>Litres per second.</summary>
        public double FillRate;
        public bool Tires;
        public double TireTime;
        /// <summary>Tires are changed while the car is refuelled: the longest of the two counts, not the sum.</summary>
        public bool Together;
    }

    public enum LossSource { Setting, Own, Others }

    /// <summary>Why there is no forecast (the widget then shows "-").</summary>
    public enum NoForecast { None, NoData, NotRacing, Caution, NoFuelUse, NoPitLane }

    /// <summary>A car near the player at the moment he leaves the pits.</summary>
    public sealed class RejoinCar
    {
        public string Number = "";
        public uint ClassColor;
        /// <summary>1 = the fastest class.</summary>
        public int ClassRank;
        public bool OwnClass;
        /// <summary>Seconds, + = ahead of the player on track.</summary>
        public double Gap;
        /// <summary>+1 = a lap ahead of the player, -1 = a lap down (races only).</summary>
        public int Laps;
    }

    public sealed class RejoinForecast
    {
        public NoForecast Missing;
        public bool Valid { get { return Missing == NoForecast.None; } }
        /// <summary>The pit lane loss that counts, also without a forecast.</summary>
        public double LaneLoss;
        public LossSource Source;
        /// <summary>Seconds still to stand still, and all time still to lose (in the pit lane: what is left of it).</summary>
        public double Standing, Loss;
        /// <summary>Position in class after the stop; 0 = none (practice, qualifying).</summary>
        public int Position;
        /// <summary>The nearest car in front and behind at the pit exit, any class; null = nobody.</summary>
        public RejoinCar Ahead, Behind;
        /// <summary>Everybody within half a minute, from behind to ahead.</summary>
        public List<RejoinCar> Near = new List<RejoinCar>();
    }

    /// <summary>
    /// Result of <see cref="PitRejoinModule"/>: everything that doesn't depend on settings. <see cref="Forecast"/> does the
    /// last step, because two widgets can have different plans for the stop.
    /// </summary>
    public sealed class PitRejoinInfo
    {
        public static readonly PitRejoinInfo Empty = new PitRejoinInfo();

        internal struct Runner
        {
            public CarInfo Car;
            public int Rank;
            public bool OwnClass;
            /// <summary>Laps, where the fraction is the share of the lap time and not of the distance.</summary>
            public double Phase;
            public double Pace;
            /// <summary>Doesn't move: retired, towed, or parked in the pits.</summary>
            public bool Fixed;
            /// <summary>In the pit lane: the share of the lane still to do, and whether it still has to stop.</summary>
            public bool InLane;
            /// <summary>In the pit lane at a place that says nothing (its entry and exit aren't known yet): counts for the position, not as traffic.</summary>
            public bool Unsure;
            public double LaneLeft;
            public bool StopAhead;
            public double Stood;
        }

        const double NearRange = 30;
        /// <summary>The parts of the loss before the entry (braking) and after the exit (getting up to speed), as long as they aren't measured.</summary>
        const double HeadShare = 0.05, TailShare = 0.12;

        internal NoForecast Missing = NoForecast.NoData;
        internal Runner[] Runners = new Runner[0];
        internal bool Race;
        internal double Phase, Pace, ToExit;
        internal double Measured, MeasuredHead, MeasuredTail;
        internal LossSource MeasuredBy;
        internal double FuelStop, FuelNow;   // litres to add in the whole stop, and still now; NaN = unknown

        /// <summary>The player is in the pit lane: the forecast counts from here.</summary>
        public bool InLane { get; internal set; }
        internal double LaneLeft = 1, Stood;
        internal bool StopAhead = true;

        static double Standing(in PitPlan p, double litres, double all, double stood)
        {
            double rate = Math.Max(0.1, p.FillRate);
            double fuel = p.Refuel ? litres / rate : 0;
            if (!p.Tires) return fuel;
            // one after the other: only what was stood longer than the refuelling took went into the tires
            if (!p.Together && p.Refuel) return fuel + Math.Max(0, p.TireTime - Math.Max(0, stood - Math.Max(0, all - litres) / rate));
            return Math.Max(fuel, Math.Max(0, p.TireTime - stood));
        }

        public RejoinForecast Forecast(in PitPlan plan)
        {
            var f = new RejoinForecast { Missing = Missing, LaneLoss = plan.LaneLoss, Source = LossSource.Setting };
            if (plan.UseMeasured && Measured > 0) { f.LaneLoss = Measured; f.Source = MeasuredBy; }
            bool set = f.Source == LossSource.Setting;
            double tail = set ? f.LaneLoss * TailShare : MeasuredTail, inLane = f.LaneLoss - tail - (set ? f.LaneLoss * HeadShare : MeasuredHead);
            if (f.Missing == NoForecast.None && plan.Refuel && StopAhead && double.IsNaN(FuelNow)) f.Missing = NoForecast.NoFuelUse;
            if (!f.Valid) return f;

            f.Standing = StopAhead ? Standing(plan, FuelNow, FuelStop, Stood) : 0;
            f.Loss = (InLane ? tail + inLane * LaneLeft : f.LaneLoss) + f.Standing;
            // other cars in the pits: nobody knows what they take, so as much as the player
            double all = double.IsNaN(FuelStop) ? 0 : FuelStop, theirs = Standing(plan, all, all, 0);

            double at = ToExit + f.Loss, me = Phase + ToExit / Pace;
            int ahead = 0;
            foreach (var r in Runners)
            {
                double wait = (r.InLane ? tail + inLane * r.LaneLeft : 0) + (r.StopAhead ? Math.Max(0, theirs - r.Stood) : 0);
                double phase = r.Fixed ? r.Phase : r.Phase + Math.Max(0, at - wait) / r.Pace;
                if (r.OwnClass && phase > me) ahead++;
                if (r.Fixed || r.Unsure || at < wait) continue;   // still in the pits then: no traffic
                double diff = phase - me, rel = diff - Math.Round(diff);
                // the car behind drives the gap: a slower or faster class closes it in its own time
                double gap = rel > 0 ? rel * Pace : rel * r.Pace;
                bool first = rel > 0 ? f.Ahead == null || gap < f.Ahead.Gap : f.Behind == null || gap > f.Behind.Gap;
                if (!first && Math.Abs(gap) > NearRange) continue;
                var c = new RejoinCar
                {
                    Number = r.Car.Number, ClassColor = r.Car.ClassColor, ClassRank = r.Rank, OwnClass = r.OwnClass,
                    Gap = gap, Laps = Race ? (int)Math.Round(diff) : 0,
                };
                if (first) { if (rel > 0) f.Ahead = c; else f.Behind = c; }
                if (Math.Abs(gap) <= NearRange) f.Near.Add(c);
            }
            f.Near.Sort((a, b) => a.Gap.CompareTo(b.Gap));
            f.Position = Race ? ahead + 1 : 0;
            return f;
        }
    }

    /// <summary>What is kept per track: where the pit lane is, and what it costs per car.</summary>
    public sealed class PitLaneFile
    {
        public List<double> Entry = new List<double>(), Exit = new List<double>();
        public Dictionary<string, PitLaneCar> Cars = new Dictionary<string, PitLaneCar>();
    }

    public sealed class PitLaneCar
    {
        /// <summary>The last stops: seconds lost without standing still.</summary>
        public List<PitLaneStop> Own = new List<PitLaneStop>(), Others = new List<PitLaneStop>();
    }

    public struct PitLaneStop
    {
        /// <summary>Seconds, and the parts of them before the entry and after the exit.</summary>
        public double Loss, Head, Tail;
    }

    /// <summary>
    /// Where does the player come out if he stops now? Stopping costs the pit lane loss (measured, see
    /// <see cref="PitStopMeter"/>) plus the time standing still. Everybody else drives on at his own pace until the player
    /// is at the pit exit; who is near then is traffic, and who is ahead in class makes the position.
    /// </summary>
    public sealed class PitRejoinModule : EngineModule
    {
        const int KeepOwn = 5, KeepOthers = 9, KeepPlaces = 9;
        /// <summary>One stop of another driver can be anything (damage, a slow in lap); three of the same class agree or the median drops the odd one.</summary>
        const int OthersNeeded = 3;
        /// <summary>The same amount the Fuel calculator adds by default.</summary>
        const double FuelMargin = 0.5;
        /// <summary>Standing this long in the box isn't a pit stop any more: repairs or gone.</summary>
        const double Parked = 120;

        PitStopMeter[] meters = NewMeters();
        PitLaneFile file = new PitLaneFile();
        PitLaneCar mine = new PitLaneCar();
        string track, car;

        static PitStopMeter[] NewMeters()
        {
            var m = new PitStopMeter[TelemetryState.MaxCars];
            for (int i = 0; i < m.Length; i++) m[i] = new PitStopMeter();
            return m;
        }

        // the pit lane of the track doesn't change with the session: what was measured stays (Load looks at the track)
        public override void Reset() { meters = NewMeters(); }

        SessionInfo loadedFor;

        void Load(SessionInfo session, DriverEntry me)
        {
            if (session == loadedFor) return;
            loadedFor = session;
            string t = session.TrackName + " " + session.TrackConfig, c = me.CarPath;
            if (t != track)
            {
                track = t; car = null;
                file = Store != null ? Store.Load<PitLaneFile>("pitlane " + t) ?? new PitLaneFile() : new PitLaneFile();
                // a file somebody edited: never null
                file.Entry ??= new List<double>(); file.Exit ??= new List<double>(); file.Cars ??= new Dictionary<string, PitLaneCar>();
            }
            if (c == car) return;
            car = c;
            if (!file.Cars.TryGetValue(c, out mine) || mine == null) file.Cars[c] = mine = new PitLaneCar();
            mine.Own ??= new List<PitLaneStop>(); mine.Others ??= new List<PitLaneStop>();
        }

        void Save() { if (Store != null) Store.Save("pitlane " + track, file); }

        static void Keep<T>(List<T> list, T v, int max)
        {
            list.Add(v);
            while (list.Count > max) list.RemoveAt(0);
        }

        static double Median(IEnumerable<double> list)
        {
            var s = list.OrderBy(x => x).ToList();
            if (s.Count == 0) return double.NaN;
            return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
        }

        /// <summary>Median of places on the lap, which can lie on both sides of the line. NaN = none.</summary>
        static double Place(List<double> list)
        {
            if (list.Count == 0) return double.NaN;
            double first = list[0], m = first + Median(list.Select(p => p - first - Math.Round(p - first)));
            return m - Math.Floor(m);
        }

        static double Wrap(double v) { return v - Math.Floor(v); }

        const SessionFlags CautionFlags = SessionFlags.Caution | SessionFlags.CautionWaving;

        public override void Track(TelemetryState s, SessionInfo session)
        {
            int p = s.PlayerCarIdx >= 0 ? s.PlayerCarIdx : session.DriverCarIdx;
            DriverEntry me;
            if (!session.Drivers.TryGetValue(p, out me)) return;
            Load(session, me);
            double metres = session.TrackLengthKm > 0 ? session.TrackLengthKm * 1000 : 5000;
            // behind the pace car and after the flag nobody drives at race pace
            bool slow = (s.SessionFlags & CautionFlags) != 0 || s.SessionState == SessionState.ParadeLaps || s.SessionState >= SessionState.Checkered;
            bool save = false;
            foreach (var d in session.Drivers.Values)
            {
                int i = d.CarIdx;
                if (i < 0 || i >= meters.Length || d.IsPaceCar || d.IsSpectator || i == session.PaceCarIdx) continue;
                var m = meters[i];
                bool own = i == p;
                bool spoiled = slow || (s.CarIdxSessionFlags[i] & (int)SessionFlags.Repair) != 0;
                // the player's own car says more: damage that is being repaired, a tow, out of the car
                if (own) spoiled |= (s.Car.Warnings & (EngineWarnings.MandatoryRepair | EngineWarnings.OptionalRepair)) != 0 || s.PlayerCarTowTime > 0 || !s.IsOnTrack;
                m.Update(s.SessionTime, s.CarIdxLapDistPct[i], s.CarIdxOnPitRoad[i], s.CarIdxTrackSurface[i], spoiled, metres);

                if (!double.IsNaN(m.SawEntry)) { save |= file.Entry.Count == 0; Keep(file.Entry, Math.Round(m.SawEntry, 5), KeepPlaces); }
                if (!double.IsNaN(m.SawExit)) { save |= file.Exit.Count == 0; Keep(file.Exit, Math.Round(m.SawExit, 5), KeepPlaces); }
                if (!double.IsNaN(m.SawLoss) && d.CarClassId == me.CarClassId)
                {
                    Keep(own ? mine.Own : mine.Others, new PitLaneStop { Loss = Math.Round(m.SawLoss, 2), Head = Math.Round(m.SawHead, 2), Tail = Math.Round(m.SawTail, 2) }, own ? KeepOwn : KeepOthers);
                    save = true;
                }
            }
            if (save) Save();
        }

        /// <summary>The share of the lap time at a place on the lap: cars don't drive every part equally fast. Straight without a clean lap yet.</summary>
        static double Share(float[] lap, double pct)
        {
            if (lap == null) return pct;
            double at = Math.Max(0, Math.Min(1, pct)) * PitStopMeter.Bins;
            int i = Math.Min(PitStopMeter.Bins - 1, (int)at);
            return (lap[i] + (lap[i + 1] - lap[i]) * (at - i)) / lap[PitStopMeter.Bins];
        }

        double PaceOf(CarInfo c, double classLap)
        {
            double pace = c.PaceLap > 0 ? c.PaceLap : meters[c.CarIdx].RefLap;
            return pace > 0 ? pace : classLap > 0 ? classLap : 90;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            var info = new PitRejoinInfo { Race = snap.IsRace };
            snap.PitRejoin = info;
            var stops = mine.Own.Count > 0 ? mine.Own : mine.Others.Count >= OthersNeeded ? mine.Others : null;
            if (stops != null)
            {
                info.Measured = Median(stops.Select(x => x.Loss));
                info.MeasuredHead = Median(stops.Select(x => x.Head));
                info.MeasuredTail = Median(stops.Select(x => x.Tail));
                info.MeasuredBy = stops == mine.Own ? LossSource.Own : LossSource.Others;
            }

            var p = snap.Player;
            if (p == null || !p.InWorld || p.Towing || snap.PlayerClass == null) return;
            if (snap.IsRace && s.SessionState != SessionState.Racing) { info.Missing = NoForecast.NotRacing; return; }
            if (s.SessionState >= SessionState.Checkered) { info.Missing = NoForecast.NotRacing; return; }
            if ((s.SessionFlags & CautionFlags) != 0) { info.Missing = NoForecast.Caution; return; }   // the field bunches up: gaps at race pace mean nothing

            var me = meters[p.CarIdx];
            float[] lap = me.Ref;
            for (int i = 0; lap == null && i < meters.Length; i++) lap = meters[i].Ref;
            double entry = Place(file.Entry), exit = Place(file.Exit);
            bool known = !double.IsNaN(entry) && !double.IsNaN(exit);
            double lane = known ? Wrap(exit - entry) : 0;
            if (lane > 0.5) known = false;

            info.Pace = PaceOf(p, snap.PlayerClass.EstLapTime);
            info.Phase = PhaseOf(p, lap);
            info.InLane = p.OnPitRoad;
            double toEntry = 0;
            if (p.OnPitRoad)
            {
                if (!known) { info.Missing = NoForecast.NoPitLane; return; }
                info.LaneLeft = LaneLeft(p.LapDistPct, entry, lane, 1);
                double d = Wrap(Share(lap, exit) - Share(lap, Wrap(p.LapDistPct)));
                info.ToExit = d > 0.5 ? 0 : d * info.Pace;
                // from the box without driving in: after a tow the stop is still to come; between the runs of a practice there is none
                info.StopAhead = me.Stopped ? me.Standing : me.Entered || snap.IsRace && me.Standing;
                if (!me.Entered && !snap.IsRace) info.StopAhead = false;
                info.Stood = me.Stopped ? me.Stood : 0;
            }
            else
            {
                // until the pit lane has been seen: the pit box, or the line
                double e = !double.IsNaN(exit) ? exit : snap.PitBoxPct >= 0 ? snap.PitBoxPct : 0;
                double d = Wrap(Share(lap, Wrap(e)) - Share(lap, Wrap(p.LapDistPct)));
                // past the entry: the next chance is a lap later
                if (known && Wrap(p.LapDistPct - entry) < lane) d += 1;
                info.ToExit = d * info.Pace;
                toEntry = !double.IsNaN(entry) ? Wrap(entry - p.LapDistPct) : 1 - Wrap(p.LapDistPct);
            }

            var f = snap.Fuel;
            if (!snap.IsRace) info.FuelStop = info.FuelNow = 0;   // no race distance to refuel for
            else
            {
                // the amount of the last line, like the Fuel calculator: it doesn't move all lap. In the pits it counts down
                info.FuelStop = ToAdd(f.AtLine ?? f, f, toEntry);
                info.FuelNow = p.OnPitRoad ? ToAdd(f, f, 0) : info.FuelStop;
            }

            var runners = new List<PitRejoinInfo.Runner>(snap.Cars.Count);
            for (int k = 0; k < snap.Classes.Count; k++)
            {
                var cs = snap.Classes[k];
                foreach (var c in cs.Cars)
                {
                    if (c.IsPlayer) continue;
                    var m = meters[c.CarIdx];
                    var r = new PitRejoinInfo.Runner
                    {
                        Car = c, Rank = k + 1, OwnClass = cs == snap.PlayerClass, Pace = PaceOf(c, cs.EstLapTime), Phase = PhaseOf(c, lap),
                        Fixed = !c.InWorld || c.Towing,
                    };
                    if (!r.Fixed && c.OnPitRoad)
                    {
                        double left = known ? LaneLeft(c.LapDistPct, entry, lane, -1) : -1;
                        // in the box outside a race: nobody knows when it leaves
                        if (m.Stood > Parked || !snap.IsRace && (c.InPitStall || m.Standing)) r.Fixed = true;
                        r.InLane = true;
                        r.Unsure = left < 0;
                        r.LaneLeft = left < 0 ? 1 : left;
                        r.StopAhead = m.Stopped ? m.Standing : m.Entered || m.Standing;
                        r.Stood = m.Stopped ? m.Stood : 0;
                    }
                    runners.Add(r);
                }
            }
            info.Runners = runners.ToArray();
            info.Missing = NoForecast.None;
        }

        static double PhaseOf(CarInfo c, float[] lap)
        {
            double whole = Math.Floor(c.Progress);
            return whole + Share(lap, c.Progress - whole);
        }

        /// <summary>The share of the pit lane that is still ahead; <paramref name="outside"/> when the car isn't between its entry and exit.</summary>
        static double LaneLeft(double pct, double entry, double lane, double outside)
        {
            double done = Wrap(pct - entry);
            if (done > 0.98) return 1;   // a car's place at the entry differs by a frame
            if (done > lane) return done < lane + 0.02 ? 0 : outside;
            return 1 - done / lane;
        }

        /// <summary>Litres to add to finish, never more than fits in the tank by then; NaN = no fuel use or race distance yet.</summary>
        static double ToAdd(FuelInfo f, FuelInfo live, double lapsToPit)
        {
            double per = f.AvgPerLap > 0 ? f.AvgPerLap : f.PreviousAvgPerLap;
            if (per <= 0 || f.LapsToGo < 0) return double.NaN;
            double add = f.Refuel(per, FuelMargin);
            if (live.MaxFuel > 0) add = Math.Min(add, Math.Max(0, live.MaxFuel - Math.Max(0, live.Level - lapsToPit * per)));
            return add;
        }
    }
}
