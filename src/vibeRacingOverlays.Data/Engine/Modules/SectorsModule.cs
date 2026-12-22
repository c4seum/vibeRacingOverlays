using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>What a line of the sector times is about: nothing known, being driven now, done, or still the one of the lap before.</summary>
    public enum SectorState { Empty, Running, Done, Previous }

    /// <summary>A sector, or the whole lap.</summary>
    public struct SectorTime
    {
        public SectorState State;
        /// <summary>Seconds; for Running the time so far.</summary>
        public double Seconds;
        /// <summary>
        /// Difference to the player's best lap and to their best sectors of this session, as they were before this one
        /// was driven; null = there was nothing to compare with. Running lap: the sectors done so far.
        /// </summary>
        public double? VsBestLap, VsBestSectors;
        /// <summary>Faster than all the player's earlier ones of this session. Not set for the first: there was nothing to beat.</summary>
        public bool IsBest;
        /// <summary>False: driven in the pit lane, with an incident, under caution or before the start, so it is never a best one.</summary>
        public bool Counts;
    }

    /// <summary>Result of <see cref="SectorsModule"/>: sector times.</summary>
    public sealed class SectorsInfo
    {
        public static readonly SectorsInfo Empty = new SectorsInfo();

        /// <summary>One per sector of the track, in the order they are driven.</summary>
        public SectorTime[] Sectors = new SectorTime[0];
        public SectorTime Lap;
    }

    /// <summary>
    /// iRacing gives where the sectors start, but no sector times: measured here, from the moment the player crosses each
    /// limit (between two frames, so to about a millisecond). A sector only counts when it was driven from limit to limit:
    /// a reset, a tow or leaving the car stops the clock until the next limit.
    /// </summary>
    public sealed class SectorsModule : EngineModule
    {
        /// <summary>How long the finished lap stays in view before the new one takes its place.</summary>
        public const double HoldSeconds = 8;
        /// <summary>More of a lap than this in one frame is a jump (reset, tow), and longer than this between frames is a gap in the data.</summary>
        const double MaxStep = 0.05, MaxGap = 1;

        double[] starts = { 0 };
        double[] bestLap;              // the sectors of the best lap
        double bestLapTime;
        double[] best = new double[1]; // the best of each sector, 0 = none yet
        SectorTime[] now = new SectorTime[1], last = new SectorTime[1];
        SectorTime lastLap;

        int current = -1;              // the sector being timed, -1 = none: waiting for a limit
        double sectorStart, lapStart = double.NaN, lapEnd = double.NaN;
        double driven;                 // of the lap since the start of this sector; reversing counts back
        bool sectorDirty, lapDirty;

        double prevTime = double.NaN, prevPct = -1;
        int prevIncidents;

        public override void Reset()
        {
            int n = starts.Length;
            bestLap = null; bestLapTime = 0;
            best = new double[n];
            now = new SectorTime[n]; last = new SectorTime[n];
            lastLap = new SectorTime();
            lapEnd = double.NaN;
            prevTime = double.NaN; prevPct = -1;
            Stop();
        }

        /// <summary>The clock stops: what was done of this lap stays as the lap before, but it has no lap time.</summary>
        void Stop()
        {
            bool any = false;
            foreach (var r in now) any |= r.State == SectorState.Done;
            if (any) { FinishLap(); lastLap = new SectorTime(); }
            current = -1;
            lapStart = double.NaN;
        }

        void FinishLap()
        {
            var t = last; last = now; now = t;
            Array.Clear(now, 0, now.Length);
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            SetSectors(session.SectorStarts);
            double t = s.SessionTime, t0 = prevTime, p = s.LapDistPct, p0 = prevPct;
            if (t == t0) return;   // the same frame again
            bool driving = s.IsOnTrack && s.PlayerCarTowTime <= 0 && p >= 0 && p <= 1.001;
            prevTime = t;
            prevPct = driving ? p : -1;
            bool incident = s.Incidents > prevIncidents;
            prevIncidents = s.Incidents;
            if (!driving) { Stop(); return; }
            if (p0 < 0) return;

            double dt = t - t0, step = p - p0;
            step -= Math.Round(step);
            if (!(dt > 0 && dt <= MaxGap) || Math.Abs(step) > MaxStep) { Stop(); return; }

            if (step > 0)
                for (double done = 0; ;)
                {
                    // the next limit ahead that lies within this step
                    int k = -1; double at = double.MaxValue;
                    for (int i = 0; i < starts.Length; i++)
                    {
                        double x = starts[i] - p0;
                        x -= Math.Floor(x);
                        if (x > done && x <= step && x < at) { at = x; k = i; }
                    }
                    if (k < 0) break;
                    Cross(k, t0 + dt * at / step, at);
                    done = at;
                }
            driven += step;

            // after the crossings: it belongs to the sector the car is in now
            bool racing = s.SessionState == SessionState.Racing || s.SessionState == SessionState.Checkered;
            bool caution = (s.SessionFlags & (SessionFlags.Caution | SessionFlags.CautionWaving)) != 0;
            if (incident || s.OnPitRoad || caution || !racing) sectorDirty = lapDirty = true;
        }

        /// <param name="at">Where in this step the limit lies, as part of the lap.</param>
        void Cross(int k, double time, double at)
        {
            int n = starts.Length;
            if (current >= 0)
            {
                // over the limit, back and over it again (a spin on the line) is not a new sector
                double length = (current + 1 < n ? starts[current + 1] : 1) - starts[current];
                if (k != (current + 1) % n || driven + at < length / 2) return;
                FinishSector(current, time);
            }
            if (k == 0)
            {
                bool any = false;
                foreach (var r in now) any |= r.State == SectorState.Done;
                if (any)
                {
                    lastLap = !double.IsNaN(lapStart) ? Whole(time) : new SectorTime();
                    FinishLap();
                    lapEnd = time;
                }
                lapStart = time;
                lapDirty = false;
            }
            current = k;
            sectorStart = time;
            sectorDirty = false;
            driven = -at;
        }

        void FinishSector(int i, double time)
        {
            double sec = time - sectorStart;
            var r = new SectorTime { State = SectorState.Done, Seconds = sec, Counts = !sectorDirty };
            if (bestLap != null) r.VsBestLap = sec - bestLap[i];
            if (best[i] > 0) r.VsBestSectors = sec - best[i];
            if (r.Counts)
            {
                r.IsBest = best[i] > 0 && sec < best[i];
                if (best[i] <= 0 || sec < best[i]) best[i] = sec;
            }
            now[i] = r;
        }

        /// <summary>The lap that just ended, all its sectors in now.</summary>
        SectorTime Whole(double time)
        {
            var r = SoFar();
            r.State = SectorState.Done;
            r.Seconds = time - lapStart;
            r.Counts = !lapDirty;
            if (r.Counts)
            {
                r.IsBest = bestLapTime > 0 && r.Seconds < bestLapTime;
                if (bestLapTime <= 0 || r.IsBest)
                {
                    bestLapTime = r.Seconds;
                    bestLap = new double[now.Length];
                    for (int i = 0; i < now.Length; i++) bestLap[i] = now[i].Seconds;
                }
            }
            return r;
        }

        /// <summary>The differences of the sectors done in this lap added up; null before the first and when one of them has none.</summary>
        SectorTime SoFar()
        {
            double lap = 0, sectors = 0;
            bool any = false, hasLap = true, hasSectors = true;
            foreach (var r in now)
            {
                if (r.State != SectorState.Done) continue;
                any = true;
                if (r.VsBestLap.HasValue) lap += r.VsBestLap.Value; else hasLap = false;
                if (r.VsBestSectors.HasValue) sectors += r.VsBestSectors.Value; else hasSectors = false;
            }
            return new SectorTime { VsBestLap = any && hasLap ? lap : (double?)null, VsBestSectors = any && hasSectors ? sectors : (double?)null };
        }

        /// <summary>Another track: other sectors. The session info comes again now and then with the same ones, that changes nothing.</summary>
        void SetSectors(double[] given)
        {
            bool same = true;
            int n = 0;
            // the start / finish line is always a limit, also when iRacing lists no sectors (then the lap is one sector)
            for (int i = -1; i < given.Length && same; i++)
            {
                double at = i < 0 ? 0 : given[i];
                if (i >= 0 && !Usable(given, i)) continue;
                same = n < starts.Length && starts[n] == at;
                n++;
            }
            if (same && n == starts.Length) return;
            var list = new List<double> { 0 };
            for (int i = 0; i < given.Length; i++) if (Usable(given, i)) list.Add(given[i]);
            starts = list.ToArray();
            Reset();
        }

        // sorted by SessionInfo; 0 is added above, and the same limit twice would be a sector without length
        static bool Usable(double[] given, int i) { return given[i] > 0.001 && given[i] < 0.999 && (i == 0 || given[i] - given[i - 1] > 0.001); }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            int n = starts.Length;
            var info = new SectorsInfo { Sectors = new SectorTime[n] };
            bool hold = current == 0 && s.SessionTime - lapEnd < HoldSeconds;   // false while lapEnd is NaN
            for (int i = 0; i < n; i++)
            {
                if (hold) info.Sectors[i] = last[i];
                else if (now[i].State == SectorState.Done) info.Sectors[i] = now[i];
                else if (i == current) info.Sectors[i] = new SectorTime { State = SectorState.Running, Seconds = Math.Max(0, s.SessionTime - sectorStart), Counts = !sectorDirty };
                else info.Sectors[i] = Previous(last[i]);
            }
            if (hold) info.Lap = lastLap;
            else if (!double.IsNaN(lapStart))
            {
                info.Lap = SoFar();
                info.Lap.State = SectorState.Running;
                info.Lap.Seconds = Math.Max(0, s.SessionTime - lapStart);
                info.Lap.Counts = !lapDirty;
            }
            else info.Lap = Previous(lastLap);
            snap.Sectors = info;
        }

        static SectorTime Previous(SectorTime r)
        {
            if (r.State == SectorState.Done) r.State = SectorState.Previous;
            return r;
        }

        /// <summary>
        /// The demo drives every part of a lap equally fast, so all sectors would win or lose together. Moves the player up
        /// to 10 m around the inner sector limits, another way each lap: nobody sees it, but the sectors differ.
        /// </summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            const double Around = 0.015, Most = 0.0015;
            double p = s.LapDistPct;
            var given = session.SectorStarts;
            for (int i = 0; i < given.Length; i++)
            {
                double x = (p - given[i]) / Around;
                if (given[i] <= 0 || Math.Abs(x) >= 1) continue;
                double bump = (1 - x * x) * (1 - x * x);
                s.LapDistPct = (float)(p + Most * bump * Math.Sin(s.Lap * 2.4 + i * 1.7));
            }
        }
    }
}
