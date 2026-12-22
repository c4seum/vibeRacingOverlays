using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>A big value of the Delta widget: label above, and optionally room for the arrow next to it.</summary>
    public sealed class DeltaCell
    {
        public string Label, Value;
        /// <summary>The widest values it can have, separated by "|".</summary>
        public string Sample;
        /// <summary>Colour of the value; 0 = the style's.</summary>
        public uint Color;
        public bool IsKey;
        /// <summary>There is no value now: "-" in the middle.</summary>
        public bool Empty;
        /// <summary>Keeps room for the arrow, also while there is none.</summary>
        public bool HasTrend;
        /// <summary>+1 = losing time (arrow down), -1 = winning time (arrow up), 0 = no arrow.</summary>
        public int Trend;
    }

    /// <summary>
    /// The values of the Delta widget: like <see cref="HeroBlock"/> in size, but in the middle of their box (above the
    /// middle of the bar) and with an arrow in its own colour next to the number.
    /// </summary>
    public sealed class DeltaValuesBlock : Block
    {
        // the same proportions as HeroBlock; arrow and gap are a ratio of the digits
        const float Digits = 1.5f, Label = 0.8f, Height = 3.1f, Arrow = 0.58f, ArrowGap = 0.24f;
        readonly IReadOnlyList<DeltaCell> cells;
        readonly int columns;

        public DeltaValuesBlock(IReadOnlyList<DeltaCell> cells, int columns) { this.cells = cells; this.columns = Math.Max(1, columns); Grow = 1.4f; }

        int Rows { get { return (cells.Count + columns - 1) / columns; } }
        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }
        // the arrow's room is kept on both sides, so the number itself is in the middle
        static float Em(DeltaCell c) { return Metrics.EmOf(c.Sample) + (c.HasTrend ? 2 * (Arrow + ArrowGap) : 0); }
        static float Min(Metrics m, DeltaCell c) { return (float)Math.Ceiling(Math.Max(m.Width(c.Label, Label, false), Em(c) * m.Size(Digits) + 3) + 2 * Pad(m)); }

        public override float NeedWidth(Metrics m) { return Rows == 1 ? cells.Sum(c => Min(m, c)) : columns * cells.Max(c => Min(m, c)); }
        public override float NeedHeight(Metrics m) { return Metrics.Round(Height * m.Row / m.S.RowHeight) * Rows; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float pad = Pad(m), free = Math.Max(0, w - NeedWidth(m)) / cells.Count;
            var box = new (float X, float W, float Y, float H)[cells.Count];
            float at = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % columns, row = i / columns;
                float y0 = Metrics.Round(h * row / Rows), y1 = Metrics.Round(h * (row + 1) / Rows);
                if (Rows == 1)
                {
                    float x0 = Metrics.Round(at);
                    at += Min(m, cells[i]) + free;
                    box[i] = (x0, Metrics.Round(at) - x0, y0, y1 - y0);
                }
                else
                {
                    float x0 = Metrics.Round(w * col / columns);
                    box[i] = (x0, Metrics.Round(w * (col + 1) / columns) - x0, y0, y1 - y0);
                }
            }
            // one size for all digits and one for all labels
            float size = box.Min(b => b.H - 6) * 0.6f, label = float.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                float room = box[i].W - 2 * pad - 1;
                size = Math.Min(size, (room - 2) / Em(cells[i]));
                label = Math.Min(label, room / Metrics.Em(cells[i].Label, false));
            }
            label = Math.Max(m.Size(Label), Math.Min(label, Math.Min(size * 0.56f, 26 * m.Px)));
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                var b = box[i];
                float bx = x + b.X, by = y + b.Y;
                if (c.IsKey && p.S.KeyBg != 0) p.Rect(bx, by, b.W, b.H, p.S.KeyBg);
                float lh = label * 1.35f, vh = Math.Min(size * 1.1f, b.H - lh), top = by + Math.Max(0, (b.H - lh - vh) / 2);
                p.List.Text(bx + pad, top, b.W - 2 * pad, lh, c.Label, label, p.S.Label, Align.Center, false, TextFit.Shrink);
                // a fixed slot with the number to the right in it: the digits stay where they are when the sign changes
                float slot = (float)Math.Ceiling(Metrics.EmOf(c.Sample) * size) + 1, sx = bx + Metrics.Round((b.W - slot) / 2);
                p.List.Text(sx, top + lh, slot, vh, c.Value, size, c.Color != 0 ? c.Color : p.S.Value, c.Empty ? Align.Center : Align.Right, true, TextFit.Shrink);
                if (c.Trend == 0) continue;
                float icon = Metrics.Round(size * Arrow);
                p.List.Icon(sx + slot + Metrics.Round(size * ArrowGap), top + lh + Metrics.Round((vh - icon) / 2), icon, c.Trend < 0 ? Icons.Up : Icons.Down, c.Trend < 0 ? p.S.Good : p.S.Bad);
            }
        }
    }

    /// <summary>A bar from the middle: to the left = faster than the reference, to the right = slower (like - and + on a ruler).</summary>
    public sealed class DeltaBarBlock : Block
    {
        // more than the bar can show: a triangle at its end that points outwards
        const string Left = "fill:M4,12 L19,2.5 L19,21.5 Z", Right = "fill:M20,12 L5,2.5 L5,21.5 Z";
        readonly double? seconds;
        readonly double range;

        /// <param name="seconds">+ = slower; null = no reference: nothing is drawn, because an empty bar would read as "no difference".</param>
        public DeltaBarBlock(double? seconds, double range) { this.seconds = seconds; this.range = range; Grow = 1; }

        public override float NeedWidth(Metrics m) { return m.Of(9) + 2 * m.Pad; }
        public override float NeedHeight(Metrics m) { return m.Of(1.3f); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            if (seconds == null) return;
            var m = p.M;
            // clearly a bar, not a block, also in a high window
            float t = Math.Max(5, Metrics.Round(Math.Min(h * 0.56f, w * 0.12f))), top = y + Metrics.Round((h - t) / 2);
            float mid = x + Metrics.Round(w / 2), half = Metrics.Round(w / 2) - m.Pad - 1, mark = Math.Max(2, Metrics.Round(2 * m.Px));
            double v = seconds.Value;
            float len = Metrics.Round(half * Math.Min(1, Math.Abs(v) / range));
            bool faster = v < 0;
            p.Rect(mid - half, top, 2 * half, t, p.S.Soft, p.S.BlockRadius * m.Px);
            p.Rect(faster ? mid - len : mid, top, len, t, faster ? p.S.Good : p.S.Bad);
            if (Math.Abs(v) > range)
            {
                float s = Metrics.Round(t * 0.8f);
                p.List.Icon(faster ? mid - half + 2 : mid + half - 2 - s, top + Metrics.Round((t - s) / 2), s, faster ? Left : Right, p.S.OnBlock);
            }
            float over = Math.Max(2, Metrics.Round(t * 0.16f));
            over = Math.Min(over, top - y);
            p.Rect(mid - Metrics.Round(mark / 2), top - over, mark, t + 2 * over, p.S.Value);
        }
    }
}
