namespace vibeRacingOverlays.Data.Telemetry
{
    /// <summary>
    /// The player's own car in the demo: an imaginary closed track with corners, and the pedals, steering, gears and
    /// speed that fit it, all from the place on the lap. Its shape can be driven back from the heading and the distance.
    /// The speed is what a car can do there (grip shared between turning and braking, power, drag), so the
    /// pedals that follow from it build up, trail off and hold like a driver's.
    /// </summary>
    static class DemoCar
    {
        const int N = 2000;
        static readonly float[] heading = new float[N], curve = new float[N], speed = new float[N], gas = new float[N], brakes = new float[N];

        // m/s2: grip in a corner, braking and driving off; the engine gives Power / speed. The corners of this track are
        // wide: with so little grip in them there are 11 brake zones and a lap takes 138 s, like the cars of the demo field
        const double CornerGrip = 5, BrakeGrip = 15, Traction = 8.5, Power = 300;
        static double Drag(double v) { return 0.15 + 0.0007 * v * v; }

        public static void Build(double lengthM)
        {
            const int Fine = 20000;
            (double X, double Y) Place(double lap)
            {
                double a = -2 * Math.PI * lap;   // clockwise
                double r = 1 + 0.28 * Math.Cos(2 * a) + 0.14 * Math.Sin(3 * a) + 0.055 * Math.Cos(5 * a + 1) + 0.03 * Math.Sin(9 * a);
                return (1.5 * r * Math.Cos(a), r * Math.Sin(a));
            }
            var len = new double[Fine + 1];
            for (int i = 1; i <= Fine; i++)
            {
                var p = Place((i - 1.0) / Fine); var q = Place((double)i / Fine);
                len[i] = len[i - 1] + Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y));
            }
            double step = lengthM / N;
            var h = new double[N + 1];
            for (int i = 0, j = 1; i <= N; i++)
            {
                double at = len[Fine] * i / N;
                while (j < Fine && len[j] < at) j++;
                // the exact place between two fine steps: rounding it would make the curvature (and so the pedals) flicker
                double lap = (j - 1 + (at - len[j - 1]) / (len[j] - len[j - 1])) / Fine;
                var p = Place(lap - 1e-5); var q = Place(lap + 1e-5);
                h[i] = Math.Atan2(q.X - p.X, q.Y - p.Y);   // clockwise from north (+y)
            }
            for (int i = 0; i < N; i++)
            {
                heading[i] = (float)h[i];
                curve[i] = (float)(Turn(h[i], h[i + 1]) / step);
            }

            var v = new double[N];
            for (int i = 0; i < N; i++) v[i] = Math.Min(78, Math.Sqrt(CornerGrip / Math.Max(1e-5, Math.Abs(curve[i]))));
            // what turning leaves of the grip
            double Left(int i, double speed) { double side = speed * speed * Math.Abs(curve[i]) / CornerGrip; return Math.Sqrt(Math.Max(0, 1 - side * side)); }
            // twice round, so the end of the lap fits the start
            for (int k = 2 * N; k > 0; k--)
            {
                int i = k % N, b = (k - 1) % N;
                v[b] = Math.Min(v[b], Math.Sqrt(v[i] * v[i] + 2 * (BrakeGrip * Left(i, v[i]) + Drag(v[i])) * step));
            }
            for (int k = 0; k < 2 * N; k++)
            {
                int i = k % N, b = (k + 1) % N;
                v[b] = Math.Min(v[b], Math.Sqrt(v[i] * v[i] + 2 * (Math.Min(Power / v[i], Traction * Left(i, v[i])) - Drag(v[i])) * step));
            }
            var g = new double[N]; var br = new double[N];
            for (int i = 0; i < N; i++)
            {
                double next = v[(i + 1) % N], push = (next * next - v[i] * v[i]) / (2 * step) + Drag(v[i]);
                g[i] = Math.Max(0, Math.Min(1, push / Math.Min(Traction, Power / v[i])));
                br[i] = Math.Max(0, Math.Min(1, -push / BrakeGrip));
            }
            // feet take time: about 0.2 s from nothing to full
            for (int pass = 0; pass < 2; pass++) { Smooth(g, 3); Smooth(br, 2); }
            for (int i = 0; i < N; i++)
            {
                speed[i] = (float)v[i];
                gas[i] = (float)(g[i] < 0.02 ? 0 : g[i] > 0.985 ? 1 : g[i]);
                brakes[i] = (float)(br[i] < 0.02 ? 0 : br[i]);
            }
        }

        /// <summary>The shortest turn from one heading to another, in radians.</summary>
        static double Turn(double from, double to) { double d = to - from; return d - 2 * Math.PI * Math.Round(d / (2 * Math.PI)); }

        /// <summary>The average of the places up to <paramref name="reach"/> away, around the lap.</summary>
        static void Smooth(double[] a, int reach)
        {
            var from = (double[])a.Clone();
            for (int i = 0; i < N; i++)
            {
                double sum = 0;
                for (int k = -reach; k <= reach; k++) sum += from[(i + k + N) % N];
                a[i] = sum / (2 * reach + 1);
            }
        }

        /// <param name="pct">Place on the lap 0..1.</param>
        public static PlayerCarState At(double pct, double sessionTime, bool pitLane, bool standing)
        {
            // between two places: a frame is less than a step, so rounding would make stairs in the pedals
            double at = Math.Max(0, Math.Min(0.999999, pct)) * N;
            int i = (int)at, j = (i + 1) % N;
            float part = (float)(at - i);
            float Mid(float[] a) { return a[i] + (a[j] - a[i]) * part; }
            float v = standing ? 0 : pitLane ? 22 : Mid(speed), brake = pitLane || standing ? 0 : Mid(brakes), bend = Mid(curve);
            int gear = v < 1 ? 0 : Math.Min(6, 1 + (int)(v / 12.5f));
            var c = new PlayerCarState
            {
                SessionTime = sessionTime,
                Throttle = standing ? 0 : pitLane ? 0.3f : Mid(gas),
                Brake = brake, Clutch = standing ? 1 : 0,
                Steering = standing ? 0 : -bend * (90 + v * v * 0.03f), SteeringMax = 7.85f,   // more wheel at speed: understeer
                Gear = gear, Rpm = gear == 0 ? 1800 : 4200 + (v - (gear - 1) * 12.5f) / 12.5f * 3400, Speed = v,
                AbsActive = brake > 0.7f && (int)(sessionTime * 12) % 4 != 0,
                Warnings = pitLane && !standing ? EngineWarnings.PitSpeedLimiter : 0,
                Spotter = CarLeftRight.Clear,
                Surface = standing ? TrackSurface.InPitStall : pitLane ? TrackSurface.ApproachingPits : TrackSurface.OnTrack,
                OnPitRoad = pitLane, InPitStall = standing,
                YawNorth = heading[i] + (float)Turn(heading[i], heading[j]) * part, VelocityX = v,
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
