using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>One car on the track map.</summary>
    public sealed class MapCar
    {
        public int Id;
        public double Pct;
        public string Number;
        /// <summary>0 = the style's grey (one class: a colour would say nothing).</summary>
        public uint Color;
        /// <summary>Class, 1 = fastest: also in the shape, never by colour alone.</summary>
        public int Rank;
        public bool Me, Pits;
        /// <summary>May show its number; who comes first in the list gets the room.</summary>
        public bool Numbered;
        /// <summary>Lower goes first when numbers don't fit next to each other.</summary>
        public int Tier;
        public double Distance;
    }

    /// <summary>
    /// The track in a box of pixels: a map or a straight line, and where a place on the lap is in it. Worked out once per
    /// shape and size; only the cars move.
    /// </summary>
    sealed class Course
    {
        TrackShape shape;
        double turn;
        float left, top, width, height, size;

        double cos, sin, scale, midX, midY, centerX, centerY;
        /// <summary>+1 or -1: the side of the track that is inside, seen in the driving direction.</summary>
        int inside;

        /// <summary>The line to draw, as few points as look the same.</summary>
        public (float X, float Y)[] Path = new (float X, float Y)[0];
        public bool IsMap { get { return shape != null; } }

        /// <param name="shape">Null = a straight line.</param>
        /// <param name="turn">Degrees clockwise.</param>
        /// <returns>False when nothing changed.</returns>
        public bool Set(TrackShape shape, double turn, float left, float top, float width, float height, float size)
        {
            if (Path.Length > 0 && shape == this.shape && turn == this.turn && left == this.left && top == this.top && width == this.width && height == this.height && size == this.size) return false;
            this.shape = shape; this.turn = turn; this.left = left; this.top = top; this.width = width; this.height = height; this.size = size;
            centerX = left + width / 2; centerY = top + height / 2;
            if (shape == null) { Path = new[] { (left, (float)centerY), (left + width, (float)centerY) }; return true; }

            cos = Math.Cos(turn * Math.PI / 180); sin = Math.Sin(turn * Math.PI / 180);
            var b = Box(shape, cos, sin);
            scale = Math.Min(width / Math.Max(1, b.R - b.L), height / Math.Max(1, b.B - b.T));
            midX = (b.L + b.R) / 2; midY = (b.T + b.B) / 2;
            double area = 0;
            int n = shape.X.Length;
            var all = new (float X, float Y)[n];
            for (int i = 0; i < n; i++) { var p = Turned(shape.X[i], shape.Y[i]); all[i] = ((float)(centerX + (p.X - midX) * scale), (float)(centerY + (p.Y - midY) * scale)); }
            for (int i = 0; i < n; i++) { var p = all[i]; var q = all[(i + 1) % n]; area += (double)p.X * q.Y - (double)q.X * p.Y; }
            inside = area > 0 ? 1 : -1;
            Path = Simplify(all, 0.3f);
            return true;
        }

        /// <summary>To the screen: north up, then turned clockwise.</summary>
        (double X, double Y) Turned(double x, double y) { return (x * cos + y * sin, x * sin - y * cos); }

        static (double L, double T, double R, double B) Box(TrackShape s, double cos, double sin)
        {
            double l = double.MaxValue, t = double.MaxValue, r = double.MinValue, b = double.MinValue;
            for (int i = 0; i < s.X.Length; i++)
            {
                double x = s.X[i] * cos + s.Y[i] * sin, y = s.X[i] * sin - s.Y[i] * cos;
                l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
            }
            return (l, t, r, b);
        }

        /// <summary>The turn that makes the track biggest in a box of these proportions, as close to north up as possible.</summary>
        public static int BestTurn(TrackShape s, double width, double height)
        {
            int best = 0;
            double most = 0;
            for (int k = 0; k <= 18; k++)
                foreach (int a in new[] { k * 5, -k * 5 })
                {
                    var b = Box(s, Math.Cos(a * Math.PI / 180), Math.Sin(a * Math.PI / 180));
                    double scale = Math.Min(width / (b.R - b.L), height / (b.B - b.T));
                    if (scale > most * 1.01) { most = scale; best = a; }
                }
            return best;
        }

        public (double X, double Y) At(double pct)
        {
            pct -= Math.Floor(pct);
            if (shape == null) return (left + width * pct, centerY);
            var m = shape.At(pct);
            var p = Turned(m.X, m.Y);
            return (centerX + (p.X - midX) * scale, centerY + (p.Y - midY) * scale);
        }

        /// <summary>The driving direction (length 1).</summary>
        public (double X, double Y) Along(double pct)
        {
            if (shape == null) return (1, 0);
            // over a few points: the line of one lap has small kinks
            double d = 2.0 / shape.X.Length;
            var a = At(pct - d); var b = At(pct + d);
            double l = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            return l > 1e-6 ? ((b.X - a.X) / l, (b.Y - a.Y) / l) : (1, 0);
        }

        /// <summary>Next to the track, on the inside of the lap (a straight line: below it); a negative distance is the outside.</summary>
        public (double X, double Y) Beside(double pct, double distance)
        {
            var p = At(pct); var a = Along(pct);
            double side = shape == null ? distance : distance * inside;
            return (p.X - a.Y * side, p.Y + a.X * side);
        }

        /// <summary>Leaves out the points that are closer than <paramref name="off"/> to the line without them (Douglas-Peucker).</summary>
        static (float X, float Y)[] Simplify((float X, float Y)[] all, float off)
        {
            int n = all.Length;
            var keep = new bool[n + 1];
            keep[0] = keep[n / 2] = keep[n] = true;
            var todo = new Stack<(int A, int B)>();
            todo.Push((0, n / 2)); todo.Push((n / 2, n));
            while (todo.Count > 0)
            {
                var (a, b) = todo.Pop();
                var p = all[a]; var q = all[b % n];
                double dx = q.X - p.X, dy = q.Y - p.Y, l = Math.Sqrt(dx * dx + dy * dy), most = off;
                int at = -1;
                for (int i = a + 1; i < b; i++)
                {
                    double ex = all[i].X - p.X, ey = all[i].Y - p.Y;
                    double d = l < 1e-6 ? Math.Sqrt(ex * ex + ey * ey) : Math.Abs(ex * dy - ey * dx) / l;
                    if (d > most) { most = d; at = i; }
                }
                if (at < 0) continue;
                keep[at] = true;
                todo.Push((a, at)); todo.Push((at, b));
            }
            return Enumerable.Range(0, n).Where(i => keep[i]).Select(i => all[i]).ToArray();
        }
    }

    /// <summary>What the Track map keeps between two drawings.</summary>
    sealed class MapMemory
    {
        public readonly Course Course = new Course(), Reference = new Course();
        /// <summary>Which cars showed their number last time: they keep it a little longer, so it doesn't flicker.</summary>
        public readonly HashSet<int> Shown = new HashSet<int>();
        public TrackShape TurnShape;
        public int BestTurn;
    }

    /// <summary>
    /// The track with every car on it. Numbers never overlap: where cars are too close together the one that matters most
    /// keeps its number and the others become a dot. That choice is made at the smallest size the block can have, so a
    /// bigger widget shows the same.
    /// </summary>
    sealed class TrackMapBlock : Block
    {
        const float MapWidth = 18, MapHeight = 13, LineWidth = 26, LineHeight = 3.6f;
        const float SideRoom = 1.7f, TopRoom = 1.25f;       // around the track, for the cars on its edge
        const float TrackSize = 0.42f, CarHeight = 1.2f, MyHeight = 1.6f, DotSize = 0.62f, PitSize = 0.52f, PitDistance = 1.1f;
        const float NumberPad = 0.5f;
        /// <summary>The number of a car; just above the smallest label at the smallest text, so it grows evenly.</summary>
        const float NumberSize = 0.82f;
        /// <summary>Text size at which is decided who shows a number.</summary>
        const float ReferenceSize = 40;

        readonly MapMemory memory;
        readonly TrackShape shape;
        readonly bool map, bestFit;
        readonly int turn;
        readonly string hint;
        readonly double[] sectors;
        readonly List<MapCar> cars;

        /// <param name="map">Room for a map (without a shape: a straight line in it, with the hint below).</param>
        /// <param name="turn">Degrees clockwise, on top of north up or the best fit.</param>
        public TrackMapBlock(MapMemory memory, bool map, TrackShape shape, bool bestFit, int turn, string hint, double[] sectors, List<MapCar> cars)
        {
            this.memory = memory; this.map = map; this.shape = map ? shape : null; this.bestFit = bestFit; this.turn = turn;
            this.hint = hint; this.sectors = sectors; this.cars = cars;
        }

        // the hint always counts: the widget doesn't change size when the map is there
        public override float NeedWidth(Metrics m) { return Math.Max(m.Of(map ? MapWidth : LineWidth), map ? m.Width(hint, NumberSize, false) + 2 * m.Pad : 0); }
        public override float NeedHeight(Metrics m) { return m.Of(map ? MapHeight : LineHeight); }

        int Turn()
        {
            if (!bestFit || shape == null) return turn;
            if (memory.TurnShape != shape) { memory.TurnShape = shape; memory.BestTurn = Course.BestTurn(shape, MapWidth - 2 * SideRoom, MapHeight - 2 * TopRoom); }
            return memory.BestTurn + turn;
        }

        void Set(Course c, Metrics m, float x, float y, float w, float h)
        {
            float side = m.Of(SideRoom), top = m.Of(TopRoom);
            c.Set(shape, Turn(), x + side, y + top, w - 2 * side, h - 2 * top, m.T);
        }

        static float Height(Metrics m, MapCar c) { return m.Of(c.Me ? MyHeight : CarHeight); }
        static float Ratio(Metrics m, MapCar c) { return c.Me ? m.S.KeySize : NumberSize; }
        static float Width(Metrics m, MapCar c)
        {
            float h = Height(m, c);
            return c.Numbered ? Math.Max(h, (float)Math.Ceiling(m.Width(c.Number, Ratio(m, c))) + m.Of(NumberPad)) : h;
        }

        /// <summary>The box of a car's marker, inside the block, on whole pixels: a car that moves less than a pixel is the same picture.</summary>
        static (float X, float Y, float W, float H) Marker(Course c, Metrics m, MapCar car, float w, float h, float x, float y, float bw, float bh)
        {
            var p = car.Pits ? c.Beside(car.Pct, m.Of(PitDistance)) : c.At(car.Pct);
            return (Math.Max(x + 1, Math.Min(x + bw - w - 1, Metrics.Round(p.X - w / 2))), Math.Max(y + 1, Math.Min(y + bh - h - 1, Metrics.Round(p.Y - h / 2))), w, h);
        }

        /// <summary>Who shows a number: from important to unimportant, as long as it doesn't touch one that is there already.</summary>
        List<MapCar> Numbers(StyleTokens s)
        {
            var m = new Metrics(s, ReferenceSize, 1);
            float w = NeedWidth(m), h = NeedHeight(m);
            Set(memory.Reference, m, 0, 0, w, h);
            var order = cars.Where(c => c.Numbered && (c.Me || !c.Pits)).ToList();
            order.Sort((a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier)
                : memory.Shown.Contains(a.Id) != memory.Shown.Contains(b.Id) ? (memory.Shown.Contains(a.Id) ? -1 : 1)
                : a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Id.CompareTo(b.Id));
            var res = new List<MapCar>();
            var boxes = new List<(float X, float Y, float W, float H)>();
            foreach (var c in order)
            {
                // a number that is there may come closer than one that wants to appear
                float gap = m.Of(memory.Shown.Contains(c.Id) ? 0.12f : 0.4f);
                var b = Marker(memory.Reference, m, c, Width(m, c), Height(m, c), 0, 0, w, h);
                bool free = true;
                foreach (var o in boxes) if (b.X < o.X + o.W + gap && o.X < b.X + b.W + gap && b.Y < o.Y + o.H + gap && o.Y < b.Y + b.H + gap) { free = false; break; }
                if (!free) continue;
                boxes.Add(b);
                res.Add(c);
            }
            memory.Shown.Clear();
            foreach (var c in res) memory.Shown.Add(c.Id);
            return res;
        }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            var s = p.S;
            var course = memory.Course;
            Set(course, m, x, y, w, h);

            uint track = Argb.Mix(s.Quiet, s.Bg, 0.45);
            p.List.Polyline(course.Path, track, Math.Max(3, m.Of(TrackSize)), course.IsMap);
            foreach (double start in sectors) if (start > 0.001 && start < 0.999) Across(p, course, start, 0.55f, 0.14f, s.Label);
            Across(p, course, 0, 0.85f, 0.26f, s.Value);
            if (course.IsMap) Arrow(p, course, x, y, w, h);
            else Across(p, course, 0.9999999, 0.85f, 0.26f, s.Value);   // a straight line ends where it starts
            if (map && shape == null) p.Text(x + m.Pad, y + Metrics.Round(h / 2) + m.Of(2), w - 2 * m.Pad, m.Of(1.6f), hint, s.Label, Align.Center, NumberSize, false);

            var numbers = Numbers(s);
            // the quiet ones first, your own car on top of everything
            foreach (var c in cars) if (c.Pits && !c.Me) Dot(p, Marker(course, m, c, m.Of(PitSize), m.Of(PitSize), x, y, w, h), c, true);
            foreach (var c in cars) if (!c.Pits && !c.Me && !numbers.Contains(c)) Dot(p, Marker(course, m, c, m.Of(DotSize), m.Of(DotSize), x, y, w, h), c, false);
            for (int i = numbers.Count - 1; i >= 0; i--) if (!numbers[i].Me) Plate(p, course, numbers[i], x, y, w, h);
            foreach (var c in cars) if (c.Me) Plate(p, course, c, x, y, w, h);
        }

        /// <summary>A line across the track (a sector, the start).</summary>
        static void Across(Pen p, Course c, double pct, float reach, float thickness, uint color)
        {
            var a = c.Beside(pct, p.M.T * reach); var b = c.Beside(pct, -p.M.T * reach);
            p.List.Polyline(new[] { Half(a), Half(b) }, color, Math.Max(2, p.M.Of(thickness)));
        }

        static (float X, float Y) Half((double X, double Y) p) { return ((float)Math.Round(p.X * 2) / 2, (float)Math.Round(p.Y * 2) / 2); }

        /// <summary>Which way the lap goes: an arrow head outside the track, just after the start.</summary>
        static void Arrow(Pen p, Course c, float x, float y, float w, float h)
        {
            float t = p.M.T, size = 0.3f * t, line = Math.Max(2, p.M.Of(0.16f)), room = size + line;
            var start = c.At(0); var a = c.Along(0); var beside = c.Beside(0, -0.85f * t);
            double cx = beside.X + a.X * 1.3 * t, cy = beside.Y + a.Y * 1.3 * t;
            cx = Math.Max(x + room, Math.Min(x + w - room, cx)); cy = Math.Max(y + room, Math.Min(y + h - room, cy));
            p.List.Polyline(new[]
            {
                Half((cx - (a.X + a.Y) * size, cy - (a.Y - a.X) * size)), Half((cx, cy)), Half((cx - (a.X - a.Y) * size, cy - (a.Y + a.X) * size)),
            }, p.S.Label, line);
        }

        static uint Color(Pen p, MapCar c) { return c.Color != 0 ? c.Color : p.S.Label; }

        // filled shapes for the third and fourth class (24x24 box)
        const string Diamond = Icons.FillPrefix + "M12,0 L24,12 L12,24 L0,12 Z";

        /// <summary>A car without a number. The shape says the class: round, square, diamond, triangle. In the pits: an open ring next to the track.</summary>
        static void Dot(Pen p, (float X, float Y, float W, float H) b, MapCar c, bool open)
        {
            if (open)
            {
                float line = Math.Max(1, Metrics.Round(1.5f * p.M.Px));
                p.Rect(b.X, b.Y, b.W, b.H, p.S.Quiet, b.H / 2);
                p.Rect(b.X + line, b.Y + line, b.W - 2 * line, b.H - 2 * line, Argb.FromRgb(p.S.Bg), b.H / 2 - line);
                return;
            }
            uint color = Color(p, c), edge = Argb.FromRgb(p.S.Bg);
            if (c.Rank <= 2)
            {
                float r = c.Rank == 2 ? 0 : b.H / 2;
                p.Rect(b.X - 1, b.Y - 1, b.W + 2, b.H + 2, edge, r > 0 ? r + 1 : 0);
                p.Rect(b.X, b.Y, b.W, b.H, color, r);
            }
            else p.List.Icon(b.X - 1, b.Y - 1, b.W + 2, c.Rank == 3 ? Diamond : Icons.Up, color);
        }

        /// <summary>
        /// A car with its number. The shape says the class: round ends, square, square with a bar below, with a bar above and
        /// below. Your own car is bigger and white with a ring.
        /// </summary>
        static void Plate(Pen p, Course course, MapCar c, float x, float y, float w, float h)
        {
            var m = p.M;
            var s = p.S;
            var b = Marker(course, m, c, Width(m, c), Height(m, c), x, y, w, h);
            uint edge = Argb.FromRgb(s.Bg), color = Color(p, c);
            float r = c.Rank <= 1 ? b.H / 2 : s.BlockRadius * m.Px, line = Math.Max(1, Metrics.Round(1.5f * m.Px));
            void Ring(uint outer, uint inner)
            {
                p.Rect(b.X, b.Y, b.W, b.H, outer, r);
                p.Rect(b.X + line, b.Y + line, b.W - 2 * line, b.H - 2 * line, inner, Math.Max(0, r - line));
            }
            p.Rect(b.X - 1, b.Y - 1, b.W + 2, b.H + 2, edge, r + 1);
            uint ink;
            if (c.Me)
            {
                Ring(s.MeValue, edge);
                float i = 2 * line;
                p.Rect(b.X + i, b.Y + i, b.W - 2 * i, b.H - 2 * i, s.MeValue, Math.Max(0, r - i));
                ink = s.OnBlock;
            }
            else if (s.PositionBlock) { p.Rect(b.X, b.Y, b.W, b.H, color, r); ink = Argb.ContrastText(color); }
            else { Ring(color, edge); ink = s.Value; }
            // the third and fourth class: bars inside the plate
            if (!c.Me && c.Rank >= 3)
            {
                float bw = b.W - 2 * m.Of(0.35f), bx = b.X + m.Of(0.35f), bh = Math.Max(1, line), off = s.PositionBlock ? 1 : line + 1;
                p.Rect(bx, b.Y + b.H - off - bh, bw, bh, ink);
                if (c.Rank >= 4) p.Rect(bx, b.Y + off, bw, bh, ink);
            }
            if (c.Numbered) p.Text(b.X, b.Y, b.W, b.H, c.Number, ink, Align.Center, Ratio(m, c), !s.KeyOnly || c.Me);
        }
    }
}
