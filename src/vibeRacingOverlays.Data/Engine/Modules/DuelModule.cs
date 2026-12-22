using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Which car the duel is with: the car ahead or behind in the class, or the one of those two that is closest.</summary>
    public enum DuelTarget { Closest, Ahead, Behind }

    /// <summary>A lap time in the duel. 0 = not known.</summary>
    public struct DuelLapTime
    {
        public double Seconds;
        /// <summary>(Partly) driven in the pit lane: no lap time to compare.</summary>
        public bool Pit;
    }

    /// <summary>One lap of both. In a race the same lap; in practice and qualifying each car's own (last, the one before...).</summary>
    public struct DuelLap
    {
        /// <summary>Lap number, race only; 0 = no such lap.</summary>
        public int Lap;
        public DuelLapTime Mine, Theirs;
    }

    /// <summary>When the car behind reaches the car ahead.</summary>
    public enum DuelCatch { Unknown, Lap, Now, TooLate }

    /// <summary>The player against one car.</summary>
    public sealed class DuelCar
    {
        /// <summary>-1 = there is no car on this side.</summary>
        public int CarIdx = -1;
        /// <summary>The side: true = the car ahead of the player.</summary>
        public bool Ahead;
        /// <summary>Race: seconds between the two on track. Practice and qualifying: the difference between their fastest laps. Null = unknown.</summary>
        public double? Gap;
        /// <summary>Whole laps between the two (race).</summary>
        public int LapsApart;
        /// <summary>Seconds the player won (+) or lost (-) on the car over the last 3 and 5 laps, measured at the line; null = not that many clean laps in a row.</summary>
        public double? Gain3, Gain5;
        public DuelCatch Catch;
        /// <summary>The lap on which it happens (<see cref="DuelCatch.Lap"/>).</summary>
        public int CatchLap;
        /// <summary>The newest first, always <see cref="DuelModule.LapsShown"/>.</summary>
        public DuelLap[] Laps = new DuelLap[DuelModule.LapsShown];
    }

    /// <summary>Result of <see cref="DuelModule"/>: the fight with the car ahead or behind.</summary>
    public sealed class DuelInfo
    {
        public static readonly DuelInfo Empty = new DuelInfo();
        public DuelCar Ahead = new DuelCar { Ahead = true }, Behind = new DuelCar();
        public bool ClosestIsAhead = true;

        public DuelCar For(DuelTarget t) { return t == DuelTarget.Ahead || t == DuelTarget.Closest && ClosestIsAhead ? Ahead : Behind; }
    }

    /// <summary>
    /// Times every car over the start / finish line. The gap at the line, once a lap, says who is quicker without the
    /// noise of the live gap (which breathes with every corner). The laps of all cars are kept, so a new opponent has a
    /// trend of its own right away and nothing of the previous one is in it.
    /// </summary>
    public sealed class DuelModule : EngineModule
    {
        public const int LapsShown = 5;

        const int Kept = 16;              // laps per car
        const int Points = 100;           // timing points per lap for the live gap, like RaceEngine
        const double Hole = 1;            // seconds without data: the car wasn't followed, so the lap isn't clean
        const double OfficialWithin = 10; // iRacing writes the lap time shortly after the line
        const double SameLap = 0.25;      // our time and iRacing's are the same lap when they are this close
        const double GoneAfter = 20;      // a car that left stays the opponent this long (a short connection loss)
        const double Caught = 0.5;        // right behind: as close as cars follow each other
        const double Loose = 1;           // and not any more from here on
        const double SwitchBy = 0.5, SwitchAfter = 3;   // Closest: the other car has to be this much closer for this long

        sealed class Car
        {
            public double At = double.NaN;      // time of the last frame it was in the world
            public float Pct;
            /// <summary>The lap being driven. Read halfway a lap: at the line the lap counter and the distance don't change in the same frame.</summary>
            public int Lap = -1;
            public bool Pit, Dirty;             // of the lap being driven
            public float Official;
            public int Waiting = -1;            // this lap waits for iRacing's time
            public int Newest = -1;
            public bool Finished;

            readonly int[] lapOf = new int[Kept];
            readonly double[] end = new double[Kept], time = new double[Kept];
            readonly bool[] pit = new bool[Kept], clean = new bool[Kept];
            readonly int[] pointOf = new int[Points];
            readonly double[] pointAt = new double[Points];
            public int Point = -1;

            public Car() { Clear(); }

            void Clear()
            {
                Array.Fill(lapOf, -1);
                Array.Fill(pointOf, -1);
                Newest = Point = Waiting = -1;
            }

            public bool Has(int lap) { return lap >= 0 && lapOf[lap % Kept] == lap; }
            public double End(int lap) { return end[lap % Kept]; }
            /// <summary>Counts for the trend: driven from line to line on the track, not the first lap of a race.</summary>
            public bool Clean(int lap) { return Has(lap) && Has(lap - 1) && clean[lap % Kept] && lap >= 2; }
            public DuelLapTime Time(int lap) { return Has(lap) ? new DuelLapTime { Seconds = time[lap % Kept], Pit = pit[lap % Kept] } : default; }

            void Cross(double t)
            {
                if (Lap <= Newest) Clear();   // the counter went back: another race
                int i = Lap % Kept;
                double before = Has(Lap - 1) ? End(Lap - 1) : double.NaN;
                lapOf[i] = Lap; end[i] = t; pit[i] = Pit; clean[i] = !Dirty && !Pit;
                time[i] = double.IsNaN(before) ? 0 : t - before;
                Newest = Waiting = Lap;
            }

            public void Update(double t, float pct, int lap, bool onPit, bool caution, float official, bool checkered)
            {
                double dt = t - At;
                if (!(dt <= Hole)) { Lap = -1; Point = -1; Dirty = true; }
                else if (Pct > 0.9f && pct < 0.1f && 1 - Pct + pct < 0.03 + 0.1 * dt)   // further than a car can drive: a reset to the pit box
                {
                    if (Lap >= 0 && !Finished)
                    {
                        // the moment between the two frames at which it was on the line
                        double left = 1 - Pct;
                        Cross(t - dt + dt * left / Math.Max(1e-6, left + pct));
                        Finished = checkered;
                    }
                    if (Lap >= 0) Lap++;
                    Pit = Dirty = false;
                }
                else if (Math.Abs(pct - Pct) > 0.1f) { Lap = -1; Point = -1; Dirty = true; }   // a reset or a tow, or backwards over the line
                At = t; Pct = pct;
                if (pct > 0.1f && pct < 0.9f) Lap = lap >= 0 ? lap : -1;
                Pit |= onPit;
                Dirty |= caution;

                if (official != Official)
                {
                    Official = official;
                    if (Waiting >= 0 && official > 0 && t - End(Waiting) < OfficialWithin)
                    {
                        int i = Waiting % Kept;
                        if (time[i] <= 0 || Math.Abs(time[i] - official) < SameLap) { time[i] = official; Waiting = -1; }
                    }
                }

                if (Lap < 0) return;
                int point = Lap * Points + Math.Min(Points - 1, (int)(pct * Points));
                if (point == Point) return;
                // only points it really drove past: not the one it was at when we started looking
                if (Point >= 0 && point > Point && point - Point <= 10)
                    for (int k = Point + 1; k <= point; k++) { pointOf[k % Points] = k; pointAt[k % Points] = t; }
                Point = point;
            }

            /// <summary>Seconds between the two at the last point the car behind passed.</summary>
            public static double? Between(Car ahead, Car behind)
            {
                int k = behind.Point;
                if (k < 0 || behind.pointOf[k % Points] != k || ahead.pointOf[k % Points] != k) return null;
                double g = behind.pointAt[k % Points] - ahead.pointAt[k % Points];
                return g >= 0 ? g : (double?)null;
            }
        }

        /// <summary>What a side remembers between two snapshots.</summary>
        sealed class Side
        {
            public int Car = -1, Lap = -1;      // the prediction below is for this opponent, made at the end of this lap
            public DuelCatch Catch;
            public int CatchLap;
            public bool Close;
        }

        readonly Car[] cars = new Car[TelemetryState.MaxCars];
        double last = double.NaN;
        bool wasCheckered;
        Side ahead = new Side(), behind = new Side();
        bool closestAhead = true;
        int closestCar = -1;
        double otherSince = double.NaN;

        public override void Reset()
        {
            Array.Clear(cars, 0, cars.Length);
            last = double.NaN;
            wasCheckered = false;
            ahead = new Side(); behind = new Side();
            closestAhead = true;
            closestCar = -1;
            otherSince = double.NaN;
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime;
            if (t == last) return;
            if (t < last) Reset();   // a replay that goes back
            last = t;
            bool caution = (s.SessionFlags & (SessionFlags.Caution | SessionFlags.CautionWaving)) != 0;
            var entry = session.Session(s.SessionNum);
            bool checkered = s.SessionState >= SessionState.Checkered && entry != null && entry.IsRace;
            for (int i = 0; i < cars.Length; i++)
            {
                float pct = s.CarIdxLapDistPct[i];
                int surface = s.CarIdxTrackSurface[i];
                if (pct < 0 || surface == (int)TrackSurface.NotInWorld) continue;
                var c = cars[i] ?? (cars[i] = new Car());
                c.Update(t, pct, s.CarIdxLap[i], s.CarIdxOnPitRoad[i] || surface == (int)TrackSurface.InPitStall, caution, s.CarIdxLastLapTime[i], checkered);
                // the winner brings the flag out by crossing the line: that crossing was its last
                if (checkered && !wasCheckered && c.Newest >= 0 && t - c.End(c.Newest) < 1) c.Finished = true;
            }
            wasCheckered = checkered;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            var me = snap.Player;
            var field = snap.PlayerClass;
            int at = me != null && field != null ? field.Cars.IndexOf(me) : -1;
            if (at < 0) return;
            var info = new DuelInfo
            {
                Ahead = Make(snap, me, Next(snap, field.Cars, at, -1), true, ahead),
                Behind = Make(snap, me, Next(snap, field.Cars, at, 1), false, behind),
            };
            info.ClosestIsAhead = Closest(snap, info);
            snap.Duel = info;
        }

        Car Of(CarInfo c) { return c == null || c.CarIdx < 0 || c.CarIdx >= cars.Length ? null : cars[c.CarIdx]; }

        /// <summary>The next car in the class on one side. In a race cars that left don't count; elsewhere only cars with a lap time do.</summary>
        CarInfo Next(RaceSnapshot snap, List<CarInfo> field, int at, int step)
        {
            if (!snap.IsRace)
            {
                int k = at + step;
                return k >= 0 && k < field.Count && field[at].BestLap > 0 && field[k].BestLap > 0 ? field[k] : null;
            }
            for (int k = at + step; k >= 0 && k < field.Count; k += step)
            {
                var c = field[k];
                var car = Of(c);
                if (c.InWorld || c.Towing || car != null && snap.SessionTime - car.At < GoneAfter) return c;
            }
            return null;
        }

        DuelCar Make(RaceSnapshot snap, CarInfo me, CarInfo other, bool isAhead, Side side)
        {
            var d = new DuelCar { Ahead = isAhead };
            Car mine = Of(me), theirs = Of(other);
            int myLap = mine != null ? mine.Newest : -1, theirLap = theirs != null ? theirs.Newest : -1;
            // race: the last lap both have finished, so the times next to each other are of the same lap
            int lap = !snap.IsRace || theirLap < 0 ? myLap : myLap < 0 ? theirLap : Math.Min(myLap, theirLap);
            for (int i = 0; i < d.Laps.Length; i++)
            {
                if (mine != null && lap >= i) d.Laps[i].Mine = mine.Time(lap - i);
                if (theirs != null) { int k = (snap.IsRace ? lap : theirLap) - i; if (k >= 0) d.Laps[i].Theirs = theirs.Time(k); }
                if (snap.IsRace) d.Laps[i].Lap = Math.Max(0, lap - i);
            }
            if (other == null) { side.Car = side.Lap = -1; side.Close = false; return d; }

            d.CarIdx = other.CarIdx;
            if (!snap.IsRace)
            {
                d.Gap = Math.Abs(me.BestLap - other.BestLap);
                return d;
            }
            if (side.Car != d.CarIdx) { side.Car = d.CarIdx; side.Lap = -1; side.Close = false; }
            if (mine == null || theirs == null || snap.State < SessionState.Racing) return d;

            CarInfo first = isAhead ? other : me, second = isAhead ? me : other;
            Car front = isAhead ? theirs : mine, rear = isAhead ? mine : theirs;
            if (mine.Finished && theirs.Finished)
            {
                // the result: what they do on the cooldown lap doesn't count
                d.LapsApart = Math.Max(0, front.Newest - rear.Newest);
                if (d.LapsApart == 0) d.Gap = Math.Abs(rear.End(rear.Newest) - front.End(front.Newest));
            }
            else if (other.InWorld && me.InWorld)
            {
                d.LapsApart = Math.Max(0, (int)Math.Floor(first.Progress - second.Progress));
                // not measured yet (just started): the interval of the standings, which has more to fall back on
                if (d.LapsApart == 0) d.Gap = Car.Between(front, rear) ?? (Math.Abs(me.ClassPos - other.ClassPos) == 1 ? second.Interval : null);
            }

            if (theirLap >= 0 && myLap >= 0)
            {
                d.Gain3 = Gain(mine, theirs, lap, 3);
                d.Gain5 = Gain(mine, theirs, lap, 5);
            }
            if (mine.Finished || theirs.Finished || !other.InWorld || !me.InWorld) return d;

            bool pits = me.OnPitRoad || other.OnPitRoad || me.InPitStall || other.InPitStall;
            side.Close = !pits && d.LapsApart == 0 && d.Gap != null && d.Gap <= (side.Close ? Loose : Caught);
            if (side.Lap != lap)
            {
                // once a lap, so the answer doesn't change while you look at it
                side.Lap = lap;
                side.Catch = Predict(snap, me, mine, theirs, isAhead, lap, out side.CatchLap);
            }
            if (pits) return d;
            d.Catch = side.Catch;
            d.CatchLap = side.CatchLap;
            // not for every car that is close: one that was just passed and drops back catches nobody
            if (side.Close && d.Catch == DuelCatch.Lap) d.Catch = DuelCatch.Now;
            return d;
        }

        /// <summary>Seconds the player won on the car in one lap (0 when one of the two drove no clean lap: <paramref name="ok"/> is false).</summary>
        static double LapGain(Car mine, Car theirs, int lap, out bool ok)
        {
            ok = mine.Clean(lap) && theirs.Clean(lap);
            return ok ? theirs.End(lap) - theirs.End(lap - 1) - (mine.End(lap) - mine.End(lap - 1)) : 0;
        }

        static double? Gain(Car mine, Car theirs, int lap, int laps)
        {
            double sum = 0;
            for (int i = 0; i < laps; i++)
            {
                bool ok;
                sum += LapGain(mine, theirs, lap - i, out ok);
                if (!ok) return null;
            }
            return sum;
        }

        /// <summary>
        /// The lap on which the car behind reaches the car ahead. Only with a steady trend: 3 to 5 clean laps of which the
        /// average gain is at least twice as big as its uncertainty, and that isn't fading.
        /// </summary>
        static DuelCatch Predict(RaceSnapshot snap, CarInfo me, Car mine, Car theirs, bool isAhead, int lap, out int catchLap)
        {
            catchLap = 0;
            if (lap < 0 || !mine.Has(lap) || !theirs.Has(lap)) return DuelCatch.Unknown;
            double sum = 0, squares = 0, recent = 0;
            int n = 0;
            for (; n < 5; n++)
            {
                bool ok;
                double g = LapGain(mine, theirs, lap - n, out ok);
                if (!ok) break;
                if (!isAhead) g = -g;   // from here on: how much the car behind wins
                sum += g; squares += g * g;
                if (n < 3) recent += g;
            }
            if (n < 3) return DuelCatch.Unknown;
            double mean = sum / n, spread = Math.Sqrt(Math.Max(0, (squares - sum * mean) / (n - 1)));
            if (mean < 0.03 || spread / Math.Sqrt(n) > mean / 2 || recent / 3 < mean / 2) return DuelCatch.Unknown;

            double gap = mine.End(lap) - theirs.End(lap);
            if (!isAhead) gap = -gap;
            if (gap <= 0) return DuelCatch.Unknown;   // they changed places after the line
            double laps = Math.Max(1, Math.Ceiling((gap - Caught) / mean));
            double end = snap.Fuel.LapsToGo >= 0 ? Math.Round(me.Progress + snap.Fuel.LapsToGo) : double.NaN;
            if (lap + laps > end) return DuelCatch.TooLate;
            if (laps > 99) return DuelCatch.Unknown;
            catchLap = lap + (int)laps;
            return DuelCatch.Lap;
        }

        /// <summary>The nearest of the two, without going back and forth between cars that are about as close.</summary>
        bool Closest(RaceSnapshot snap, DuelInfo info)
        {
            // the opponent was passed or passed the player: stay with him
            if (closestCar >= 0 && info.For(closestAhead ? DuelTarget.Ahead : DuelTarget.Behind).CarIdx != closestCar
                && info.For(closestAhead ? DuelTarget.Behind : DuelTarget.Ahead).CarIdx == closestCar) closestAhead = !closestAhead;

            double now = Distance(snap, closestAhead ? info.Ahead : info.Behind), other = Distance(snap, closestAhead ? info.Behind : info.Ahead);
            if (other + SwitchBy >= now) otherSince = double.NaN;
            else
            {
                if (double.IsNaN(otherSince)) otherSince = snap.SessionTime;
                // nobody to look at on this side: don't wait
                if (now >= None || closestCar < 0 || snap.SessionTime - otherSince >= SwitchAfter) { closestAhead = !closestAhead; otherSince = double.NaN; }
            }
            closestCar = (closestAhead ? info.Ahead : info.Behind).CarIdx;
            return closestAhead;
        }

        const double None = 1e6;

        /// <summary>Seconds to the car; a car in the pits, or without a gap, comes after every car that is on the track.</summary>
        static double Distance(RaceSnapshot snap, DuelCar d)
        {
            if (d.CarIdx < 0) return None;
            double far = 0;
            if (snap.IsRace)
                foreach (var c in snap.Cars) if (c.CarIdx == d.CarIdx && (c.OnPitRoad || c.InPitStall || !c.InWorld)) far = 5e4;
            return far + (d.LapsApart > 0 ? 1e4 * d.LapsApart : d.Gap ?? 2e4);
        }
    }
}
