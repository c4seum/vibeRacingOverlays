using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>One tire: what iRacing measured last, and how long the tire that is on the car now has been there.</summary>
    public sealed class TireInfo
    {
        /// <summary>Carcass temperature (°C) and tread left (0..1), left / middle / right as seen from the driver's seat; null = not measured yet.</summary>
        public float[] Temp, Wear;
        /// <summary>The measurement is of the tire that was on before: this one was fitted after it.</summary>
        public bool Previous;
        /// <summary>Laps on this tire; -1 = unknown (the app wasn't running when it was fitted).</summary>
        public int Laps = -1;
    }

    /// <summary>Result of <see cref="TiresModule"/>: the tires and when they were last measured.</summary>
    public sealed class TiresInfo
    {
        public static readonly TiresInfo Empty = new TiresInfo();

        /// <summary>Left front, right front, left rear, right rear.</summary>
        public TireInfo[] Tires = { new TireInfo(), new TireInfo(), new TireInfo(), new TireInfo() };
        /// <summary>Laps completed at the last measurement (iRacing measures all four together); -1 = none yet.</summary>
        public int MeasuredLap = -1;
    }

    /// <summary>
    /// iRacing doesn't give live tire values. What its telemetry does, from recordings of races and practice (GT3 and
    /// LMP3, end of 2026):
    /// - the values change in one frame, for all four tires, when a pit stop starts or the car is put back in the pits.
    ///   They are of the tires that come off: after a change they stay the same and don't go back to 100 %;
    /// - the tire boxes of the pit menu go off one by one while the crew changes them; what is still ticked when the
    ///   stop ends goes off together with PitstopActive;
    /// - LFTiresUsed and the other counters stayed at 1 through every change, so they are no use;
    /// - a car that is put back in the pits in practice has new tires;
    /// - at the start of a race the values are still those of the qualifying tires.
    /// </summary>
    public sealed class TiresModule : EngineModule
    {
        const float OnTrackSpeed = 5;       // m/s
        const float WearUp = 0.005f;        // more tread than before: another tire

        TireState[] seen;                   // the values in the last frame
        bool driven;                        // on the track since the start or since new tires: only then is a change a measurement
        bool wasOnTrack, wasActive, respawned;
        int lap = -1;                       // laps completed, to the nearest line
        int flags;
        int measuredLap = -1;
        readonly TireState[] measured = new TireState[4];
        readonly bool[] previous = new bool[4];
        readonly int[] fitted = new int[4]; // lap a tire was put on
        TiresInfo info = TiresInfo.Empty;

        const int Unknown = int.MinValue;

        public TiresModule() { Reset(); }

        public override void Reset()
        {
            seen = null;
            driven = wasOnTrack = wasActive = respawned = false;
            flags = 0;
            Start(Unknown, -1);
        }

        void Start(int fittedLap, int atLap)
        {
            measuredLap = -1;
            lap = atLap;
            driven = false;
            for (int i = 0; i < 4; i++) { measured[i] = null; previous[i] = false; fitted[i] = fittedLap; }
            info = null;
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            var car = s.Car;
            // the first frame after the car is put somewhere has a lap and a distance of 0
            if (s.IsOnTrack && s.Lap == 0 && s.LapCompleted == 0) { respawned = true; return; }
            if (car == null || !HasValues(car.Tires)) return;

            var entry = session.Session(s.SessionNum);
            bool race = entry != null && entry.IsRace;
            bool first = seen == null;
            bool put = s.IsOnTrack && (respawned || !wasOnTrack) && !first;   // in the car again, or put back in the pits
            int now = s.LapCompleted + (s.LapDistPct > 0.5f ? 1 : 0);
            // before the start the way to the line doesn't count, in practice the lap out of the pits does
            if (race) now = Math.Max(0, now);

            // no line crossed yet: the tires are as old as the session
            if (s.LapCompleted < 0 && (first || race && put)) Start(now, now);

            if (!first && driven && Changed(seen, car.Tires)) Measure(car.Tires, s.IsOnTrack ? now : lap);
            seen = car.Tires;

            if (s.IsOnTrack)
            {
                if (put && !race) for (int i = 0; i < 4; i++) Fit(i, now);
                if (now != lap) { lap = now; info = null; }
                if (!s.OnPitRoad && s.Speed > OnTrackSpeed) driven = true;
                respawned = false;
            }
            if (car.PitstopActive && wasActive)
                for (int i = 0; i < 4; i++)
                    if ((flags & ~car.PitServiceFlags & 1 << i) != 0) Fit(i, now);
            flags = car.PitServiceFlags;
            wasActive = car.PitstopActive;
            wasOnTrack = s.IsOnTrack;
        }

        void Measure(TireState[] tires, int atLap)
        {
            for (int i = 0; i < 4; i++)
            {
                // a change that wasn't seen (the app was closed for a while): it can only have been at the last measurement
                if (measured[i] != null && !previous[i] && Average(tires[i].Wear) > Average(measured[i].Wear) + WearUp) fitted[i] = measuredLap;
                measured[i] = tires[i];
                previous[i] = false;
            }
            measuredLap = Math.Max(0, atLap);
            info = null;
        }

        void Fit(int i, int onLap)
        {
            fitted[i] = onLap;
            previous[i] = measured[i] != null;
            driven = false;
            info = null;
        }

        static float Average(float[] v) { return (v[0] + v[1] + v[2]) / 3; }

        static bool HasValues(TireState[] tires)
        {
            foreach (var t in tires) if (t.Wear[0] > 0 || t.Wear[1] > 0 || t.Wear[2] > 0) return true;
            return false;
        }

        static bool Changed(TireState[] a, TireState[] b)
        {
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 3; k++)
                    if (a[i].Temp[k] != b[i].Temp[k] || a[i].Wear[k] != b[i].Wear[k]) return true;
            return false;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            // never changed after it is made, so the snapshots share it until something happens
            if (info == null)
            {
                var res = new TiresInfo { MeasuredLap = measuredLap };
                for (int i = 0; i < 4; i++)
                    res.Tires[i] = new TireInfo
                    {
                        Temp = measured[i]?.Temp, Wear = measured[i]?.Wear, Previous = previous[i],
                        Laps = fitted[i] == Unknown ? -1 : Math.Max(0, lap - fitted[i]),
                    };
                info = res;
            }
            snap.Tires = info;
        }

        // ---- demo: at the end of lap 2 the front tires are changed, at the player's own stop all four. Between them the
        // values stay the same, as in iRacing

        static readonly float[][] DemoTemp = { new[] { 86.4f, 89.1f, 93.7f }, new[] { 90.2f, 84.6f, 80.3f }, new[] { 84.9f, 87.7f, 90.8f }, new[] { 88.5f, 85.2f, 78.9f } };
        // tread used per lap
        static readonly float[][] DemoWear = { new[] { 0.006f, 0.010f, 0.011f }, new[] { 0.009f, 0.007f, 0.004f }, new[] { 0.008f, 0.012f, 0.012f }, new[] { 0.011f, 0.011f, 0.006f } };
        const double DemoStop = 2.004, DemoStopLength = 0.012;
        TireState[] demoTires;
        double demoStall = -1;
        int demoFrontLap, demoRearLap;

        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            double at = s.LapCompleted + s.LapDistPct, t = s.SessionTime;
            if (demoTires == null) demoTires = DemoTires(0, 0, 21);
            bool own = s.Car.InPitStall;
            if (own && demoStall < 0)
            {
                demoStall = t;
                demoTires = DemoTires((int)Math.Round(at) - demoFrontLap, (int)Math.Round(at) - demoRearLap, 0);
                demoFrontLap = demoRearLap = (int)Math.Round(at);
            }
            else if (!own) demoStall = -1;

            double done = (at - DemoStop) / DemoStopLength;
            if (done >= 0 && demoFrontLap == 0) { demoTires = DemoTires(2, 2, 0); demoFrontLap = 2; }
            s.Car.Tires = demoTires;
            if (own)
            {
                double stood = t - demoStall;
                s.Car.PitstopActive = true;
                s.Car.PitServiceFlags = stood < 1 ? 0x1F : stood < 5 ? 0x1C : stood < 7 ? 0x18 : 0x10;
            }
            else if (done >= 0 && done < 1)
            {
                s.Car.PitstopActive = true;
                s.Car.PitServiceFlags = done < 0.5 ? 0x13 : 0x10;
            }
        }

        static TireState[] DemoTires(int frontLaps, int rearLaps, float cold)
        {
            var res = new TireState[4];
            for (int i = 0; i < 4; i++)
            {
                int laps = i < 2 ? frontLaps : rearLaps, tire = i;
                res[i] = new TireState { ColdPressure = 152, Temp = new float[3], Wear = new float[3] };
                for (int k = 0; k < 3; k++) { res[i].Temp[k] = cold > 0 ? cold : DemoTemp[tire][k]; res[i].Wear[k] = 1 - DemoWear[tire][k] * laps; }
            }
            return res;
        }
    }
}
