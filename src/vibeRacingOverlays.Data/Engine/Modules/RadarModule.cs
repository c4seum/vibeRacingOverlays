using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>A car close by on the track.</summary>
    public readonly struct RadarCar
    {
        public readonly int CarIdx;
        /// <summary>Metres along the track from the player's car to this one, + = ahead. In steps of <see cref="RadarModule.Step"/>.</summary>
        public readonly float Metres;
        /// <summary>-1 = alongside on the left, 1 = on the right, 0 = not alongside, or alongside but the side isn't certain.</summary>
        public readonly int Side;
        public RadarCar(int carIdx, float metres, int side) { CarIdx = carIdx; Metres = metres; Side = side; }
    }

    /// <summary>
    /// Result of <see cref="RadarModule"/>: the cars alongside and close by. Left and Right are iRacing's own spotter; which
    /// car that is, is worked out from the distances. A side with more cars than <see cref="Cars"/> has for it: a car is
    /// there, but not known where along yours.
    /// </summary>
    public sealed class RadarInfo
    {
        public static readonly RadarInfo Empty = new RadarInfo();
        /// <summary>The spotter works (in the car, not in the pit box). False says nothing about the track being clear.</summary>
        public bool Active;
        /// <summary>Number of cars alongside on each side (0..2).</summary>
        public int Left, Right;
        /// <summary>Within <see cref="RadarModule.MaxRange"/> metres, never the player.</summary>
        public RadarCar[] Cars = new RadarCar[0];
    }

    /// <summary>
    /// iRacing says on which side there are cars, not which cars or how far sideways. This finds the car that goes with a
    /// side: the nearest one along the track, only when no other car could be it, and keeps that while it stays alongside.
    /// With a car on both sides at once out of nothing, the two can't be told apart: then they get no side.
    /// </summary>
    public sealed class RadarModule : EngineModule
    {
        public const float MaxRange = 60;
        /// <summary>iRacing doesn't give the length of a car: about that of a GT3.</summary>
        public const float CarLength = 4.8f;
        /// <summary>Distances change in these steps, so small jitter doesn't redraw the widget all the time.</summary>
        public const float Step = 0.25f;
        /// <summary>Further apart than this along the track, a car isn't the one the spotter means (a car length with room for lag and the line through a corner).</summary>
        const float Alongside = 8;
        /// <summary>The next car has to be this much further away before the nearest is surely the one.</summary>
        const float Margin = 2;

        readonly float[] metres = new float[TelemetryState.MaxCars];   // NaN = not close by
        readonly float[] shown = new float[TelemetryState.MaxCars];
        readonly int[] side = new int[TelemetryState.MaxCars];
        int left, right;
        bool active, leftSure, rightSure;   // sure: which cars are on that side

        public RadarModule() { Reset(); }

        public override void Reset()
        {
            left = right = 0;
            active = false;
            for (int i = 0; i < metres.Length; i++) { metres[i] = shown[i] = float.NaN; side[i] = 0; }
        }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            int me = s.PlayerCarIdx;
            var spotter = s.Car != null ? s.Car.Spotter : CarLeftRight.Off;
            active = s.IsOnTrack && me >= 0 && me < metres.Length && spotter != CarLeftRight.Off && !s.Car.InPitStall;
            if (!active) { if (left + right > 0 || !float.IsNaN(Nearest())) Reset(); return; }

            left = spotter == CarLeftRight.TwoLeft ? 2 : spotter == CarLeftRight.Left || spotter == CarLeftRight.Both ? 1 : 0;
            right = spotter == CarLeftRight.TwoRight ? 2 : spotter == CarLeftRight.Right || spotter == CarLeftRight.Both ? 1 : 0;

            double length = session.TrackLengthKm * 1000, at = s.CarIdxLapDistPct[me];
            for (int i = 0; i < metres.Length; i++)
            {
                float m = float.NaN;
                // the pit lane is a road of its own next to the track: only cars on the same one count
                if (i != me && length > 0 && at >= 0 && s.CarIdxLapDistPct[i] >= 0 && s.CarIdxTrackSurface[i] >= 0
                    && s.CarIdxTrackSurface[i] != (int)TrackSurface.InPitStall && s.CarIdxOnPitRoad[i] == s.CarIdxOnPitRoad[me])
                {
                    double d = s.CarIdxLapDistPct[i] - at;
                    d -= Math.Round(d);   // over the line
                    m = (float)(d * length);
                    if (Math.Abs(m) > MaxRange) m = float.NaN;
                }
                metres[i] = m;
                if (float.IsNaN(m)) shown[i] = m;
                else if (float.IsNaN(shown[i]) || Math.Abs(m - shown[i]) >= Step) shown[i] = (float)Math.Round(m / Step) * Step;
                if (!(Math.Abs(m) <= Alongside)) side[i] = 0;
            }
            // another car took the place of the one we had there
            for (int i = 0; i < side.Length; i++)
                if (side[i] != 0 && Math.Abs(metres[i]) > CarLength + 1 && NearestOf(0, -1) is int j && j >= 0 && Math.Abs(metres[j]) <= Math.Abs(metres[i]) - Margin) side[i] = 0;
            leftSure = Settle(-1, left);
            rightSure = Settle(1, right);
            int needLeft = left - Count(-1), needRight = right - Count(1);
            // one of each left to find: which is which can't be known
            if (needLeft > 0 && needRight <= 0) Find(-1, needLeft);
            else if (needRight > 0 && needLeft <= 0) Find(1, needRight);
        }

        float Nearest()
        {
            for (int i = 0; i < metres.Length; i++) if (!float.IsNaN(metres[i])) return metres[i];
            return float.NaN;
        }

        int Count(int which)
        {
            int n = 0;
            for (int i = 0; i < side.Length; i++) if (side[i] == which) n++;
            return n;
        }

        /// <summary>
        /// Fewer cars on this side than we thought: the furthest one has left. When they are about as far, that isn't
        /// certain (false): they keep the side, so they aren't taken for a car on the other one, but it isn't shown.
        /// </summary>
        bool Settle(int which, int count)
        {
            int have = Count(which);
            if (have <= count) return true;
            if (count > 0 && !Clear(which, count)) return false;
            for (; have > count; have--) side[Furthest(which)] = 0;
            return true;
        }

        /// <summary>Gives the side to the nearest cars without one, if it is clear which those are.</summary>
        void Find(int which, int count)
        {
            if (!Clear(0, count)) return;
            for (; count > 0; count--)
            {
                int i = NearestOf(0, -1);
                if (i < 0) return;
                side[i] = which;
            }
        }

        /// <summary>True when the nearest <paramref name="count"/> cars of a group are surely nearer than the rest of it.</summary>
        bool Clear(int group, int count)
        {
            float last = -1;
            int n = 0;
            for (int i = NearestOf(group, -1); i >= 0; i = NearestOf(group, i))
            {
                float d = Math.Abs(metres[i]);
                if (++n > count) return d - last >= Margin;
                last = d;
            }
            return true;
        }

        /// <summary>The next car of a group in order of distance, after car <paramref name="after"/> (-1 = the first); -1 = none.</summary>
        int NearestOf(int group, int after)
        {
            int best = -1;
            for (int i = 0; i < metres.Length; i++)
            {
                if (side[i] != group || i == after || !(Math.Abs(metres[i]) <= Alongside)) continue;
                if (after >= 0 && !Before(after, i)) continue;
                if (best < 0 || Before(i, best)) best = i;
            }
            return best;
        }

        bool Before(int a, int b)
        {
            float x = Math.Abs(metres[a]), y = Math.Abs(metres[b]);
            return x < y || x == y && a < b;
        }

        int Furthest(int group)
        {
            int best = -1;
            for (int i = 0; i < side.Length; i++) if (side[i] == group && (best < 0 || Before(best, i))) best = i;
            return best;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            if (!active) { snap.Radar = RadarInfo.Empty; return; }
            int n = 0;
            for (int i = 0; i < shown.Length; i++) if (!float.IsNaN(shown[i])) n++;
            var cars = new RadarCar[n];
            n = 0;
            for (int i = 0; i < shown.Length; i++) if (!float.IsNaN(shown[i])) cars[n++] = new RadarCar(i, shown[i], side[i] < 0 && leftSure || side[i] > 0 && rightSure ? side[i] : 0);
            snap.Radar = new RadarInfo { Active = true, Left = left, Right = right, Cars = cars };
        }

        // ---------------------------------------------------------------- demo

        // metres to the player by the second of the 120 s round of the demo's events (free of the spin and the pit stop)
        static readonly float[] ATime = { -8, -4, 4, 12, 18, 24, 26, 31, 36, 44, 48, 52 }, AMetres = { 21, 3.5f, 1.5f, -2, 4, 21, 21, 3.5f, -1, 1.5f, 8, 21 };
        static readonly float[] BTime = { -5, -1, 5, 9, 14, 18, 28, 33, 42, 47, 51 }, BMetres = { -14, -4, -1, 3, -6, -14, -14, -3.5f, 2.5f, -6, -14 };

        static float At(float[] time, float[] value, double t)
        {
            if (t <= time[0]) return value[0];
            for (int i = 1; i < time.Length; i++)
                if (t < time[i])
                {
                    double f = (t - time[i - 1]) / (time[i] - time[i - 1]);
                    return (float)(value[i - 1] + (value[i] - value[i - 1]) * f * f * (3 - 2 * f));
                }
            return value[value.Length - 1];
        }

        /// <summary>
        /// The race demo always has a car 21 m ahead (a lap up) and one 14 m behind (a lap down): with events they come
        /// alongside, first one on each side, then both on the right. Practice has no such cars, so there only the
        /// spotter speaks: how it looks when no car fits.
        /// </summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            int me = s.PlayerCarIdx;
            if (!events || s.Car == null || me < 0 || s.OnPitRoad) return;
            double t = s.SessionTime % 120, length = session.TrackLengthKm * 1000;
            if (t > 110) t -= 120;
            var sess = session.Session(s.SessionNum);
            if (sess == null || !sess.IsRace)
            {
                if (t < 20) s.Car.Spotter = t < 8 ? CarLeftRight.Left : t < 14 ? CarLeftRight.TwoLeft : CarLeftRight.Right;
                return;
            }
            double at = s.CarIdxLap[me] - 1 + s.CarIdxLapDistPct[me];
            int a = Lapping(s, at, 1.003), b = Lapping(s, at, -1.002);
            if (a >= 0) Move(s, session, a, at + 1 + At(ATime, AMetres, t) / length);
            if (b >= 0) Move(s, session, b, at - 1 + At(BTime, BMetres, t) / length);
            int l = 0, r = 0;
            for (int i = 0; i < TelemetryState.MaxCars; i++)
            {
                if (i == me || s.CarIdxOnPitRoad[i] || s.CarIdxTrackSurface[i] < 0 || s.CarIdxLapDistPct[i] < 0) continue;
                double d = s.CarIdxLapDistPct[i] - s.CarIdxLapDistPct[me];
                d -= Math.Round(d);
                if (Math.Abs(d * length) > CarLength) continue;
                if (i == b || i == a && t > 25) r++; else l++;
            }
            s.Car.Spotter = l > 0 && r > 0 ? CarLeftRight.Both : l > 1 ? CarLeftRight.TwoLeft : r > 1 ? CarLeftRight.TwoRight
                : l > 0 ? CarLeftRight.Left : r > 0 ? CarLeftRight.Right : CarLeftRight.Clear;
        }

        static int Lapping(TelemetryState s, double at, double laps)
        {
            for (int i = 0; i < TelemetryState.MaxCars; i++)
                if (i != s.PlayerCarIdx && s.CarIdxTrackSurface[i] >= 0 && Math.Abs(s.CarIdxLap[i] - 1 + s.CarIdxLapDistPct[i] - at - laps) < 0.00002) return i;
            return -1;
        }

        static void Move(TelemetryState s, SessionInfo session, int i, double progress)
        {
            int lap = (int)Math.Floor(progress);
            s.CarIdxLap[i] = lap + 1;
            s.CarIdxLapCompleted[i] = lap;
            s.CarIdxLapDistPct[i] = (float)(progress - lap);
            DriverEntry d;
            if (session.Drivers.TryGetValue(i, out d)) s.CarIdxEstTime[i] = (float)(s.CarIdxLapDistPct[i] * d.CarClassEstLapTime);
        }
    }
}
