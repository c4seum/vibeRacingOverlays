using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>One telemetry frame of the driver's inputs: pedals 0..1, steering in radians (+ = left).</summary>
    public readonly record struct InputSample(double Time, float Throttle, float Brake, float Clutch, float Steering, bool Abs);

    /// <summary>
    /// Result of <see cref="InputTraceModule"/>: the pedals and steering of the last seconds, every telemetry frame.
    /// Unlike the other results this is the live buffer itself, also in an older snapshot: snapshots come 20 times a second,
    /// a widget that draws more often still gets the newest frames, and nothing is copied for widgets that don't draw it.
    /// Any thread may read; only the module writes.
    /// </summary>
    public sealed class InputTraceInfo
    {
        /// <summary>The longest trace that is kept.</summary>
        public const double MaxSeconds = 15;
        const int Size = 1024;   // 15 s at 60 Hz is 900

        public static readonly InputTraceInfo Empty = new InputTraceInfo();

        readonly InputSample[] ring = new InputSample[Size];
        int next, count;

        internal void Clear() { lock (ring) count = 0; }

        internal void Add(in InputSample s)
        {
            lock (ring)
            {
                if (count > 0)
                {
                    double last = ring[(next + Size - 1) % Size].Time;
                    if (s.Time == last) return;      // the sim is paused
                    if (s.Time < last) count = 0;    // the clock went back: what is in it belongs to another moment
                }
                ring[next] = s;
                next = (next + 1) % Size;
                if (count < Size) count++;
            }
        }

        /// <summary>
        /// Copies the last seconds, oldest first, plus one sample before them (so a line can start at the edge).
        /// Returns how many; 0 = no data (not in the car). The array grows when it is too small.
        /// </summary>
        public int Read(ref InputSample[] into, double seconds)
        {
            lock (ring)
            {
                if (count == 0) return 0;
                double from = ring[(next + Size - 1) % Size].Time - seconds;
                int n = 1;
                while (n < count && ring[(next + Size - n) % Size].Time >= from) n++;
                if (into == null || into.Length < n) into = new InputSample[Size];
                int first = (next + Size - n) % Size, part = Math.Min(n, Size - first);
                Array.Copy(ring, first, into, 0, part);
                Array.Copy(ring, 0, into, part, n - part);
                return n;
            }
        }
    }

    public sealed class InputTraceModule : EngineModule
    {
        readonly InputTraceInfo trace = new InputTraceInfo();

        public override void Reset() { trace.Clear(); }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            var c = s.Car;
            // out of the car the pedals say nothing about this car, and the trace starts again when you get back in
            if (c == null || !s.IsOnTrack) { trace.Clear(); return; }
            trace.Add(new InputSample(s.SessionTime, c.Throttle, c.Brake, c.Clutch, c.Steering, c.AbsActive));
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session) { snap.Inputs = trace; }
    }
}
