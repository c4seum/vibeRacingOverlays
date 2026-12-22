using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>What a block draws with: the display list and the style at the size that was found.</summary>
    public sealed class Pen
    {
        public readonly DisplayList List;
        public readonly Metrics M;
        public StyleTokens S { get { return M.S; } }

        public Pen(DisplayList list, Metrics m) { List = list; M = m; }

        public void Rect(float x, float y, float w, float h, uint color, float radius = 0) { List.Rect(x, y, w, h, color, radius); }

        /// <summary>Text at a ratio of the text size, centred on its capitals.</summary>
        public void Text(float x, float y, float w, float h, string text, uint color, Align align = Align.Left, float ratio = 1, bool bold = true, TextFit fit = TextFit.Shrink)
        {
            List.Text(x, y, w, h, text, M.Size(ratio), color, align, bold, fit);
        }

        /// <summary>A filled block of the height all blocks in a row have, centred in the row. Returns its top and height.</summary>
        public (float Y, float H) Block(float x, float y, float w, float h, uint color)
        {
            float bh = Math.Min(h - 3, M.Of(S.BlockHeight)), by = y + Metrics.Round((h - bh) / 2);
            Rect(x, by, w, bh, color, S.BlockRadius * M.Px);
            return (by, bh);
        }

        /// <summary>A short word on a filled block (PIT, TOW).</summary>
        public void Badge(float x, float y, float w, float h, string text, uint bg, uint fg)
        {
            Block(x, y, w, h, bg);
            Text(x + 1, y, w - 2, h, text, fg, Align.Center, S.SmallSize);
        }

        /// <summary>A block with an icon; black blocks get a thin white edge, so they show on dark rows.</summary>
        public void IconBadge(float x, float y, float w, float h, string icon, uint bg, uint fg)
        {
            var b = Block(x, y, w, h, bg == 0xFF000000 ? 0xFFFFFFFF : bg);
            if (bg == 0xFF000000) Rect(x + 1, b.Y + 1, w - 2, b.H - 2, bg, S.BlockRadius * M.Px - 1);
            float s = Math.Max(4, Math.Min(w, b.H) - 4);
            List.Icon(x + Metrics.Round((w - s) / 2), b.Y + Metrics.Round((b.H - s) / 2), s, icon, fg);
        }

        /// <summary>
        /// The class: its iRacing colour, and the same in a shape that reads without colour: 1 piece for the fastest class,
        /// 2 for the next, up to 4.
        /// </summary>
        public void ClassMark(float x, float y, float w, float h, int rank, uint color)
        {
            int n = Math.Max(1, Math.Min(4, rank));
            float gap = Math.Max(2, Metrics.Round(h * 0.09f)), s = (h - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++) Rect(x, y + Metrics.Round(i * (s + gap)), w, Math.Max(1, Metrics.Round(s)), color);
        }
    }

    /// <summary>
    /// A part of a widget: says how big it is at a text size and draws itself in the box it gets, which is that size or
    /// bigger. A block shows everything it was given: it never leaves something out because of the size.
    /// </summary>
    public abstract class Block
    {
        public abstract float NeedWidth(Metrics m);
        public abstract float NeedHeight(Metrics m);
        public abstract void Draw(Pen p, float x, float y, float w, float h);
        /// <summary>Share in extra height, next to its own height: rows 1, headers less.</summary>
        public float Grow = 1;
        /// <summary>Counts for the size, but isn't there now (fewer cars than rows): what follows moves up.</summary>
        public bool Absent;
    }

    /// <summary>Blocks below each other. Extra height is shared by <see cref="Block.Grow"/>.</summary>
    public sealed class Stack : Block
    {
        public readonly List<Block> Blocks = new List<Block>();

        public Stack Add(Block b) { Blocks.Add(b); return this; }

        public override float NeedWidth(Metrics m)
        {
            float w = 0;
            foreach (var b in Blocks) w = Math.Max(w, b.NeedWidth(m));
            return (float)Math.Ceiling(w);
        }

        public override float NeedHeight(Metrics m)
        {
            float h = 0;
            foreach (var b in Blocks) h += b.NeedHeight(m);
            return h;
        }

        public override void Draw(Pen p, float x, float y, float w, float h) { DrawIn(p, x, y, w, h); }

        /// <summary>Draws the blocks and returns the height they take (less than h while blocks are absent).</summary>
        public float DrawIn(Pen p, float x, float y, float w, float h)
        {
            float need = 0, share = 0;
            foreach (var b in Blocks) { float n = b.NeedHeight(p.M); need += n; share += n * b.Grow; }
            float rest = share > 0 ? Math.Max(0, h - need) / share : 0;
            // the edges are rounded, not the heights: no seams and the last block ends exactly on the edge
            double at = 0;
            foreach (var b in Blocks)
            {
                if (b.Absent) continue;
                float n = b.NeedHeight(p.M);
                int from = Metrics.Round(at);
                at += n + rest * n * b.Grow;
                b.Draw(p, x, y + from, w, Metrics.Round(at) - from);
            }
            return Metrics.Round(at);
        }
    }

    /// <summary>Two stacks next to each other with a thin line between them.</summary>
    public sealed class Side : Block
    {
        readonly Stack left, right;
        public Side(Stack left, Stack right) { this.left = left; this.right = right; }

        public override float NeedWidth(Metrics m) { return left.NeedWidth(m) + right.NeedWidth(m); }
        public override float NeedHeight(Metrics m) { return Math.Max(left.NeedHeight(m), right.NeedHeight(m)); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            float l = left.NeedWidth(p.M), r = right.NeedWidth(p.M);
            l = Metrics.Round(l + Math.Max(0, w - l - r) * 0.4f);
            left.Draw(p, x, y, l, h);
            right.Draw(p, x + l, y, w - l, h);
            p.Rect(x + l, y, 1, h, p.S.Line);
        }
    }

    /// <summary>The line between two groups of rows (the leaders and the cars around you).</summary>
    public sealed class SeparatorBlock : Block
    {
        public SeparatorBlock() { Grow = 0; }
        public override float NeedWidth(Metrics m) { return 0; }
        public override float NeedHeight(Metrics m) { return m.Separator; }
        public override void Draw(Pen p, float x, float y, float w, float h) { p.Rect(x, y, w, h - 1, p.S.Line); }
    }
}
