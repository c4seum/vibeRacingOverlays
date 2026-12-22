using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>None: not in or near the pits. Lane: between the cones, where the limit counts. Exit: the first seconds after it.</summary>
    public enum PitPhase { None, Approach, Lane, Exit }

    /// <summary>Unknown: the limiter was never seen on in this car, so it may not have one.</summary>
    public enum PitLimiter { Unknown, Off, On }

    /// <summary>Result of <see cref="PitAssistModule"/>: the pit lane: distance to the box, speed against the limit.</summary>
    public sealed class PitAssistInfo
    {
        public static readonly PitAssistInfo Empty = new PitAssistInfo();

        public PitPhase Phase;
        /// <summary>
        /// Metres along the track to the pit box, negative = past it; coarser further away (<see cref="PitAssistModule.Coarse"/>).
        /// Null = unknown, or it doesn't matter any more: after your stop, or well past the box.
        /// </summary>
        public int? Metres;
        /// <summary>Standing in your own box, as iRacing sees it.</summary>
        public bool InBox;
        /// <summary>Your stop is done and you have left the box.</summary>
        public bool Served;
        /// <summary>m/s.</summary>
        public float Speed;
        /// <summary>Faster than the limit between the cones.</summary>
        public bool Speeding;
        /// <summary>Faster than the limit, but the limit doesn't count yet (approaching).</summary>
        public bool SlowDown;
        public PitLimiter Limiter;
        /// <summary>The limiter should be on (driving in the lane), or off again (after the exit).</summary>
        public bool LimiterForgotten;
        /// <summary>Pedals 0..1, clutch 1 = pressed.</summary>
        public float Throttle, Clutch;
    }

    /// <summary>
    /// Where the player is in the pits, from iRacing's own signals: ApproachingPits = the way in, OnPitRoad = between the
    /// cones (the limit counts), PlayerCarInPitStall = in your box. The box itself is a place on the lap
    /// (DriverPitTrkPct), so its distance is measured along the track, not along the pit lane.
    /// </summary>
    public sealed class PitAssistModule : EngineModule
    {
        /// <summary>
        /// Over the limit from here on (m/s): 1 km/h. iRacing gives the limit in whole km/h (45 mph = 72.42 comes as
        /// 72), and a car on its limiter swings a little around it.
        /// </summary>
        const float Tolerance = 0.28f;
        /// <summary>Past the box: only said this far; after that you are driving through, not looking for your box.</summary>
        const double PastMax = 30;
        const double ExitShown = 3, ExitWithLimiter = 15;   // seconds

        PitPhase phase;
        double last = double.NaN, since, exitAt, onTrackSince = double.NaN, offSince = double.NaN;
        bool leaving;               // since the exit not back on the track yet: the way out also counts as "approaching pits"
        bool served, inBox, speeding, slowDown, forgotten;
        double boxLaps = double.NaN;   // laps to the box, followed from frame to frame so passing it (or the line) is no jump

        // iRacing only says "limiter on", nothing about cars without one. Seen on once = this car has it; kept per car
        string car;
        bool hasLimiter;

        sealed class CarFile { public bool HasLimiter; }

        public override void Reset()
        {
            Leave();
            leaving = false;
            last = onTrackSince = double.NaN;
        }

        void Leave()
        {
            phase = PitPhase.None;
            served = inBox = speeding = slowDown = forgotten = false;
            boxLaps = offSince = double.NaN;
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime;
            if (t < last || t > last + 5) Reset();   // another session, or a gap in the data
            last = t;
            var c = s.Car;
            if (c == null || !s.IsOnTrack || s.LapDistPct < 0) { if (phase != PitPhase.None || leaving) Reset(); return; }

            bool limiterOn = (c.Warnings & EngineWarnings.PitSpeedLimiter) != 0;
            KnowCar(session, limiterOn);
            Follow(t, c, limiterOn);
            if (phase == PitPhase.None) return;

            FollowBox(s.LapDistPct, session);
            if (phase == PitPhase.Lane && c.InPitStall && c.Speed < 0.5f) { inBox = true; served = false; }
            else if (inBox && !c.InPitStall) { inBox = false; served = true; }

            float limit = (float)session.PitSpeedLimit;
            bool over = limit > 0 && c.Speed > limit + (speeding || slowDown ? Tolerance / 2 : Tolerance);
            speeding = over && phase == PitPhase.Lane;
            slowDown = over && phase == PitPhase.Approach;

            // off is fine while you stop or stand; from half the limit on you could go too fast
            bool needed = phase == PitPhase.Lane && c.Speed > (limit > 0 ? limit / 2 : 8);
            if (!needed || limiterOn) offSince = double.NaN;
            else if (double.IsNaN(offSince)) offSince = t;
            forgotten = hasLimiter && (t - offSince > 0.3 || phase == PitPhase.Exit && limiterOn && t - exitAt > 1);
        }

        void Follow(double t, PlayerCarState c, bool limiterOn)
        {
            bool onTrack = c.Surface == TrackSurface.OnTrack;
            if (!onTrack) onTrackSince = double.NaN;
            else if (double.IsNaN(onTrackSince)) onTrackSince = t;
            bool back = t - onTrackSince > 1;

            if (c.OnPitRoad || c.InPitStall)
            {
                if (phase == PitPhase.Lane) return;
                if (phase == PitPhase.Exit) Leave();
                phase = PitPhase.Lane;
                leaving = false;
                return;
            }
            if (back) leaving = false;
            switch (phase)
            {
                case PitPhase.Lane:
                    phase = PitPhase.Exit;
                    exitAt = t;
                    leaving = true;
                    break;
                case PitPhase.Exit:
                    if (t - exitAt > (limiterOn ? ExitWithLimiter : ExitShown)) Leave();
                    break;
                case PitPhase.Approach:
                    if (c.Surface == TrackSurface.ApproachingPits) since = t;
                    else if (back || t - since > 4) Leave();   // stayed on the track after all, or ended up beside it
                    break;
                default:
                    if (c.Surface == TrackSurface.ApproachingPits && !leaving) { phase = PitPhase.Approach; since = t; }
                    break;
            }
        }

        void FollowBox(double at, SessionInfo session)
        {
            // 0 = not given yet (a box exactly on the line doesn't happen in practice)
            if (session.PitBoxPct <= 0 || session.TrackLengthKm <= 0) { boxLaps = double.NaN; return; }
            double d = session.PitBoxPct - at;
            d -= Math.Round(d);
            if (double.IsNaN(boxLaps))
            {
                // coming in, the box is ahead, on a short oval even more than half a lap; anywhere else the nearest way counts
                boxLaps = phase == PitPhase.Approach && d < -0.1 ? d + 1 : d;
                return;
            }
            d -= boxLaps;
            boxLaps += d - Math.Round(d);
        }

        void KnowCar(SessionInfo session, bool limiterOn)
        {
            DriverEntry d;
            string path = session.Drivers.TryGetValue(session.DriverCarIdx, out d) ? d.CarPath : "";
            if (path != car)
            {
                car = path;
                hasLimiter = !string.IsNullOrEmpty(path) && Store != null && (Store.Load<CarFile>(FileName) ?? new CarFile()).HasLimiter;
            }
            if (!limiterOn || hasLimiter) return;
            hasLimiter = true;
            if (Store != null && !string.IsNullOrEmpty(car)) Store.Save(FileName, new CarFile { HasLimiter = true });
        }

        string FileName { get { return "pit limiter " + car; } }

        /// <summary>Steps of 100 m from 1 km, 20 m from 200 m, 5 m from 50 m, then 1 m: far away nobody needs the metres, and each step is a redraw.</summary>
        public static int Coarse(double metres)
        {
            double a = Math.Abs(metres);
            int step = a >= 1000 ? 100 : a >= 200 ? 20 : a >= 50 ? 5 : 1;
            return (int)Math.Round(metres / step, MidpointRounding.AwayFromZero) * step;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            if (phase == PitPhase.None || s.Car == null) { snap.PitAssist = PitAssistInfo.Empty; return; }
            int? metres = null;
            if (!double.IsNaN(boxLaps) && !served && phase != PitPhase.Exit)
            {
                double m = boxLaps * session.TrackLengthKm * 1000;
                if (s.Car.InPitStall) m = Math.Max(0, m);   // iRacing knows better than the distance that you are in it
                if (m >= -PastMax) metres = Coarse(m);
            }
            snap.PitAssist = new PitAssistInfo
            {
                Phase = phase, Metres = metres, InBox = inBox, Served = served, Speed = s.Car.Speed, Speeding = speeding, SlowDown = slowDown,
                Limiter = (s.Car.Warnings & EngineWarnings.PitSpeedLimiter) != 0 ? PitLimiter.On : hasLimiter ? PitLimiter.Off : PitLimiter.Unknown,
                LimiterForgotten = forgotten, Throttle = s.Car.Throttle, Clutch = s.Car.Clutch,
            };
        }

        // ---------------------------------------------------------------- demo

        // km/h by the second of the 120 s round of the demo's events; standing still from Stop to Go
        static readonly double[] DemoTime = { 90, 93, 95.5, 96.5, 97.5, 98.5, 101.5, Stop, Go, 111, 113.5, 115 };
        static readonly double[] DemoSpeed = { 170, 59, 60, 68, 68, 60, 60, 0, 0, 60, 60, 110 };
        const double Stop = 103.5, Go = 109, Cones = 93, ConesOut = 113.5;
        double demoBox = -1;

        /// <summary>Speed in m/s and metres driven since the first moment.</summary>
        static (double Speed, double Metres) DemoAt(double t)
        {
            double m = 0;
            for (int i = 1; ; i++)
            {
                double a = DemoSpeed[i - 1] / 3.6, b = DemoSpeed[i] / 3.6, len = DemoTime[i] - DemoTime[i - 1];
                double part = Math.Max(0, Math.Min(len, t - DemoTime[i - 1])), v = a + (b - a) * part / len;
                m += (a + v) / 2 * part;
                if (t <= DemoTime[i] || i == DemoTime.Length - 1) return (v, m);
            }
        }

        /// <summary>
        /// The demo's pit lane at the limit, and with events a whole visit: in with the limiter forgotten for a second, a
        /// moment too fast, the stop, and out. The demo car itself drives on around the lap (its laps stay right), so it is
        /// the box that moves.
        /// </summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            var c = s.Car;
            int me = s.PlayerCarIdx;
            if (c == null || me < 0) return;
            float limit = (float)session.PitSpeedLimit;
            if (c.OnPitRoad && limit > 0 && c.Speed > limit) s.Speed = c.Speed = c.VelocityX = limit;
            if (!events) return;

            if (demoBox < 0) demoBox = session.PitBoxPct;
            session.PitBoxPct = demoBox;
            if (s.SessionTime < 1) c.Warnings |= EngineWarnings.PitSpeedLimiter;   // so it is known that this car has one
            double t = s.SessionTime % 120;
            if (s.SessionTime < 600 || t < DemoTime[0] || t >= DemoTime[DemoTime.Length - 1] || c.OnPitRoad) return;

            var now = DemoAt(t);
            double box = s.LapDistPct + (DemoAt(Stop).Metres - now.Metres) / (session.TrackLengthKm * 1000);
            session.PitBoxPct = box - Math.Floor(box);
            bool lane = t >= Cones && t < ConesOut, standing = t >= Stop && t < Go;
            s.Speed = c.Speed = c.VelocityX = (float)now.Speed;
            s.OnPitRoad = c.OnPitRoad = s.CarIdxOnPitRoad[me] = lane;
            c.InPitStall = standing;
            c.Surface = standing ? TrackSurface.InPitStall : TrackSurface.ApproachingPits;
            s.CarIdxTrackSurface[me] = (int)c.Surface;
            c.Warnings &= ~EngineWarnings.PitSpeedLimiter;
            if (t >= 94.5 && t < 115) c.Warnings |= EngineWarnings.PitSpeedLimiter;
            c.AbsActive = false;
            c.Steering = 0;
            c.Gear = standing && t < Go - 1.5 ? 0 : now.Speed < 14 ? 1 : 2;
            c.Rpm = c.Gear == 0 ? 1800 : 4200;
            c.Brake = t < Cones ? 0.7f : t >= 101.5 && t < Go - 1 ? 0.5f : 0;
            c.Throttle = t < Cones || c.Brake > 0 ? 0 : t < Go ? 0.35f : t < 111 ? 0.75f : 0.4f;
            c.Clutch = standing ? 1 : t >= Go && t < Go + 1.5 ? (float)(1 - (t - Go) / 1.5) : 0;
        }
    }
}
