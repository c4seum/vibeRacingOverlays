using System.ComponentModel;
using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>The fuel per lap this lap is compared with. Saved by name.</summary>
    public enum FuelTarget
    {
        Average,
        [Description("To finish")] Finish,
        [Description("Own value")] Own,
    }

    /// <summary>None: nothing to compare (no lap measured, no target). Enough / Stop: only for the target "To finish".</summary>
    public enum FuelDeltaState { None, Value, Enough, Stop }

    /// <summary>This lap against one target; all in litres, null = unknown.</summary>
    public struct FuelDeltaResult
    {
        public FuelDeltaState State;
        /// <summary>Used so far minus what the target allows up to this place: + = too much. Only with State Value.</summary>
        public double Delta;
        public double? Target;
        /// <summary>What this lap will cost when the rest of it goes as in an average lap.</summary>
        public double? Projected;
        /// <summary>Fuel per lap at which the fuel at the start of this lap lasts one lap more / one lap less than at the target.</summary>
        public double? OneMore, OneLess;
    }

    /// <summary>Result of <see cref="FuelDeltaModule"/>: the fuel of this lap against the target.</summary>
    public sealed class FuelDeltaInfo
    {
        public static readonly FuelDeltaInfo Empty = new FuelDeltaInfo();

        /// <summary>Below this part of the average, saving fuel can't replace a pit stop any more.</summary>
        const double MostSaving = 0.8;
        const double Whole = 1e-6;

        /// <summary>The lap is measured from the line. False: pit lane, out lap, first lap, after a reset, before the green.</summary>
        public bool Measured;
        /// <summary>Litres since the line, and the part of a lap's fuel (0..1) that is normally gone at this place; both change once per 1 % of the lap.</summary>
        public double Used, Share;
        /// <summary>Fuel at the line, and the laps to go from there (-1 = unknown).</summary>
        public double LineLevel, LineLapsToGo = -1;
        /// <summary>Average per lap (0 = none); in a race without a lap of its own the one of practice / qualifying.</summary>
        public double Average;
        public bool AverageIsPrevious;
        /// <summary>Share comes from earlier laps on this track; false = a straight line.</summary>
        public bool HasProfile;

        /// <param name="own">Fuel per lap for <see cref="FuelTarget.Own"/>.</param>
        /// <param name="margin">Litres to keep in the tank.</param>
        public FuelDeltaResult Against(FuelTarget kind, double own, double margin)
        {
            var r = new FuelDeltaResult();
            if (Measured && Average > 0) r.Projected = Used + (1 - Share) * Average;
            double usable = LineLevel - margin;
            if (kind == FuelTarget.Finish)
            {
                if (!Measured || LineLapsToGo <= 0) return r;
                double need = usable / LineLapsToGo;
                if (need > 0) r.Target = need;
                if (need <= 0 || Average > 0 && need < Average * MostSaving) { r.State = FuelDeltaState.Stop; return r; }
                if (Average > 0 && need >= Average) { r.State = FuelDeltaState.Enough; return r; }
            }
            else
            {
                double t = kind == FuelTarget.Own ? own : Average;
                if (t <= 0) return r;
                r.Target = t;
                if (!Measured) return r;
            }
            double target = r.Target.Value;
            r.State = FuelDeltaState.Value;
            r.Delta = Used - Share * target;
            double laps = usable / target;
            if (laps > 0)
            {
                r.OneMore = usable / (Math.Floor(laps + Whole) + 1);
                double less = Math.Ceiling(laps - Whole) - 1;
                if (less >= 1) r.OneLess = usable / less;
            }
            return r;
        }
    }

    /// <summary>
    /// Measures the fuel used since the line and learns how the use is spread over a lap (a long straight takes more than
    /// a slow corner), so halfway a lap it compares with what is normally gone there. Separate from
    /// <see cref="FuelTracker"/>, which only looks at whole laps.
    /// </summary>
    public sealed class FuelDeltaModule : EngineModule
    {
        const int Points = 100;          // per lap: also how often the result can change, so how often the widget redraws
        const int ProfileLaps = 5;       // the profile follows about the last 5 laps (tires, weather, traffic)
        const double Smooth = 0.25;      // seconds: the fuel level isn't perfectly steady
        const double Refuelled = 0.1;    // litres up: not noise
        const double Jump = 0.05;        // of a lap in one frame: a reset or a tow, not driving
        const double GreenGrace = 3;     // seconds: crossed the line just before the green (the same as in FuelTracker)

        /// <summary>Share of a lap's fuel gone at each point, kept per car and track.</summary>
        public sealed class Profile { public int Laps; public double[] Share; }

        SessionInfo known;
        string carTrack;
        Profile profile;

        double prevPct = -1, prevTime = -1, level = -1;
        bool measured, dirty;
        double startLevel, startTime, low, furthest, lineLaps = -1;
        int point;
        readonly double[] used = new double[Points + 1];
        double average;

        public override void Reset()
        {
            // the profile stays: the same car on the same track uses its fuel in the same places in every session
            Stop();
            prevPct = prevTime = level = -1;
            average = 0;
        }

        void Stop() { measured = false; lineLaps = -1; }

        void SetCarTrack(SessionInfo session)
        {
            known = session;
            var p = session.Player;
            string key = (p != null ? p.CarPath : "") + "@" + session.TrackName;
            if (key == carTrack) return;
            carTrack = key;
            Stop();
            profile = Store?.Load<Profile>("fuel-profile " + key);
            if (!Usable(profile)) profile = null;
        }

        static bool Usable(Profile p)
        {
            if (p == null || p.Laps < 1 || p.Share == null || p.Share.Length != Points + 1) return false;
            for (int i = 0; i <= Points; i++) if (!(p.Share[i] >= 0 && p.Share[i] <= 1) || i > 0 && p.Share[i] < p.Share[i - 1]) return false;
            return p.Share[0] == 0 && p.Share[Points] > 0.999;
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            if (session != known) SetCarTrack(session);
            double pct = s.LapDistPct, time = s.SessionTime;
            if (!s.IsOnTrack || s.OnPitRoad || !(pct >= 0))
            {
                Stop();
                // the line in the pit lane isn't the start of a lap that can be measured
                prevPct = level = -1;
                return;
            }
            double dt = time - prevTime;
            prevTime = time;
            level = level < 0 || dt < 0 || dt > 2 ? s.FuelLevel : level + (s.FuelLevel - level) * dt / (Smooth + dt);
            double step = prevPct < 0 ? 0 : pct - prevPct;
            prevPct = pct;

            var current = session.Session(s.SessionNum);
            bool race = current != null && current.IsRace;
            if (step < -0.9)
            {
                // the line. By the distance alone: the lap counter changes a few frames earlier or later
                if (measured) { Advance(1); Learn(); }
                if (race && s.SessionState > SessionState.Racing) Stop();   // finished
                else Start(time);
            }
            else if (Math.Abs(step) > Jump) Stop();   // also backwards over the line
            if (!measured) return;

            low = Math.Min(low, level);
            if (level > low + Refuelled || race && s.SessionState < SessionState.Racing && time - startTime > GreenGrace) { Stop(); return; }
            // behind the safety car the use is real, but no example for a normal lap
            if ((s.SessionFlags & (SessionFlags.Caution | SessionFlags.CautionWaving)) != 0) dirty = true;
            furthest = Math.Max(furthest, pct);   // a spin doesn't turn the lap back
            Advance(furthest);
        }

        void Start(double time)
        {
            measured = true; dirty = false;
            startLevel = low = level; startTime = time;
            lineLaps = -1;
            furthest = 0; point = 0;
        }

        void Advance(double part)
        {
            int to = Math.Min(Points, (int)(part * Points + 1e-9)), from = point;
            if (to <= from) return;
            double now = Math.Max(used[from], startLevel - level), before = used[from];
            for (int k = from + 1; k <= to; k++) used[k] = before + (now - before) * (k - from) / (to - from);
            point = to;
        }

        void Learn()
        {
            double total = used[Points];
            if (dirty || total <= 0.05 || average > 0 && (total < average * 0.8 || total > average * 1.2)) return;
            var next = new Profile { Laps = (profile != null ? profile.Laps : 0) + 1, Share = new double[Points + 1] };
            double weight = 1.0 / Math.Min(next.Laps, ProfileLaps);
            for (int k = 0; k <= Points; k++)
            {
                double old = profile != null ? profile.Share[k] : 0;
                next.Share[k] = Math.Min(1, old + (used[k] / total - old) * weight);
            }
            profile = next;
            Store?.Save("fuel-profile " + carTrack, next);
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            var f = snap.Fuel;
            average = f.AvgPerLap;
            var info = new FuelDeltaInfo { Average = f.AvgPerLap, HasProfile = profile != null };
            if (info.Average <= 0 && snap.IsRace && f.PreviousAvgPerLap > 0) { info.Average = f.PreviousAvgPerLap; info.AverageIsPrevious = true; }
            if (measured)
            {
                // once a lap, like the rows of the Fuel calculator: in a timed race the estimate moves all the time
                if (lineLaps < 0 && f.LapsToGo >= 0)
                {
                    lineLaps = f.LapsToGo + furthest;
                    if (Math.Abs(lineLaps - Math.Round(lineLaps)) < 0.02) lineLaps = Math.Round(lineLaps);
                }
                info.Measured = true;
                info.Used = used[point];
                info.Share = profile != null ? profile.Share[point] : (double)point / Points;
                info.LineLevel = startLevel;
                info.LineLapsToGo = lineLaps;
            }
            snap.FuelDelta = info;
        }

        /// <summary>
        /// The demo uses fuel evenly: this makes some parts of the lap thirstier and every lap a bit different. It is 0
        /// at the line, so the use per lap in the Fuel calculator stays the same.
        /// </summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            double p = s.LapDistPct;
            if (!(p > 0 && p < 1) || s.OnPitRoad) return;
            double lap = 0.12 * Math.Sin(s.LapCompleted * 2.4);
            s.FuelLevel = (float)Math.Max(0, s.FuelLevel - 0.06 * Math.Sin(6 * Math.PI * p) - lap * Math.Sin(Math.PI * p));
        }
    }
}
