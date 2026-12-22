using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The colour roles of the pedals. Next to the colour: every bar has its name, in the trace the brake is thicker than
    /// the throttle, and ABS makes the brake line thicker again and turns the name of the bar into "ABS".
    /// </summary>
    static class InputInk
    {
        public static uint Throttle(StyleTokens s) { return s.Good; }
        public static uint Brake(StyleTokens s) { return s.Bad; }
        public static uint Abs(StyleTokens s) { return s.Warn; }
        public static uint Clutch(StyleTokens s) { return s.LapBehind; }
        public static uint Steering(StyleTokens s) { return s.Label; }
    }

    /// <summary>What the Inputs widget keeps between two drawings, so drawing a trace doesn't allocate.</summary>
    sealed class TraceBuffer
    {
        public InputSample[] Samples = new InputSample[0];
        public int Count;
        public (float X, float Y)[] Points = new (float X, float Y)[256];
    }

    /// <summary>
    /// The pedals (and steering) over the last seconds, now at the right. Every pixel column is a fixed stretch of time, so
    /// the picture moves in whole pixels and keeps its shape while it scrolls; a line that stays level is the same picture
    /// every time and costs no redraw.
    /// </summary>
    sealed class TraceBlock : Block
    {
        /// <summary>The steering angle at the top and bottom edge (180 degrees).</summary>
        const float SteeringRange = (float)Math.PI;
        /// <summary>A longer hole between two frames is a hole in the line.</summary>
        const double Hole = 0.5;
        /// <summary>ABS goes on and off many times a second: shorter pauses are one moment.</summary>
        const double AbsPause = 0.12;

        enum Line { Throttle, Brake, Clutch, Steering }

        readonly TraceBuffer data;
        readonly double seconds;
        readonly float width;
        readonly bool clutch, steering;

        /// <param name="width">Smallest width as a ratio of the text size.</param>
        public TraceBlock(TraceBuffer data, double seconds, float width, bool clutch, bool steering)
        {
            this.data = data; this.seconds = seconds; this.width = width; this.clutch = clutch; this.steering = steering;
        }

        public override float NeedWidth(Metrics m) { return m.Of(width) + 2 * m.Pad; }
        public override float NeedHeight(Metrics m) { return m.Of(4.2f); }

        // the plot, in whole pixels
        int left, wide, top, high;

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            int thin = Math.Max(1, m.Of(0.1f)), brake = thin + 1, abs = 2 * brake;
            int edge = Math.Max(m.Of(0.45f), abs / 2 + 1);
            left = (int)x + m.Pad; wide = (int)w - 2 * m.Pad; top = (int)y + edge; high = (int)h - 2 * edge;
            if (wide < 2 || high < 2) return;

            p.Rect(left, top, wide, 1, p.S.Soft);
            p.Rect(left, top + high / 2, wide, 1, p.S.Soft);
            p.Rect(left, top + high - 1, wide, 1, p.S.Line);
            if (steering) Draw(p, Line.Steering, InputInk.Steering(p.S), thin);
            if (clutch) Draw(p, Line.Clutch, InputInk.Clutch(p.S), thin);
            Draw(p, Line.Throttle, InputInk.Throttle(p.S), thin);
            Draw(p, Line.Brake, InputInk.Brake(p.S), brake);
            DrawAbs(p, InputInk.Abs(p.S), abs);
        }

        static float Value(in InputSample s, Line line)
        {
            float v = line == Line.Throttle ? s.Throttle : line == Line.Brake ? s.Brake : line == Line.Clutch ? s.Clutch : 0.5f + s.Steering / SteeringRange / 2;
            return Math.Max(0, Math.Min(1, v));
        }

        /// <summary>Height of a value: half pixels, but level lines at 0 and 100 % are sharp.</summary>
        float Y(float v, int thickness) { return top + (float)Math.Round((1 - v) * (high - 1) * 2) / 2 + 0.5f * (thickness % 2); }

        long Column(double time) { return (long)Math.Floor(time * wide / seconds); }

        /// <summary>
        /// The samples from <paramref name="i"/> on that fall in one pixel column: the value to draw is the last, or the peak
        /// between the frame before them and the last when there is one (a short stab at a pedal never disappears).
        /// </summary>
        float Take(ref int i, Line line, out bool abs)
        {
            long col = Column(data.Samples[i].Time);
            float first = Value(data.Samples[Math.Max(0, i - 1)], line), last = first, min = first, max = first;
            abs = false;
            for (; i < data.Count && Column(data.Samples[i].Time) == col; i++)
            {
                last = Value(data.Samples[i], line);
                min = Math.Min(min, last); max = Math.Max(max, last);
                abs |= data.Samples[i].Abs;
            }
            float up = max - Math.Max(first, last), down = Math.Min(first, last) - min;
            return up > 0.01f && up >= down ? max : down > 0.01f ? min : last;
        }

        int points;

        /// <summary>Adds a point; one in the middle of a level piece replaces the one before it.</summary>
        void Point(float x, float y)
        {
            var pts = data.Points;
            if (points > 1 && pts[points - 1].Y == y && pts[points - 2].Y == y) { pts[points - 1].X = x; return; }
            if (points == pts.Length) { Array.Resize(ref data.Points, points * 2); pts = data.Points; }
            pts[points++] = (x, y);
        }

        void Flush(Pen p, uint color, int thickness)
        {
            // one frame is a dot
            if (points == 1) { float x = data.Points[0].X; Point(x > left ? x - 1 : x + 1, data.Points[0].Y); }
            p.List.Polyline(data.Points.AsSpan(0, points), color, thickness);
            points = 0;
        }

        void Draw(Pen p, Line line, uint color, int thickness)
        {
            if (data.Count == 0) return;
            long start = Column(data.Samples[data.Count - 1].Time) - wide;   // the column on the left edge
            double before = double.NegativeInfinity;
            (long Col, float Y) outside = (long.MinValue, 0);
            points = 0;
            for (int i = 0; i < data.Count; )
            {
                double time = data.Samples[i].Time;
                if (time - before > Hole) { if (points > 0) Flush(p, color, thickness); outside.Col = long.MinValue; }
                long col = Column(time) - start;
                bool abs;
                float y = Y(Take(ref i, line, out abs), thickness);
                before = data.Samples[i - 1].Time;
                if (col < 0) { outside = (col, y); continue; }
                // the line comes in from outside: where it crosses the edge
                if (points == 0 && col > 0 && outside.Col != long.MinValue)
                    Point(left, (float)Math.Round((outside.Y + (y - outside.Y) * -outside.Col / (col - outside.Col)) * 2) / 2);
                Point(left + col, y);
            }
            if (points > 0) Flush(p, color, thickness);
        }

        /// <summary>The parts of the brake line where ABS worked, over it.</summary>
        void DrawAbs(Pen p, uint color, int thickness)
        {
            if (data.Count == 0) return;
            long start = Column(data.Samples[data.Count - 1].Time) - wide;
            double on = double.NegativeInfinity;
            points = 0;
            for (int i = 0; i < data.Count; )
            {
                double time = data.Samples[i].Time;
                long col = Column(time) - start;
                bool abs;
                // on the brake line, which can be half a pixel off for this thickness
                float y = Y(Take(ref i, Line.Brake, out abs), thickness / 2);
                if (abs) on = data.Samples[i - 1].Time;
                if (col < 0) continue;
                if (abs || time - on < AbsPause) Point(left + col, y);
                else if (points > 0) Flush(p, color, thickness);
            }
            if (points > 0) Flush(p, color, thickness);
        }
    }

    /// <summary>One pedal: how far it is pressed, its bar and its name.</summary>
    sealed class PedalCell
    {
        public string Name;
        public uint Color;
        /// <summary>0..1; negative = no data.</summary>
        public float Part;
    }

    /// <summary>Upright bars next to each other, each with its percentage above and its name below.</summary>
    sealed class PedalBlock : Block
    {
        readonly IReadOnlyList<PedalCell> cells;
        public PedalBlock(IReadOnlyList<PedalCell> cells) { this.cells = cells; }

        const float Number = 0.9f;
        static float Need(Metrics m)
        {
            // the same for every pedal and every state: "ABS" takes the place of "Brk"
            float name = Math.Max(m.Width("Thr", m.S.LabelSize, false), Math.Max(m.Width("Brk", m.S.LabelSize, false), Math.Max(m.Width("Clu", m.S.LabelSize, false), m.Width("ABS", m.S.LabelSize))));
            return (float)Math.Ceiling(Math.Max(m.Width("100", Number), name) + m.Gap);
        }

        public override float NeedWidth(Metrics m) { return Need(m) * cells.Count + m.Gap; }
        public override float NeedHeight(Metrics m) { return m.Of(5.6f); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float gap = m.Gap, room = w - gap, edge = m.Of(0.35f), number = m.Of(1.2f), name = m.Of(1.1f);
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                float x0 = x + Metrics.Round(gap / 2 + room * i / cells.Count), x1 = x + Metrics.Round(gap / 2 + room * (i + 1) / cells.Count), cw = x1 - x0;
                bool abs = c.Name == "ABS", data = c.Part >= 0;
                p.Text(x0, y + edge, cw, number, data ? Metrics.Round(c.Part * 100).ToString() : "-", data ? p.S.Value : p.S.Quiet, Align.Center, Number);
                p.Text(x0, y + h - edge - name, cw, name, c.Name, abs ? c.Color : p.S.Label, Align.Center, p.S.LabelSize, abs);
                float by = y + edge + number + m.Of(0.1f), bh = y + h - edge - name - m.Of(0.1f) - by;
                float bw = Math.Max(4, Metrics.Round(Math.Min(m.Of(1.3f), cw * 0.6f))), bx = x0 + Metrics.Round((cw - bw) / 2), done = data ? Metrics.Round(bh * c.Part) : 0;
                p.Rect(bx, by, bw, bh, p.S.Soft);
                p.Rect(bx, by + bh - done, bw, done, c.Color);
                if (done > 0) p.Rect(bx, by + bh - done, bw, Math.Min(done, 2), p.S.Value);
            }
        }
    }

    /// <summary>Blocks next to each other with thin lines between them; a trace takes all extra width, without one it is shared.</summary>
    sealed class RowOfBlocks : Block
    {
        readonly IReadOnlyList<Block> blocks;
        /// <summary>A thin line above it (it stands below another row).</summary>
        public bool LineAbove;
        public RowOfBlocks(IReadOnlyList<Block> blocks) { this.blocks = blocks; }

        public override float NeedWidth(Metrics m) { return blocks.Sum(b => (float)Math.Ceiling(b.NeedWidth(m))); }
        public override float NeedHeight(Metrics m) { return blocks.Max(b => b.NeedHeight(m)); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            float need = NeedWidth(p.M), extra = Math.Max(0, w - need);
            int traces = blocks.Count(b => b is TraceBlock);
            double at = 0;
            for (int i = 0; i < blocks.Count; i++)
            {
                float own = (float)Math.Ceiling(blocks[i].NeedWidth(p.M));
                int from = Metrics.Round(at);
                at += own + (traces > 0 ? blocks[i] is TraceBlock ? extra / traces : 0 : extra * own / need);
                blocks[i].Draw(p, x + from, y, Metrics.Round(at) - from, h);
                if (i > 0) p.Rect(x + from, y, 1, h, p.S.Line);
            }
            if (LineAbove) p.Rect(x, y, w, 1, p.S.Line);
        }
    }
}
