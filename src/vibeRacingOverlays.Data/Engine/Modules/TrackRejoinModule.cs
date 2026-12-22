using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="TrackRejoinModule"/>: getting back on track after a spin.</summary>
    public sealed class TrackRejoinInfo
    {
        public static readonly TrackRejoinInfo Empty = new TrackRejoinInfo();

        /// <summary>The player is beside the track, spun or stands still on it, or got going again a moment ago.</summary>
        public bool Active;
        /// <summary>The player drives on the track again: the arrivals now count with its own speed, and looking for a gap is over.</summary>
        public bool Rejoined;
        /// <summary>False: the player's place or the other cars aren't known. That is "no answer", not "nobody is coming".</summary>
        public bool Known;
        /// <summary>Seconds until each driving car reaches the player, the first one first. Cars in the pits and stopped cars aren't in it.</summary>
        public IReadOnlyList<double> Arrivals = new double[0];
        /// <summary>When the first car is here again, a lap later.</summary>
        internal double Again = double.PositiveInfinity;

        /// <summary>Seconds until the next car; infinity = none is driving.</summary>
        public double Next { get { return Arrivals.Count > 0 ? Arrivals[0] : double.PositiveInfinity; } }

        /// <summary>Seconds until nobody comes by for this long: 0 = now, infinity = no such gap in the next lap.</summary>
        public double GapIn(double length)
        {
            if (Next >= length) return 0;
            for (int i = 0; i < Arrivals.Count; i++)
                if ((i + 1 < Arrivals.Count ? Arrivals[i + 1] : Again) - Arrivals[i] >= length) return Arrivals[i];
            return double.PositiveInfinity;
        }
    }

    /// <summary>
    /// Notices that the player is off, and works out when the other cars get there. Not with CarInfo.RelativeTime: that is
    /// the gap between two cars at the same speed, cut off at half a lap. Here the player stands still, so the time is
    /// the part of the lap a car still has to drive, at its own pace.
    /// </summary>
    public sealed class TrackRejoinModule : EngineModule
    {
        // when the player is "off" (seconds, m/s)
        const double OffTime = 1.5, OffSlowTime = 0.5, OffSlow = 15;   // a kerb or a wide exit at speed is shorter than this
        const double StillTime = 1, Still = 4;                          // slower than any corner
        const double SlideTime = 0.25, SlideMin = 3, SlideCos = 0.35;   // moving more than 70 degrees off the nose, or backwards
        const double Driving = 15;     // before this speed was reached the car stands on the grid or comes out of the pits
        // and when it is over
        const double UpToPace = 0.7, UpToSpeed = 25, StayTime = 3;     // the speed only when iRacing gives no lap time to compare with
        const double Rolling = 8, RollingTime = 15;                     // a damaged car that never gets up to speed

        const double Interval = 0.095;       // seconds between two measurements of the other cars
        const double StopSpeed = 3, GoSpeed = 5, StopTime = 3;          // a car whose connection hangs also stands still for a moment
        const double LostTime = 2;           // a car that blinks out keeps coming this long
        const double Passed = 8;             // metres past the player before it counts as gone
        const double SlowFrom = 0.85, Slowest = 0.4;

        /// <summary>One car's movement: smoothed speed and part of the lap per second.</summary>
        sealed class Tracker
        {
            public double At = double.NaN, Pct, Part, Speed, Rate;
            public bool Est, InPits, Stopped;
            double slowSince = double.NaN;

            /// <param name="part">Part of the lap in time (or in distance without <paramref name="est"/>).</param>
            /// <param name="lap">Lap time that goes with it.</param>
            /// <param name="fall">Seconds to follow a car that gets slower; faster is always followed quickly.</param>
            public void Update(double t, double pct, double part, bool est, double lap, double length, double fall)
            {
                double dt = t - At, dp = Wrap(pct - Pct);
                if (!(dt > 0 && dt <= 1) || Math.Abs(dp) > 0.05 || est != Est)
                {
                    // first sight, a reset or a tow: it drives at its pace until the measuring says otherwise
                    Rate = 1 / lap; Speed = length / lap;
                    Stopped = false; slowSince = double.NaN;
                }
                else
                {
                    Speed += (dp * length / dt - Speed) * Math.Min(1, dt / 0.5);
                    double rate = Math.Max(0, Math.Min(1.5 / lap, Wrap(part - Part) / dt));
                    Rate += (rate - Rate) * Math.Min(1, dt / (rate > Rate ? 0.5 : fall));
                    if (Speed > GoSpeed) Stopped = false;
                    if (Lasts(ref slowSince, Speed < StopSpeed, t, StopTime)) Stopped = true;
                }
                At = t; Pct = pct; Part = part; Est = est;
            }
        }

        readonly Tracker[] cars = new Tracker[TelemetryState.MaxCars];
        double lastTime = double.NaN, lastSample = double.NaN;
        double offSince, offSlowSince, stillSince, slideSince, upSince, rollingSince;
        bool active, driven, placed, moving;

        public TrackRejoinModule() { Reset(); }

        public override void Reset()
        {
            Array.Clear(cars, 0, cars.Length);
            lastTime = lastSample = double.NaN;
            Over();
            driven = placed = moving = false;
        }

        void Over()
        {
            active = false;
            offSince = offSlowSince = stillSince = slideSince = upSince = rollingSince = double.NaN;
        }

        /// <summary>-0.5..0.5 of a lap.</summary>
        static double Wrap(double part) { return part - Math.Round(part); }

        static bool Lasts(ref double since, bool now, double t, double seconds)
        {
            if (!now) { since = double.NaN; return false; }
            if (double.IsNaN(since)) since = t;
            return t - since >= seconds;
        }

        static int PlayerIdx(TelemetryState s, SessionInfo session) { return s.PlayerCarIdx >= 0 ? s.PlayerCarIdx : session.DriverCarIdx; }
        static double Length(SessionInfo session) { return session.TrackLengthKm > 0 ? session.TrackLengthKm * 1000 : 5000; }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime;
            if (t < lastTime) Reset();   // a replay that went back
            lastTime = t;
            int me = PlayerIdx(s, session);
            if (double.IsNaN(lastSample) || t - lastSample >= Interval) { lastSample = t; Sample(s, session, me); }
            Player(s, session, me, t);
        }

        void Player(TelemetryState s, SessionInfo session, int me, double t)
        {
            var c = s.Car;
            placed = me >= 0 && me < cars.Length && c != null && s.IsOnTrack && !s.IsReplayPlaying && s.CarIdxLapDistPct[me] >= 0
                && !s.OnPitRoad && s.PlayerCarTowTime <= 0 && c.Surface != TrackSurface.NotInWorld && c.Surface != TrackSurface.InPitStall;
            var current = session.Session(s.SessionNum);
            bool grid = current != null && current.IsRace && s.SessionState < SessionState.Racing;
            if (!placed || grid) { Over(); driven = moving = false; return; }

            double v = c.Speed, along = c.VelocityX, across = c.VelocityY;
            bool off = c.Surface == TrackSurface.OffTrack, on = c.Surface == TrackSurface.OnTrack;
            // a car without the two velocities would look like it moves sideways
            bool sliding = v > SlideMin && along * along + across * across > 0.5 * v * v && along < SlideCos * v;
            if (on && v > Driving) driven = true;

            // all of them every frame: each keeps its own time
            bool start = Lasts(ref offSince, off, t, OffTime);
            start |= Lasts(ref offSlowSince, off && v < OffSlow, t, OffSlowTime);
            start |= Lasts(ref stillSince, on && driven && v < Still, t, StillTime);
            start |= Lasts(ref slideSince, !off && driven && sliding, t, SlideTime);

            var tr = cars[me];
            bool fast = tr != null && tr.Est ? tr.Rate * session.Drivers[me].CarClassEstLapTime >= UpToPace : v >= UpToSpeed;
            moving = !off && !sliding && v > Still;
            bool up = Lasts(ref upSince, moving && fast, t, StayTime);
            up |= Lasts(ref rollingSince, moving && v >= Rolling, t, RollingTime);
            if (start) active = true;
            else if (up) active = false;
        }

        void Sample(TelemetryState s, SessionInfo session, int me)
        {
            double length = Length(session);
            for (int i = 0; i < cars.Length; i++)
            {
                DriverEntry d;
                if (s.CarIdxTrackSurface[i] == (int)TrackSurface.NotInWorld || s.CarIdxLapDistPct[i] < 0 || !session.Drivers.TryGetValue(i, out d)) continue;
                var tr = cars[i] ?? (cars[i] = new Tracker());
                double pct = s.CarIdxLapDistPct[i], lap = d.CarClassEstLapTime > 10 ? d.CarClassEstLapTime : 0;
                // iRacing's time to this point of the lap: a slow corner counts for more than its distance
                bool est = lap > 0 && s.CarIdxEstTime[i] > 0;
                tr.Update(s.SessionTime, pct, est ? s.CarIdxEstTime[i] / lap : pct, est, lap > 0 ? lap : 90, length, i == me ? 0.5 : 3);
                tr.InPits = s.CarIdxOnPitRoad[i] || s.CarIdxTrackSurface[i] == (int)TrackSurface.InPitStall;
            }
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            int me = PlayerIdx(s, session);
            // also while nothing is wrong: then Edit layout and the preview show real numbers
            if (!placed || me < 0 || me >= cars.Length || cars[me] == null) return;
            var mine = cars[me];
            double passed = Passed / Length(session);
            // once it drives on the track again, the player moves away from the cars behind
            bool rejoined = active && moving;
            double own = rejoined ? mine.Rate : 0;

            bool known = false;
            double again = double.PositiveInfinity;
            var list = new List<double>();
            foreach (var c in snap.Cars)
            {
                var tr = cars[c.CarIdx];
                if (c.IsPlayer || c.CarIdx == me || tr == null) continue;
                double unseen = s.SessionTime - tr.At;
                if (unseen > LostTime) continue;
                known = true;
                if (tr.InPits || tr.Stopped) continue;

                double lap = c.PaceLap > 0 ? c.PaceLap : c.BestLap > 0 ? c.BestLap : ClassLap(snap, c.ClassId);
                if (lap <= 0) { known = false; break; }   // a car is coming and nobody knows when
                double gone = c.InWorld ? 0 : unseen / lap;
                double dist = mine.Pct - tr.Pct - gone;
                dist -= Math.Floor(dist);
                if (dist > 1 - passed) dist = 0;
                double part = dist, speed = 1;
                if (tr.Est && mine.Est)
                {
                    // the times of two classes don't fit exactly: close by the distance decides, so it ends at 0 when the car is here
                    double time = mine.Part - tr.Part - gone;
                    time -= Math.Round(time - dist);
                    double w = Math.Min(1, dist / 0.02);
                    part = Math.Max(0, time * w + dist * (1 - w));
                    // slow (caution, damage, out lap): later than at its pace, but on the early side, because it can speed up
                    speed = Math.Max(Slowest, Math.Min(1, tr.Rate * c.Driver.CarClassEstLapTime / SlowFrom));
                }
                double closing = speed / lap - own;
                if (closing <= 0.02 / lap) continue;   // it never gets here: the player is as fast
                double arrival = part / closing;
                list.Add(arrival);
                again = Math.Min(again, arrival + 1 / closing);
            }
            list.Sort();
            snap.TrackRejoin = new TrackRejoinInfo { Active = active, Rejoined = rejoined, Known = known, Arrivals = known ? list : new List<double>(), Again = again };
        }

        static double ClassLap(RaceSnapshot snap, int classId)
        {
            foreach (var k in snap.Classes) if (k.ClassId == classId) return k.EstLapTime;
            return 0;
        }

        /// <summary>
        /// A spin off the track at 60 s of every two minutes: 2 s of spinning, 8 s of standing, 5 s to get back up to
        /// speed. The demo race drives on meanwhile, so afterwards the player makes up what it lost (until 90 s).
        /// </summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            double at = s.SessionTime % 120 - 60;
            int me = s.PlayerCarIdx;
            if (!events || at < 0 || at >= 30 || s.OnPitRoad || s.LapCompleted < 1 || s.Car == null) return;
            double lost, pace = 1, turned = 0;   // seconds behind the demo's own car, part of the normal speed, radians off the track's direction
            if (at < 2) { lost = at * at / 4; pace = 1 - at / 2; turned = at * 1.3; }
            else if (at < 10) { lost = at - 1; pace = 0; turned = 2.6; }
            else if (at < 15) { double u = at - 10; lost = 9 + u - u * u / 10; pace = u / 5; turned = Math.Max(0, 2.6 - u * 2); }
            else lost = 11.5 * (30 - at) / 15;

            double lap = session.Drivers[me].CarClassEstLapTime, place = s.LapCompleted + s.LapDistPct - lost / lap;
            s.LapCompleted = s.CarIdxLapCompleted[me] = (int)Math.Floor(place);
            s.Lap = s.CarIdxLap[me] = s.LapCompleted + 1;
            s.LapDistPct = s.CarIdxLapDistPct[me] = (float)(place - Math.Floor(place));
            s.CarIdxEstTime[me] = (float)(s.LapDistPct * lap);

            // only the values that change: another module's demo can have put its own in the rest
            var here = DemoCar.At(s.LapDistPct, s.SessionTime, false, pace == 0);
            var c = s.Car;
            float v = pace == 0 ? 0 : (float)(here.Speed * pace);
            s.Speed = c.Speed = v;
            c.YawNorth = here.YawNorth + (float)turned;
            c.VelocityX = (float)(v * Math.Cos(turned)); c.VelocityY = (float)(v * Math.Sin(turned));
            c.Throttle = at < 10 ? 0 : here.Throttle; c.Brake = at < 10 ? 1 : at < 15 ? 0 : here.Brake; c.AbsActive = at >= 15 && here.AbsActive;
            c.Clutch = at < 10 ? 1 : 0;
            c.Steering = here.Steering;
            c.Gear = pace == 0 ? 0 : at < 15 ? Math.Max(1, Math.Min(6, 1 + (int)(v / 12.5f))) : here.Gear;
            c.Rpm = pace == 0 ? 1800 : at < 15 ? 4200 + (v - (c.Gear - 1) * 12.5f) / 12.5f * 3400 : here.Rpm;
            c.Surface = at > 0.5 && at < 12 ? TrackSurface.OffTrack : TrackSurface.OnTrack;
            s.CarIdxTrackSurface[me] = (int)c.Surface;
        }
    }
}
