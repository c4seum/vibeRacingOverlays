using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>
    /// Follows one car round the track for <see cref="PitRejoinModule"/>: the time at 200 places per lap, its last clean
    /// lap, where it enters and leaves the pit lane, and what a stop cost without the time it stood still.
    /// Works from the distance alone, because iRacing only fills the lap times of a few cars.
    /// </summary>
    sealed class PitStopMeter
    {
        public const int Bins = 200;
        const int Ring = 512;                    // over two laps of crossing times
        const double StillMetres = 0.15, StillTime = 0.5;   // the positions of other cars don't change every frame, so a frame without movement isn't standing still
        // the loss is taken from before the entry until well after the exit: braking for the lane and getting up to speed
        // belong to it, and a GT3 car needs over half a kilometre for the second
        const double Before = 250, After = 700;   // metres
        /// <summary>A lap that much slower than the reference isn't taken over (traffic, a mistake), unless it happens three times in a row (rain).</summary>
        const double Slower = 1.03;

        readonly double[] time = new double[Ring];
        readonly long[] timeKey = new long[Ring];
        bool has;
        double lastT, lastPct, u;                // u = distance driven in laps; its fraction is the place on the lap
        double anchorT, anchorU;
        long lapStart = long.MinValue;
        bool lapClean;
        int slowLaps;
        // a stop that has left the lane but isn't up to speed yet
        bool pending;
        double entryU, exitU, pendingStood;
        bool stopOk;
        int before = 10, after = 28;              // Before and After in places

        /// <summary>Time from the line to each of the 200 places in the last clean lap (null = none yet), and that lap's time.</summary>
        public float[] Ref { get; private set; }
        public double RefLap { get { return Ref != null ? Ref[Bins] : 0; } }

        public bool OnPit { get; private set; }
        /// <summary>This visit to the pit lane was seen from its start (not a reset or tow to the pit box, or a start from there).</summary>
        public bool Entered { get; private set; }
        /// <summary>Standing still in the pit box now; <see cref="Stood"/>: how long, in this visit; <see cref="Stopped"/>: it has been in its box.</summary>
        public bool Standing { get; private set; }
        public bool Stopped { get; private set; }
        public double Stood { get; private set; }

        /// <summary>Set for one frame: the place (0..1) where the car crossed the start or the end of the pit lane, and a measured loss. NaN = not in this frame.</summary>
        public double SawEntry = double.NaN, SawExit = double.NaN, SawLoss = double.NaN;
        /// <summary>The parts of SawLoss before the entry (braking) and after the exit (getting up to speed).</summary>
        public double SawHead, SawTail;

        public PitStopMeter() { for (int i = 0; i < Ring; i++) timeKey[i] = long.MinValue; }

        /// <summary>The car isn't there, or was put somewhere else: nothing that was running counts (the clean lap stays).</summary>
        public void Break()
        {
            has = false; pending = false; Entered = false; Standing = false; Stopped = false; Stood = 0; OnPit = false;
            lapStart = long.MinValue;
        }

        /// <param name="spoiled">A caution, repairs or a tow: this lap and this stop don't count.</param>
        public void Update(double t, float pct, bool onPit, int surface, bool spoiled, double metres)
        {
            SawEntry = SawExit = SawLoss = double.NaN;
            if (pct < 0 || surface == (int)TrackSurface.NotInWorld) { if (has) Break(); return; }
            before = Math.Min(Bins / 10, (int)Math.Ceiling(Before / metres * Bins));
            after = Math.Min(Bins * 3 / 10, (int)Math.Ceiling(After / metres * Bins));
            double dt = t - lastT;
            if (has && dt == 0) return;
            double d = pct - lastPct;
            if (d < -0.5) d += 1; else if (d > 0.5) d -= 1;
            if (has)
            {
                // a reset or tow: further than any car drives. On some tracks the distance itself steps where the pit lane
                // joins the track, so away from the edges of the lane a small step is allowed
                bool jump = Math.Abs(d) * metres > 30 + 200 * dt;
                if (dt < 0 || dt > 1 || Math.Abs(d) > 0.02 || jump && (onPit != OnPit || surface == (int)TrackSurface.InPitStall)) Break();
            }
            if (!has)
            {
                has = true;
                lastT = t; lastPct = pct; u = pct; OnPit = onPit;
                anchorT = t; anchorU = u;
                lapClean = false;
                for (int i = 0; i < Ring; i++) timeKey[i] = long.MinValue;
                return;
            }

            double from = u;
            u += d;
            if (onPit || spoiled || surface == (int)TrackSurface.OffTrack) lapClean = false;
            if (spoiled) { stopOk = false; pending = false; }

            // ---- the pit lane
            if (onPit && !OnPit)
            {
                Entered = true; Stopped = false; Stood = 0; Standing = false;
                entryU = u; stopOk = !spoiled; pending = false;
                anchorT = t; anchorU = u;
                SawEntry = pct;
            }
            if (onPit)
            {
                if (Math.Abs(u - anchorU) * metres > StillMetres) { anchorT = t; anchorU = u; Standing = false; }
                else if (Standing) Stood += dt;
                else if (t - anchorT >= StillTime) { Standing = true; Stood += t - anchorT; }
                if (Standing && surface == (int)TrackSurface.InPitStall) Stopped = true;
            }
            else if (OnPit)
            {
                SawExit = pct;
                exitU = u; pendingStood = Stood;
                // driving through without stopping costs a few seconds less than a stop: not a measurement of a stop
                pending = Entered && Stopped && stopOk && exitU - entryU < 0.5;
                Entered = false; Stopped = false; Standing = false; Stood = 0;
            }
            OnPit = onPit;

            // ---- the 200 places passed in this frame
            if (d > 0)
            {
                long key = (long)Math.Floor(from * Bins) + 1, last = (long)Math.Floor(u * Bins);
                for (; key <= last; key++)
                {
                    int slot = (int)(((key % Ring) + Ring) % Ring);
                    // further back over the same place (a spin): the first time counts
                    if (timeKey[slot] == key) continue;
                    time[slot] = lastT + dt * (key / (double)Bins - from) / d;
                    timeKey[slot] = key;
                    Crossed(key);
                }
            }
            lastT = t; lastPct = pct;
        }

        bool At(long key, out double t)
        {
            int slot = (int)(((key % Ring) + Ring) % Ring);
            t = time[slot];
            return timeKey[slot] == key;
        }

        void Crossed(long key)
        {
            double now, then;
            At(key, out now);
            if (pending && key >= (long)Math.Ceiling(exitU * Bins) + after)
            {
                pending = false;
                long a = (long)Math.Floor(entryU * Bins) - before, e = (long)Math.Floor(entryU * Bins), x = (long)Math.Ceiling(exitU * Bins);
                double atEntry, atExit;
                if (Ref != null && At(a, out then) && At(e, out atEntry) && At(x, out atExit))
                {
                    double loss = now - then - pendingStood - RefBetween(a, key);
                    if (loss > 3 && loss < 120)
                    {
                        SawLoss = loss;
                        SawHead = Math.Max(0, Math.Min(loss / 2, atEntry - then - RefBetween(a, e)));
                        SawTail = Math.Max(0, Math.Min(loss / 2, now - atExit - RefBetween(x, key)));
                    }
                }
            }
            if (key % Bins != 0) return;
            if (lapClean && lapStart == key - Bins && At(lapStart, out then)) TakeLap(lapStart, then, now - then);
            lapStart = key;
            lapClean = !OnPit;
        }

        void TakeLap(long start, double t0, double lap)
        {
            if (lap < 10) return;
            if (Ref != null && lap > RefLap * Slower && ++slowLaps < 3) return;
            slowLaps = 0;
            var r = new float[Bins + 1];
            for (int i = 1; i <= Bins; i++)
            {
                double t;
                if (!At(start + i, out t)) return;
                r[i] = (float)(t - t0);
            }
            Ref = r;
        }

        double RefBetween(long a, long b)
        {
            long la = (long)Math.Floor(a / (double)Bins), lb = (long)Math.Floor(b / (double)Bins);
            return (lb - la) * RefLap + Ref[b - lb * Bins] - Ref[a - la * Bins];
        }
    }
}
