using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>What the driver can adjust from the seat (iRacing's dc... values).</summary>
    public enum CarSetting { BrakeBias, TractionControl, TractionControl2, Abs, AntiRollFront, AntiRollRear, EngineMap, FuelMixture, ThrottleShape }

    /// <summary>Result of <see cref="CarSettingsModule"/>: the in-car adjustments and their last change. Never changed after it is made.</summary>
    public sealed class CarSettingsInfo
    {
        public static readonly CarSettingsInfo Empty = new CarSettingsInfo();

        internal readonly float?[] Values = new float?[CarSettingsModule.Count];
        internal readonly double[] Times = new double[CarSettingsModule.Count];
        internal readonly int[] Steps = new int[CarSettingsModule.Count];

        /// <summary>The value now; null = this car doesn't have it.</summary>
        public float? Value(CarSetting c) { return Values[(int)c]; }
        /// <summary>The last change the driver made: 1 = up, -1 = down, 0 = none since getting in the car.</summary>
        public int Step(CarSetting c) { return Steps[(int)c]; }
        /// <summary>Session time of that change (only with a <see cref="Step"/>).</summary>
        public double ChangedAt(CarSetting c) { return Times[(int)c]; }
    }

    /// <summary>
    /// Tells a change by the driver from every other one: another car, another setup in the garage, or iRacing filling in
    /// the values just after getting in are new starting values, not changes.
    /// </summary>
    public sealed class CarSettingsModule : EngineModule
    {
        internal const int Count = 9;
        /// <summary>After getting in the car, values may still be on their way: that long they only set the starting point.</summary>
        const double Settle = 1;
        /// <summary>Smaller differences are rounding; the finest brake bias step is well above it.</summary>
        const float Smallest = 0.01f;

        readonly float?[] known = new float?[Count];
        readonly double[] times = new double[Count];
        readonly int[] steps = new int[Count];
        double inCarSince = -1;   // session time; -1 = not in the car
        string car;
        bool dirty = true;
        CarSettingsInfo info = CarSettingsInfo.Empty;

        public override void Reset()
        {
            inCarSince = -1;
            car = null;
            Forget();
        }

        void Forget()
        {
            Array.Clear(steps, 0, Count);
            dirty = true;
        }

        static float? Read(PlayerCarState c, int i)
        {
            if (c == null) return null;
            switch ((CarSetting)i)
            {
                case CarSetting.BrakeBias: return c.BrakeBias;
                case CarSetting.TractionControl: return c.TractionControl;
                case CarSetting.TractionControl2: return c.TractionControl2;
                case CarSetting.Abs: return c.Abs;
                case CarSetting.AntiRollFront: return c.AntiRollFront;
                case CarSetting.AntiRollRear: return c.AntiRollRear;
                case CarSetting.EngineMap: return c.EngineMap;
                case CarSetting.FuelMixture: return c.FuelMixture;
                default: return c.ThrottleShape;
            }
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime;
            string now = session?.Player?.CarPath;
            if (!s.IsOnTrack || s.Car == null || now != car)
            {
                if (inCarSince >= 0 || now != car) Forget();
                inCarSince = -1;
                car = now;
            }
            if (s.IsOnTrack && s.Car != null && (inCarSince < 0 || t < inCarSince)) { inCarSince = Math.Max(0, t); Forget(); }
            bool settled = inCarSince >= 0 && t - inCarSince >= Settle;

            for (int i = 0; i < Count; i++)
            {
                float? v = Read(s.Car, i), old = known[i];
                if (v.HasValue == old.HasValue && (!v.HasValue || Math.Abs(v.Value - old.Value) < Smallest)) continue;
                known[i] = v;
                dirty = true;
                // a value that appears or goes away isn't a change either
                bool driver = settled && v.HasValue && old.HasValue;
                steps[i] = !driver ? 0 : v.Value > old.Value ? 1 : -1;
                times[i] = t;
            }
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            if (dirty)
            {
                dirty = false;
                info = new CarSettingsInfo();
                Array.Copy(known, info.Values, Count);
                Array.Copy(times, info.Times, Count);
                Array.Copy(steps, info.Steps, Count);
            }
            snap.CarSettings = info;
        }

        /// <summary>Every 8 s the driver changes something; after eight turns all is as it was. The first is 4 s into a turn.</summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            if (!events || s.Car == null) return;
            int turn = (int)Math.Floor((s.SessionTime + 4) / 8) % 8;
            var c = s.Car;
            c.BrakeBias += turn >= 1 && turn < 5 ? 0.5f : 0;
            c.TractionControl += turn >= 2 && turn < 6 ? -1 : 0;
            c.Abs += turn >= 3 && turn < 7 ? 1 : 0;
            c.EngineMap += turn >= 4 ? 1 : 0;   // back to the start with turn 0
        }
    }
}
