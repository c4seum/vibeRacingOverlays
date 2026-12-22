namespace vibeRacingOverlays.Data.Telemetry
{
    /// <summary>
    /// The player's own car in the demo: an imaginary closed track with corners, and the pedals, steering, gears and
    /// speed that fit it, all from the place on the lap. Its shape can be driven back from the heading and the distance.
    /// </summary>
    static class DemoCar
    {
        const int N = 2000;
        static readonly float[] heading = new float[N], curve = new float[N], speed = new float[N], accel = new float[N];

        public static void Build(double lengthM)
        {
            const int Fine = 20000;
            var px = new double[Fine + 1]; var py = new double[Fine + 1]; var len = new double[Fine + 1];
            for (int i = 0; i <= Fine; i++)
            {
                double a = -2 * Math.PI * i / Fine;   // clockwise
                double r = 1 + 0.28 * Math.Cos(2 * a) + 0.14 * Math.Sin(3 * a) + 0.055 * Math.Cos(5 * a + 1) + 0.03 * Math.Sin(9 * a);
                px[i] = 1.5 * r * Math.Cos(a); py[i] = r * Math.Sin(a);
                if (i > 0) len[i] = len[i - 1] + Math.Sqrt((px[i] - px[i - 1]) * (px[i] - px[i - 1]) + (py[i] - py[i - 1]) * (py[i] - py[i - 1]));
            }
            double scale = lengthM / len[Fine], step = lengthM / N;
            var h = new double[N + 1];
            for (int i = 0, j = 1; i <= N; i++)
            {
                double at = len[Fine] * i / N;
                while (j < Fine && len[j] < at) j++;
                h[i] = Math.Atan2(px[j] - px[j - 1], py[j] - py[j - 1]);   // clockwise from north (+y)
            }
            for (int i = 0; i < N; i++)
            {
                double d = h[i + 1] - h[i];
                d -= 2 * Math.PI * Math.Round(d / (2 * Math.PI));
                heading[i] = (float)h[i];
                curve[i] = (float)(d / step);
            }
            var v = new double[N];
            for (int i = 0; i < N; i++) v[i] = Math.Min(74, Math.Max(20, Math.Sqrt(5 / Math.Max(1e-5, Math.Abs(curve[i])))));
            // twice round, so the end of the lap fits the start: braking 13 m/s2, accelerating 6 minus drag
            for (int k = 2 * N; k > 0; k--) { int i = k % N, b = (k - 1) % N; v[b] = Math.Min(v[b], Math.Sqrt(v[i] * v[i] + 2 * 13 * step)); }
            for (int k = 0; k < 2 * N; k++) { int i = k % N, b = (k + 1) % N; v[b] = Math.Min(v[b], Math.Sqrt(v[i] * v[i] + 2 * (6 - v[i] / 14) * step)); }
            for (int i = 0; i < N; i++)
            {
                speed[i] = (float)v[i];
                accel[i] = (float)((v[(i + 3) % N] * v[(i + 3) % N] - v[i] * v[i]) / (2 * 3 * step));
            }
        }

        /// <param name="pct">Place on the lap 0..1.</param>
        public static PlayerCarState At(double pct, double sessionTime, bool pitLane, bool standing)
        {
            int i = Math.Max(0, Math.Min(N - 1, (int)(pct * N)));
            float v = standing ? 0 : pitLane ? 22 : speed[i], a = pitLane || standing ? 0 : accel[i];
            float brake = a < -2.5f ? Math.Min(1, -a / 13.5f) : 0;
            int gear = v < 1 ? 0 : Math.Min(6, 1 + (int)(v / 12.5f));
            var c = new PlayerCarState
            {
                SessionTime = sessionTime,
                Throttle = standing || brake > 0 ? 0 : pitLane ? 0.3f : Math.Max(0.15f, Math.Min(1, 0.55f + a / 5)),
                Brake = brake, Clutch = standing ? 1 : 0,
                Steering = -curve[i] * 45, SteeringMax = 7.85f,
                Gear = gear, Rpm = gear == 0 ? 1800 : 4200 + (v - (gear - 1) * 12.5f) / 12.5f * 3400, Speed = v,
                AbsActive = brake > 0.9f && (int)(sessionTime * 5) % 3 != 0,
                Warnings = pitLane && !standing ? EngineWarnings.PitSpeedLimiter : 0,
                Spotter = CarLeftRight.Clear,
                Surface = standing ? TrackSurface.InPitStall : pitLane ? TrackSurface.ApproachingPits : TrackSurface.OnTrack,
                OnPitRoad = pitLane, InPitStall = standing,
                YawNorth = heading[i], VelocityX = v,
                Wetness = TrackWetness.Dry, WindSpeed = 4.2f, WindDir = 0.9f,
                BrakeBias = 54.2f, TractionControl = 4, Abs = 5, EngineMap = 2,
                PitServiceFuel = 40, PitServiceFlags = 0x1F,
            };
            for (int t = 0; t < 4; t++)
                c.Tires[t] = new TireState { Temp = new[] { 84f + t, 82f + t, 79f + t }, Wear = new[] { 0.93f - t * 0.01f, 0.95f - t * 0.01f, 0.94f - t * 0.01f }, ColdPressure = 152 };
            return c;
        }
    }
}
