using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>How a value shows that it needs attention.</summary>
    public enum Attention { None, Soft, Full }

    /// <summary>A big value with its label.</summary>
    public sealed class HeroCell
    {
        public string Label, Value;
        /// <summary>The widest value it can have ("188.8"): the size of the digits doesn't change with the value.</summary>
        public string Sample;
        /// <summary>Colour of the value; 0 = the style's.</summary>
        public uint Color;
        /// <summary>The key figure of the widget: Focus gives it a light track.</summary>
        public bool IsKey;
        /// <summary>A state (Pit): Klasse draws it on a block in its colour.</summary>
        public Attention State;
        /// <summary>Digits stay in place when a sign comes and goes: the value is to the right in the width of its Sample.</summary>
        public bool Steady;
    }

    /// <summary>Big values next to each other, or in a grid of a number of columns. Labels and digits have one size.</summary>
    public sealed class HeroBlock : Block
    {
        const float Digits = 1.5f, Label = 0.8f, Height = 3.1f;
        readonly IReadOnlyList<HeroCell> cells;
        readonly int columns;

        public HeroBlock(IReadOnlyList<HeroCell> cells, int columns) { this.cells = cells; this.columns = Math.Max(1, columns); Grow = 2.2f; }

        int Rows { get { return (cells.Count + columns - 1) / columns; } }
        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }
        static float Min(Metrics m, HeroCell c) { return (float)Math.Ceiling(Math.Max(m.Width(c.Label, Label, false), m.Width(c.Sample, Digits)) + 2 * Pad(m)); }

        public override float NeedWidth(Metrics m) { return Rows == 1 ? cells.Sum(c => Min(m, c)) : columns * cells.Max(c => Min(m, c)); }
        public override float NeedHeight(Metrics m) { return Metrics.Round(Height * m.Row / m.S.RowHeight) * Rows; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float pad = Pad(m), free = Math.Max(0, w - (Rows == 1 ? NeedWidth(m) : 0)) / cells.Count;
            // one row: wide values get a wider box; a grid: equal boxes, and a last one alone gets the whole row
            var box = new (float X, float W, float Y, float H)[cells.Count];
            float px = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % columns, row = i / columns;
                float y0 = Metrics.Round(h * row / Rows), y1 = Metrics.Round(h * (row + 1) / Rows);
                if (Rows == 1) { float cw = Min(m, cells[i]) + free; box[i] = (Metrics.Round(px), 0, y0, y1 - y0); px += cw; box[i].W = Metrics.Round(px) - box[i].X; }
                else
                {
                    float x0 = Metrics.Round(w * col / columns), x1 = i == cells.Count - 1 ? w : Metrics.Round(w * (col + 1) / columns);
                    box[i] = (x0, x1 - x0, y0, y1 - y0);
                }
            }
            float size = box.Min(b => b.H - 6) * 0.6f, label = float.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                float room = box[i].W - 2 * pad - 1;
                size = Math.Min(size, room / Metrics.Em(cells[i].Sample));
                label = Math.Min(label, room / Metrics.Em(cells[i].Label, false));
            }
            label = Math.Max(m.Size(Label), Math.Min(label, Math.Min(size * 0.56f, 26 * m.Px)));
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                var b = box[i];
                float bx = x + b.X, by = y + b.Y;
                uint ink = c.Color != 0 ? c.Color : p.S.Value, lab = p.S.Label;
                if (c.State != Attention.None && p.S.StateBlock)
                {
                    float e = Math.Max(2, Metrics.Round(3 * m.Px));
                    if (c.State == Attention.Full) { p.Rect(bx + e, by + e, b.W - 2 * e, b.H - 2 * e, ink, p.S.BlockRadius * m.Px); ink = lab = p.S.OnBlock; }
                    else p.Rect(bx + e, by + e, b.W - 2 * e, b.H - 2 * e, Argb.WithAlpha(ink, 0.2), p.S.BlockRadius * m.Px);
                }
                else if (c.IsKey && p.S.KeyBg != 0) p.Rect(bx, by, b.W, b.H, p.S.KeyBg);
                // label and value are one group, centred in the box
                float lh = label * 1.35f, vh = Math.Min(size * 1.1f, b.H - label * 1.35f), top = by + Math.Max(0, (b.H - lh - vh) / 2);
                p.List.Text(bx + pad, top, b.W - 2 * pad, lh, c.Label, label, lab, Align.Left, false, TextFit.Shrink);
                p.List.Text(bx + pad, top + lh, c.Steady ? (float)Math.Ceiling(Metrics.Em(c.Sample) * size) + 1 : b.W - 2 * pad, vh, c.Value, size, ink, c.Steady ? Align.Right : Align.Left, true, TextFit.Shrink);
            }
        }
    }

    /// <summary>A bar that fills up to a part of its width, with a mark at the end.</summary>
    public sealed class BarBlock : Block
    {
        readonly float part;
        readonly uint color;
        public BarBlock(float part, uint color) { this.part = Math.Max(0, Math.Min(1, part)); this.color = color; Grow = 0.3f; }

        public override float NeedWidth(Metrics m) { return m.Of(6); }
        public override float NeedHeight(Metrics m) { return m.Of(0.75f); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            float full = w - 2 * p.M.Pad, t = Math.Max(4, Metrics.Round(Math.Min(h * 0.5f, 12 * p.M.Px))), at = y + Metrics.Round((h - t) / 2), done = Metrics.Round(full * part);
            p.Rect(x + p.M.Pad, at, full, t, p.S.Soft, t / 2);
            p.Rect(x + p.M.Pad, at, done, t, color, t / 2);
            p.Rect(x + p.M.Pad + Math.Max(0, Math.Min(full - 2, done - 1)), at - 2, 2, t + 4, p.S.Value);
        }
    }
}
