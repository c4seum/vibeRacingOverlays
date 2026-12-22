using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>One time through a corner. Speeds in m/s, NaN = not known. Never changed after it is made.</summary>
    public sealed class CornerPass
    {
        /// <summary>1 = the first corner after the start line. Our own count, not the official turn number.</summary>
        public int Number;
        /// <summary>Speed when the brake went down (NaN: a corner without braking) and the lowest speed.</summary>
        public float Brake = float.NaN, Min = float.NaN;
        /// <summary>The same in the best clean lap, as it was when this corner was driven.</summary>
        public float BestBrake = float.NaN, BestMin = float.NaN;
    }

    /// <summary>Result of <see cref="CornerSpeedModule"/>: braking and minimum speeds per corner.</summary>
    public sealed class CornerSpeedInfo
    {
        public static readonly CornerSpeedInfo Empty = new CornerSpeedInfo();
        /// <summary>False until a clean lap has shown where the corners are.</summary>
        public bool Learned;
        public int CornerCount;
        /// <summary>The corners driven, the last one first.</summary>
        public CornerPass[] Recent = new CornerPass[0];
    }

    /// <summary>
    /// Finds the corners in the player's own clean laps and measures the speed at braking and the lowest speed in each.
    /// A lap is kept as pieces of about 10 m with the lowest speed in it. A corner is a place where the speed drops and
    /// rises again by enough. The numbers never change during a session: the first clean lap decides, and only a next
    /// session corrects them, once, with the median of three laps (a lift for traffic is no corner).
    /// </summary>
    public sealed class CornerSpeedModule : EngineModule
    {
        const double PieceM = 10;
        const float Drop = 2.5f;          // m/s (9 km/h) down and up again: less is a lift or a double apex, not a corner
        const double MergeM = 80;         // two low points closer than this are one corner (a tight chicane)
        const double MaxStepM = 100;      // further in one frame: a reset or a teleport
        const float BrakeOn = 0.10f, BrakeOff = 0.05f;
        const float Faster = 1.5f;        // m/s above the speed of a brake press: that was a tap, the real braking is still to come
        const int LearnLaps = 3, MaxRecent = 40;

        /// <summary>A lap: per piece the lowest speed, and the speed when the brake went down there (0 = it didn't).</summary>
        public sealed class LapProfile
        {
            public double Time;
            public float[] Min, Press;
        }

        /// <summary>What is kept per car and track.</summary>
        public sealed class Saved
        {
            public int Pieces;
            /// <summary>Per corner, by number: where it is slowest, and the fastest place before it.</summary>
            public int[] Low, Top;
            /// <summary>The corners come from three laps: they stay as they are.</summary>
            public bool Final;
            /// <summary>The fastest clean laps, until the corners are final.</summary>
            public List<LapProfile> Learn = new List<LapProfile>();
            public LapProfile Best;
        }

        string key;
        SessionInfo known;
        Saved data;
        CornerPass[] best = new CornerPass[0];   // per corner, from the best lap
        CornerPass[] bestBefore = new CornerPass[0];   // the same before the last time over the line
        int[] cornerAt;                          // per piece the corner it belongs to: from its top up to the next one's

        // the last time around: piece by piece, not cut at the line
        float[] min = new float[0], press = new float[0];
        int n;                 // pieces on this track, 0 = length unknown
        int piece = -1;        // where the car is, -1 = not being followed
        int run;               // pieces finished in one go up to here
        float prevSpeed, prevPct;
        double prevTime;
        bool braking;

        double lapStart = -1;
        float lineSpeed;
        bool dirty = true;
        int incidents = -1;

        int shownCorner = -1;  // the corner of the last result, while the car is still in it
        float shownMin;
        readonly List<CornerPass> recent = new List<CornerPass>();
        CornerSpeedInfo info = CornerSpeedInfo.Empty;
        bool changed;

        public override void Reset()
        {
            known = null;      // the next frame opens the car and track again; that is also when the corners may be corrected
            Lose();
            incidents = -1;
            recent.Clear();
            changed = true;
        }

        void Lose() { piece = -1; run = 0; braking = false; dirty = true; lapStart = -1; shownCorner = -1; }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            if (session != known) Open(session);
            if (n == 0) return;
            var car = s.Car;
            if (car == null || !s.IsOnTrack || s.IsReplayPlaying || s.OnPitRoad || s.LapDistPct < 0 || car.Surface == TrackSurface.NotInWorld)
            {
                Lose();
                return;
            }
            float speed = s.Speed;
            int at = Math.Min(n - 1, (int)(s.LapDistPct * n));
            if (s.Incidents != incidents) { if (incidents >= 0) dirty = true; incidents = s.Incidents; }
            if (car.Surface == TrackSurface.OffTrack || (s.SessionFlags & (SessionFlags.Caution | SessionFlags.CautionWaving)) != 0
                || s.SessionState != SessionState.Racing && s.SessionState != SessionState.Checkered) dirty = true;

            if (piece < 0) { Begin(at, speed); braking = car.Brake > BrakeOff; }
            else
            {
                int step = (at - piece + n) % n;
                if (step > n / 2)
                {
                    // backwards (a spin): wait until the car is past where it was; a reset elsewhere starts again
                    dirty = true;
                    if ((n - step) * PieceM > MaxStepM) { Lose(); Begin(at, speed); }
                }
                else if (step * PieceM > MaxStepM) { Lose(); Begin(at, speed); }
                else
                {
                    if (step == 0) min[piece] = Math.Min(min[piece], speed);
                    for (int i = 1; i <= step; i++)
                    {
                        Finish();
                        piece = (piece + 1) % n;
                        if (piece == 0) Line(s);
                        // a piece no frame fell in: the speed in between
                        min[piece] = prevSpeed + (speed - prevSpeed) * i / step;
                        press[piece] = 0;
                    }
                    if (!braking && car.Brake >= BrakeOn)
                    {
                        braking = true;
                        // the brake went down after the frame before; a flickering pedal gives more presses, the first counts
                        if (press[piece] == 0) press[piece] = Math.Max(prevSpeed, speed);
                    }
                    else if (car.Brake <= BrakeOff) braking = false;
                }
            }
            prevSpeed = speed; prevPct = s.LapDistPct; prevTime = s.SessionTime;
        }

        void Begin(int at, float speed) { piece = at; min[at] = speed; press[at] = 0; }

        /// <summary>The car leaves a piece: the corner it is in may be done.</summary>
        void Finish()
        {
            if (run < n) run++;
            if (cornerAt == null) return;
            int c = cornerAt[piece];
            if (c != shownCorner) shownCorner = -1;
            int since = Ahead(data.Top[c], piece);
            if (since < Ahead(data.Top[c], data.Low[c]) || since >= run) return;   // not there yet, or not driven from its start
            float low = Lowest(min, data.Top[c], since, out int place);
            bool last = cornerAt[(piece + 1) % n] != c;
            if (!last && min[piece] < low + Drop / 2) return;            // still slow: it may get lower
            if (shownCorner == c && low > shownMin - 0.05f) return;
            var pass = Measure(min, press, c, place, low, run);
            // a corner that goes on past the line belongs to the lap before: not to be compared with that lap itself
            var with = piece < data.Top[c] && data.Low[c] >= data.Top[c] ? bestBefore : best;
            if (c < with.Length) { pass.BestBrake = with[c].Brake; pass.BestMin = with[c].Min; }
            // a second, lower point in the same corner replaces the result
            if (shownCorner == c && recent.Count > 0) recent[0] = pass; else Add(pass);
            shownCorner = c; shownMin = low;
            changed = true;
        }

        void Add(CornerPass pass)
        {
            recent.Insert(0, pass);
            if (recent.Count > MaxRecent) recent.RemoveAt(recent.Count - 1);
        }

        int Ahead(int from, int to) { return (to - from + n) % n; }

        float Lowest(float[] v, int from, int count, out int place)
        {
            float low = float.MaxValue;
            place = from;
            for (int i = 0, p = from; i <= count; i++, p = p + 1 == n ? 0 : p + 1) if (v[p] < low) { low = v[p]; place = p; }
            return low;
        }

        /// <param name="driven">Pieces known in one go up to here; braking before that isn't known.</param>
        CornerPass Measure(float[] v, float[] pressed, int c, int place, float low, int driven)
        {
            int from = (data.Low[(c + data.Low.Length - 1) % data.Low.Length] + 1) % n;
            int count = Ahead(from, place);
            if (count >= driven) { from = (place - driven + 1 + n) % n; count = driven - 1; }
            float brake = 0;
            for (int i = 0, p = from; i <= count; i++, p = p + 1 == n ? 0 : p + 1)
            {
                if (brake > 0 && v[p] > brake + Faster) brake = 0;
                if (brake == 0) brake = pressed[p];
            }
            return new CornerPass { Number = c + 1, Min = low, Brake = brake > 0 ? brake : float.NaN };
        }

        /// <summary>The start line. The lap counts when every piece was driven in one go, without anything that makes it slower or shorter.</summary>
        void Line(TelemetryState s)
        {
            // when exactly, between the two frames
            double rest = 1 - prevPct, part = rest + s.LapDistPct > 0 ? rest / (rest + s.LapDistPct) : 0;
            double t = prevTime + (s.SessionTime - prevTime) * Math.Max(0, Math.Min(1, part));
            double time = t - lapStart;
            bestBefore = best;
            // a lap that started slower at the line than it ended (the one after an out lap) would show a corner there
            if (!dirty && lapStart >= 0 && run >= n && time > 10) Clean(time, Math.Abs(s.Speed - lineSpeed) < Drop);
            lapStart = t; lineSpeed = s.Speed;
            dirty = false;
        }

        void Clean(double time, bool teaches)
        {
            var lap = new LapProfile { Time = time, Min = Rounded(min), Press = Rounded(press) };
            bool save = false, learned = false;
            if (teaches && !data.Final && (data.Learn.Count < LearnLaps || data.Learn[data.Learn.Count - 1].Time > time))
            {
                data.Learn.Add(lap);
                data.Learn.Sort((a, b) => a.Time.CompareTo(b.Time));
                if (data.Learn.Count > LearnLaps) data.Learn.RemoveAt(LearnLaps);
                save = true;
            }
            if (teaches && (data.Low == null || data.Low.Length == 0)) { SetCorners(lap.Min); learned = true; }
            if (data.Best == null || time < data.Best.Time) { data.Best = lap; save = true; }
            if (learned || data.Best == lap) SetBest();
            if (learned)
            {
                // the lap that taught the corners is also the first one to show; it has nothing to compare with yet
                recent.Clear();
                for (int c = 0; c < data.Low.Length; c++) Add(MeasureLap(lap, c));
                // the last corner can go on past the line: it is in the list already
                if (data.Low.Length > 1 && cornerAt[0] == data.Low.Length - 1) { shownCorner = cornerAt[0]; shownMin = recent[0].Min; }
            }
            changed = true;
            if (save && Store != null) Store.Save(FileName, data);
        }

        static float[] Rounded(float[] v) { return Array.ConvertAll(v, x => (float)Math.Round(x, 2)); }

        CornerPass MeasureLap(LapProfile lap, int c)
        {
            int top = data.Top[c], next = data.Top[(c + 1) % data.Top.Length];
            int count = (next - top - 1 + 2 * n) % n;
            // over the line only the side of the corner itself: the other side is from the other end of this lap
            if (top + count >= n) { if (data.Low[c] >= top) count = n - 1 - top; else { count -= n - top; top = 0; } }
            float low = Lowest(lap.Min, top, count, out int place);
            return Measure(lap.Min, lap.Press, c, place, low, n);
        }

        void SetBest()
        {
            best = new CornerPass[data.Best != null && data.Low != null ? data.Low.Length : 0];
            for (int c = 0; c < best.Length; c++) best[c] = MeasureLap(data.Best, c);
        }

        void SetCorners(float[] v)
        {
            Find(v, out data.Low, out data.Top);
            MapCorners();
        }

        void MapCorners()
        {
            shownCorner = -1;
            cornerAt = null;
            if (data.Low == null || data.Low.Length == 0) return;
            cornerAt = new int[n];
            for (int c = 0; c < data.Low.Length; c++)
            {
                int next = data.Top[(c + 1) % data.Top.Length];
                int p = data.Top[c];
                do { cornerAt[p] = c; p = (p + 1) % n; } while (p != next);
            }
        }

        /// <summary>The low points of a lap with enough drop before and rise after, in the order of the lap.</summary>
        void Find(float[] v, out int[] low, out int[] top)
        {
            int start = 0;
            for (int i = 1; i < n; i++) if (v[i] > v[start]) start = i;
            var lows = new List<int>(); var tops = new List<int>();
            // from the fastest place all the way round, so no corner is cut at the line
            int hi = start, lo = start;
            bool down = false;
            for (int i = 1; i <= n; i++)
            {
                int p = (start + i) % n;
                if (!down)
                {
                    if (v[p] > v[hi]) hi = p;
                    else if (v[p] <= v[hi] - Drop) { down = true; lo = p; }
                }
                else if (v[p] < v[lo]) lo = p;
                else if (v[p] >= v[lo] + Drop) { lows.Add(lo); tops.Add(hi); down = false; hi = p; }
            }
            for (int i = 1; i < lows.Count; i++)
            {
                if (Ahead(lows[i - 1], lows[i]) * PieceM >= MergeM) continue;
                if (v[lows[i]] < v[lows[i - 1]]) lows[i - 1] = lows[i];
                lows.RemoveAt(i); tops.RemoveAt(i);
                i--;
            }
            var order = Enumerable.Range(0, lows.Count).OrderBy(i => lows[i]).ToArray();
            low = order.Select(i => lows[i]).ToArray();
            top = order.Select(i => tops[i]).ToArray();
        }

        string FileName { get { return "corners " + key; } }

        void Open(SessionInfo session)
        {
            bool restart = known == null;
            known = session;
            var p = session.Player;
            string now = (p != null ? p.CarPath : "") + "@" + session.TrackName;
            int pieces = p != null && session.TrackLengthKm > 0 ? Math.Max(20, (int)Math.Round(session.TrackLengthKm * 1000 / PieceM)) : 0;
            bool other = now != key || pieces != n;
            if (!other && !restart) return;   // only new results or drivers
            if (other)
            {
                key = now; n = pieces;
                min = new float[n]; press = new float[n];
                data = Store != null && n > 0 ? Store.Load<Saved>(FileName) : null;
                if (!Usable(data)) data = new Saved { Pieces = n };
                Lose();
                recent.Clear();
            }
            if (!data.Final && data.Learn.Count >= LearnLaps)
            {
                var a = data.Learn;
                var median = new float[n];
                for (int i = 0; i < n; i++)
                    median[i] = Math.Max(Math.Min(a[0].Min[i], a[1].Min[i]), Math.Min(Math.Max(a[0].Min[i], a[1].Min[i]), a[2].Min[i]));
                SetCorners(median);
                data.Final = data.Low.Length > 0;
                if (data.Final) data.Learn.Clear();
                if (Store != null) Store.Save(FileName, data);
            }
            else MapCorners();
            SetBest();
            bestBefore = best;
            changed = true;
        }

        /// <summary>A file from another version, or one somebody changed, must not stop the widget.</summary>
        bool Usable(Saved d)
        {
            Func<LapProfile, bool> whole = l => l != null && l.Min != null && l.Press != null && l.Min.Length == n && l.Press.Length == n;
            Func<int[], bool> places = a => a != null && a.All(i => i >= 0 && i < n) && a.Distinct().Count() == a.Length;
            return d != null && d.Pieces == n && d.Learn != null && d.Learn.All(whole) && (d.Best == null || whole(d.Best))
                && (d.Low == null && d.Top == null || places(d.Low) && places(d.Top) && d.Low.Length == d.Top.Length);
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            if (changed)
            {
                changed = false;
                info = new CornerSpeedInfo { Learned = data != null && data.Low != null, CornerCount = data != null && data.Low != null ? data.Low.Length : 0, Recent = recent.ToArray() };
            }
            snap.CornerSpeed = info;
        }

        /// <summary>The demo drives every lap the same: a little faster here and slower there gives differences to show.</summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            if (s.OnPitRoad || s.Car == null || s.LapDistPct < 0) return;
            double p = s.LapDistPct, wave = Math.Sin(2 * Math.PI * (4 * p + 0.37 * s.LapCompleted)) + 0.6 * Math.Sin(2 * Math.PI * (7 * p + 0.71 * s.LapCompleted));
            // nothing at the line, where the next lap has another wave
            float factor = (float)(1 + 0.015 * wave * Math.Min(1, 10 * Math.Min(p, 1 - p)));
            s.Car.Speed *= factor;
            s.Speed = s.Car.Speed;
        }
    }
}
