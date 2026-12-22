using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>One value of the Weather widget, for every arrangement of it.</summary>
    public sealed class WeatherItem
    {
        public string Label, Value, Icon;
        /// <summary>The widest texts it can have, separated by "|".</summary>
        public string LabelSample, Sample;
        /// <summary>The icon is the value itself (the wind arrow), not a picture of what the value is.</summary>
        public bool IsArrow;
        public bool IsKey;
        /// <summary>Colour of the value; 0 = the style's. With State also a block in Klasse.</summary>
        public uint Color;
        public Attention State;

        /// <summary>Has a trend at all: keeps the room for it, also while there is nothing to say.</summary>
        public bool HasTrend;
        /// <summary>-1 = down, 0 = about the same, 1 = up; null = not known yet.</summary>
        public int? Trend;
        /// <summary>The size of the change next to the triangle; empty for wetness.</summary>
        public string Change = "", ChangeSample = "";
    }

    /// <summary>Shapes and small parts the arrangements share.</summary>
    static class WeatherArt
    {
        /// <summary>Water on the track, and a cloud with rain (24x24 strokes, see <see cref="Icons"/>).</summary>
        public const string Water = "M2.5,9 C5.5,5 8.5,5 12,9 C15.5,13 18.5,13 21.5,9 M2.5,17 C5.5,13 8.5,13 12,17 C15.5,21 18.5,21 21.5,17";
        public const string Rain = "M7,13.5 A4,4 0 0 1 7.2,5.6 A5.2,5.2 0 0 1 16.8,6 A3.8,3.8 0 0 1 17.5,13.5 Z M7.5,18.5 L6.5,21.5 M12.5,18.5 L11.5,21.5 M17.5,18.5 L16.5,21.5";

        /// <summary>Arrows in steps of 45 degrees clockwise; 0 points up.</summary>
        public static readonly string[] Arrows = Enumerable.Range(0, 8).Select(Arrow).ToArray();

        static string Arrow(int step)
        {
            double a = step * Math.PI / 4, sin = Math.Sin(a), cos = Math.Cos(a);
            string P(double x, double y) { return FormattableString.Invariant($"{12 + x * cos - y * sin:0.##},{12 + x * sin + y * cos:0.##}"); }
            return "M" + P(0, 9.5) + " L" + P(0, -9) + " M" + P(-6.5, -2.5) + " L" + P(0, -9.5) + " L" + P(6.5, -2.5);
        }

        const float Triangle = 0.72f, Space = 0.28f;

        /// <summary>Width of a trend at a text size.</summary>
        public static float TrendWidth(WeatherItem i, float size) { return size * (Triangle + (i.ChangeSample.Length > 0 ? Space + Metrics.EmOf(i.ChangeSample) : 0)) + 2; }

        /// <summary>Triangle and size of the change; up is amber (usually slower), down green. "=" when it stays about the same.</summary>
        public static void Trend(Pen p, WeatherItem i, float x, float y, float w, float h, float size)
        {
            if (i.Trend == null) return;
            if (i.Trend == 0) { p.List.Text(x, y, w, h, "=", size, p.S.Quiet, Align.Left, true, TextFit.Shrink); return; }
            uint color = i.Trend > 0 ? p.S.Warn : p.S.Good;
            float t = Math.Max(5, Metrics.Round(size * Triangle)), at = Metrics.Round(size * (Triangle + Space));
            p.List.Icon(x, y + Metrics.Round((h - t) / 2), t, i.Trend > 0 ? Icons.Up : Icons.Down, color);
            p.List.Text(x + at, y, w - at, h, i.Change, size, color, Align.Left, true, TextFit.Shrink);
        }
    }

    /// <summary>The column: a row per value with its name, the value and the trend below each other.</summary>
    static class WeatherList
    {
        const float IconSize = 1.15f, IconGap = 0.4f, StateEdge = 0.3f;

        public static Stack Make(IReadOnlyList<WeatherItem> items)
        {
            var table = new Table { Cell = Draw };
            float name = items.Max(i => Metrics.EmOf(i.LabelSample, false)), value = items.Max(i => Metrics.EmOf(i.Sample));
            table.Columns.Add(new Column { Key = "name", Align = Align.Left, IsName = true, Width = m => m.Of(IconSize) + m.Of(IconGap) + name * m.T + 1 });
            table.Columns.Add(new Column { Key = "value", IsKey = true, Width = m => value * m.Size(m.S.KeySize) + 1 });
            if (items.Any(i => i.HasTrend)) table.Columns.Add(new Column { Key = "trend", Align = Align.Left, Width = m => items.Max(i => i.HasTrend ? WeatherArt.TrendWidth(i, m.Size(m.S.SmallSize)) : 0) });
            var stack = new Stack();
            for (int i = 0; i < items.Count; i++) stack.Add(new RowBlock(table, items[i], i, i == items.Count - 1));
            return stack;
        }

        static void Draw(Pen p, Column col, object item, float x, float y, float w, float h, bool me)
        {
            var i = (WeatherItem)item;
            var m = p.M;
            switch (col.Key)
            {
                case "name":
                    float s = m.Of(IconSize), at = s + m.Of(IconGap);
                    p.List.Icon(x, y + Metrics.Round((h - s) / 2), s, i.Icon, i.IsArrow ? p.S.Value : p.S.Label);
                    p.Text(x + at, y, w - at, h, i.Label, p.S.Label, Align.Left, 1, false);
                    break;
                case "value":
                    if (i.State != Attention.None && p.S.StateBlock)
                    {
                        float e = m.Of(StateEdge), v = m.Width(i.Value, p.S.KeySize);
                        p.Block(x + w - v - e, y, v + 2 * e, h, Argb.WithAlpha(i.Color, 0.2));
                    }
                    p.Text(x, y, w, h, i.Value, i.Color != 0 ? i.Color : p.S.Value, Align.Right, p.S.KeySize);
                    break;
                case "trend":
                    if (i.HasTrend) WeatherArt.Trend(p, i, x, y, w, h, m.Size(p.S.SmallSize));
                    break;
            }
        }
    }

    /// <summary>The row and the grid: big values with their name above and the trend behind them.</summary>
    public sealed class WeatherGrid : Block
    {
        const float Digits = 1.5f, LabelRatio = 0.8f, Height = 3.1f;
        const float TrendRatio = LabelRatio / Digits, TrendGap = 0.3f, ArrowSize = 0.9f, ArrowGap = 0.25f, IconSize = 1.2f, IconGap = 0.35f;
        readonly IReadOnlyList<WeatherItem> items;
        readonly int columns;

        public WeatherGrid(IReadOnlyList<WeatherItem> items, int columns) { this.items = items; this.columns = Math.Max(1, columns); Grow = 2.2f; }

        int Rows { get { return (items.Count + columns - 1) / columns; } }
        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }

        static float Trend(Metrics m, float size) { return Math.Max(m.Size(LabelRatio), size * TrendRatio); }
        static float LabelWidth(WeatherItem i, float size) { return (i.IsArrow ? 0 : size * (IconSize + IconGap)) + Metrics.EmOf(i.LabelSample, false) * size + 2; }
        static float ValueWidth(Metrics m, WeatherItem i, float size)
        {
            return (i.IsArrow ? size * (ArrowSize + ArrowGap) : 0) + Metrics.EmOf(i.Sample) * size + 2 + (i.HasTrend ? size * TrendGap + WeatherArt.TrendWidth(i, Trend(m, size)) : 0);
        }
        static float Min(Metrics m, WeatherItem i) { return (float)Math.Ceiling(Math.Max(LabelWidth(i, m.Size(LabelRatio)), ValueWidth(m, i, m.Size(Digits))) + 2 * Pad(m)) + 1; }

        public override float NeedWidth(Metrics m) { return Rows == 1 ? items.Sum(i => Min(m, i)) : columns * items.Max(i => Min(m, i)); }
        public override float NeedHeight(Metrics m) { return Metrics.Round(Height * m.Row / m.S.RowHeight) * Rows; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float pad = Pad(m), free = Rows == 1 ? Math.Max(0, w - NeedWidth(m)) / items.Count : 0, at = 0;
            // one row: wide values get a wider box; a grid: equal boxes, and what is left of the last row goes to its last one
            var box = new (float X, float Y, float W, float H)[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                int col = i % columns, row = i / columns;
                bool last = i == items.Count - 1;
                float y0 = Metrics.Round(h * row / Rows), y1 = Metrics.Round(h * (row + 1) / Rows), x0, x1;
                if (Rows == 1) { x0 = Metrics.Round(at); at += Min(m, items[i]) + free; x1 = last ? w : Metrics.Round(at); }
                else { x0 = Metrics.Round(w * col / columns); x1 = last ? w : Metrics.Round(w * (col + 1) / columns); }
                box[i] = (x0, y0, x1 - x0, y1 - y0);
            }

            // one size for all values and one for all names: the biggest that fits every box
            float size = Biggest(m.Size(Digits), box.Min(b => b.H - 6) * 0.6f, (i, s) => ValueWidth(m, items[i], s) <= box[i].W - 2 * pad);
            float label = Biggest(m.Size(LabelRatio), Math.Min(size * 0.56f, 26 * m.Px), (i, s) => LabelWidth(items[i], s) <= box[i].W - 2 * pad);

            for (int i = 0; i < items.Count; i++)
            {
                var c = items[i];
                var b = box[i];
                float bx = x + b.X, by = y + b.Y, left = bx + pad, room = b.W - 2 * pad;
                if (c.State != Attention.None && p.S.StateBlock)
                {
                    float e = b.H < 36 * m.Px ? 1 : Math.Max(2, Metrics.Round(3 * m.Px));   // at the smallest size the name needs the room
                    p.Rect(bx + e, by + e, b.W - 2 * e, b.H - 2 * e, Argb.WithAlpha(c.Color, 0.2), p.S.BlockRadius * m.Px);
                }
                else if (c.IsKey && p.S.KeyBg != 0) p.Rect(bx, by, b.W, b.H, p.S.KeyBg);

                float lh = Metrics.Round(label * 1.35f), vh = Metrics.Round(Math.Min(size * 1.1f, b.H - lh)), top = by + Metrics.Round(Math.Max(0, (b.H - lh - vh) / 2)), ly = left, vx = left;
                if (!c.IsArrow)
                {
                    float s = Metrics.Round(label * IconSize);
                    p.List.Icon(left, top + Metrics.Round((lh - s) / 2), s, c.Icon, p.S.Label);
                    ly += Metrics.Round(label * (IconSize + IconGap));
                }
                p.List.Text(ly, top, left + room - ly, lh, c.Label, label, p.S.Label, Align.Left, false, TextFit.Shrink);
                if (c.IsArrow)
                {
                    float s = Metrics.Round(size * ArrowSize);
                    p.List.Icon(left, top + lh + Metrics.Round((vh - s) / 2), s, c.Icon, p.S.Value);
                    vx += Metrics.Round(size * (ArrowSize + ArrowGap));
                }
                float vw = Metrics.EmOf(c.Sample) * size + 1;
                p.List.Text(vx, top + lh, vw, vh, c.Value, size, c.Color != 0 ? c.Color : p.S.Value, Align.Left, true, TextFit.Shrink);
                if (c.HasTrend)
                {
                    // behind the widest number, so it doesn't move with the digits; a word (wetness) hardly ever changes and can be much shorter
                    float used = c.Sample.Contains('|') ? Metrics.Em(c.Value) * size + 1 : vw, tx = Metrics.Round(vx + used + size * TrendGap);
                    WeatherArt.Trend(p, c, tx, top + lh, left + room - tx + 1, vh, Trend(m, size));
                }
            }
        }

        /// <summary>The biggest size from lo (which always fits) to hi that fits every box, in steps of a quarter pixel.</summary>
        float Biggest(float lo, float hi, Func<int, float, bool> fits)
        {
            int steps = 0, max = Math.Max(0, (int)((hi - lo) * 4));
            while (max > steps)
            {
                int mid = (steps + max + 1) / 2;
                bool ok = true;
                for (int i = 0; ok && i < items.Count; i++) ok = fits(i, lo + mid / 4f);
                if (ok) steps = mid; else max = mid - 1;
            }
            return lo + steps / 4f;
        }
    }
}
