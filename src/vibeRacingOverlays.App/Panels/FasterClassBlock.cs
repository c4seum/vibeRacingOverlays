using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>Where the values of a <see cref="FasterClassBlock"/> go.</summary>
    public enum FasterClassShape { Row, ClassOnTop, Column }

    /// <summary>
    /// A class as big as the values next to it (or below it), like a <see cref="HeroBlock"/>: its mark and name in the class
    /// colour, how many cars follow, and the values. Labels, name and digits have one size each.
    /// </summary>
    public sealed class FasterClassBlock : Block
    {
        const float Digits = 1.5f, LabelRatio = 0.8f, Height = 3.5f;   // higher than a HeroBlock: the class is always on a block, its label must stay off the edge
        const float Mark = 0.2f, MarkGap = 0.28f, MoreGap = 0.45f, MoreSize = 0.8f;   // of the size of the name

        public string Label, Name, More;
        /// <summary>The widest label, name ("|" separates) and number of cars: the width doesn't change with what is shown.</summary>
        public string LabelSample, MoreSample;
        /// <summary>Width of the widest class name at size 1.</summary>
        public float NameEm;
        /// <summary>Class colour; 0 = no class to show.</summary>
        public uint Color;
        public int Rank;
        readonly IReadOnlyList<HeroCell> cells;
        readonly FasterClassShape shape;

        public FasterClassBlock(IReadOnlyList<HeroCell> cells, FasterClassShape shape) { this.cells = cells; this.shape = shape; Grow = 2.2f; }

        int Rows { get { return shape == FasterClassShape.Row ? 1 : shape == FasterClassShape.ClassOnTop ? 2 : 1 + cells.Count; } }
        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }

        float NameWidth { get { return Mark + MarkGap + NameEm + MoreGap + Metrics.Em(MoreSample) * MoreSize; } }
        float MinClass(Metrics m) { return Min(m, LabelSample, NameWidth); }
        static float MinValue(Metrics m, HeroCell c) { return Min(m, c.Label, Metrics.EmOf(c.Sample)); }
        static float Min(Metrics m, string label, float em) { return (float)Math.Ceiling(Math.Max(Metrics.EmOf(label, false) * m.Size(LabelRatio), em * m.Size(Digits)) + 2 + 2 * Pad(m)); }

        public override float NeedWidth(Metrics m)
        {
            if (shape == FasterClassShape.Row) return MinClass(m) + cells.Sum(c => MinValue(m, c));
            float value = cells.Count == 0 ? 0 : cells.Max(c => MinValue(m, c));
            return Math.Max(MinClass(m), shape == FasterClassShape.ClassOnTop ? value * cells.Count : value);
        }

        public override float NeedHeight(Metrics m) { return Metrics.Round(Height * m.Row / m.S.RowHeight) * Rows; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float pad = Pad(m);
            // place 0 is the class, the values follow
            var box = new (float X, float Y, float W, float H)[cells.Count + 1];
            float over = Math.Max(0, w - NeedWidth(m)) / box.Length, at = 0;
            for (int i = 0; i < box.Length; i++)
            {
                int row = shape == FasterClassShape.Row ? 0 : shape == FasterClassShape.ClassOnTop ? Math.Min(1, i) : i;
                float x0 = 0, x1 = w;
                if (shape == FasterClassShape.Row) { x0 = Metrics.Round(at); at += (i == 0 ? MinClass(m) : MinValue(m, cells[i - 1])) + over; x1 = i == box.Length - 1 ? w : Metrics.Round(at); }
                else if (shape == FasterClassShape.ClassOnTop && i > 0) { x0 = Metrics.Round(w * (i - 1) / cells.Count); x1 = Metrics.Round(w * i / cells.Count); }
                float y0 = Metrics.Round(h * row / Rows), y1 = Metrics.Round(h * (row + 1) / Rows);
                box[i] = (x + x0, y + y0, x1 - x0, y1 - y0);
            }

            float size = box.Min(b => b.H - 6) * 0.52f, label = float.MaxValue;
            for (int i = 0; i < box.Length; i++)
            {
                float room = box[i].W - 2 * pad - 1;
                size = Math.Min(size, room / (i == 0 ? NameWidth : Metrics.EmOf(cells[i - 1].Sample)));
                label = Math.Min(label, room / Metrics.EmOf(i == 0 ? LabelSample : cells[i - 1].Label, false));
            }
            label = Math.Max(m.Size(LabelRatio), Math.Min(label, Math.Min(size * 0.56f, 26 * m.Px)));
            float e = Math.Max(2, Metrics.Round(3 * m.Px)), lh = label * 1.35f;

            for (int i = 0; i < box.Length; i++)
            {
                var b = box[i];
                float vh = Math.Min(size * 1.1f, b.H - lh), top = b.Y + Math.Max(0, (b.H - lh - vh) / 2), left = b.X + pad, room = b.W - 2 * pad;
                void Surface(uint color) { p.Rect(b.X + e, b.Y + e, b.W - 2 * e, b.H - 2 * e, color, p.S.BlockRadius * m.Px); }
                if (i == 0)
                {
                    uint name = Color, lab = p.S.Label, more = p.S.Value;
                    if (p.S.ClassChip) Surface(Color != 0 ? Color : p.S.Soft);
                    if (Color == 0) name = p.S.Quiet;
                    else if (p.S.ClassChip) name = lab = more = Argb.ContrastText(Color);
                    p.List.Text(left, top, room, lh, Label, label, lab, Align.Left, false, TextFit.Shrink);
                    float mark = Color != 0 ? size * (Mark + MarkGap) : 0, mh = Metrics.Round(size * 0.78f);
                    if (Color != 0) p.ClassMark(left, top + lh + Metrics.Round((vh - mh) / 2), Math.Max(3, Metrics.Round(size * Mark)), mh, Rank, name);
                    float nw = Metrics.Em(Name) * size + 0.5f;
                    p.List.Text(left + mark, top + lh, nw, vh, Name, size, name, Align.Left, true, TextFit.Shrink);
                    float mx = left + mark + nw + size * MoreGap;
                    p.List.Text(mx, top + lh, left + room - mx, vh, More, size * MoreSize, more, Align.Left, true, TextFit.Shrink);
                    continue;
                }
                var c = cells[i - 1];
                uint ink = c.Color != 0 ? c.Color : p.S.Value, said = p.S.Label;
                if (c.State != Attention.None && p.S.StateBlock)
                {
                    if (c.State == Attention.Full) { Surface(ink); ink = said = p.S.OnBlock; }
                    else Surface(Argb.WithAlpha(ink, 0.2));
                }
                else if (c.IsKey && p.S.KeyBg != 0) p.Rect(b.X, b.Y, b.W, b.H, p.S.KeyBg);
                p.List.Text(left, top, room, lh, c.Label, label, said, Align.Left, false, TextFit.Shrink);
                p.List.Text(left, top + lh, room, vh, c.Value, size, ink, Align.Left, true, TextFit.Shrink);
            }
        }
    }
}
