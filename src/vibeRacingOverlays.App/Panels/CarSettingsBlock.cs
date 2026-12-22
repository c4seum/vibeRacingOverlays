using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The settings of the car next to or below each other and, for a moment after a change, only the changed one, big and
    /// with an arrow up or down. Both need the same room, so the widget never moves or resizes with a change.
    /// </summary>
    public sealed class CarSettingsBlock : Block
    {
        const float Label = 0.9f, Digits = 2.2f, Arrow = 0.5f, ArrowGap = 0.22f, LabelGap = 0.35f, LabelShare = 0.5f;
        readonly IReadOnlyList<HeroCell> cells;
        readonly HeroBlock all;      // null = the widget only shows changes
        readonly HeroCell big;       // null = nothing changed
        readonly int step;

        /// <param name="cells">Everything that can be shown big: it decides the room.</param>
        /// <param name="all">The normal view; null = only changes are shown.</param>
        /// <param name="big">The one to show big now; null = the normal view.</param>
        /// <param name="step">1 = went up, -1 = down, 0 = no arrow.</param>
        public CarSettingsBlock(IReadOnlyList<HeroCell> cells, HeroBlock all, HeroCell big, int step)
        {
            this.cells = cells; this.all = all; this.big = big; this.step = step;
            Grow = 2.2f;
        }

        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }
        /// <summary>Arrow and widest value, at a value size of 1.</summary>
        static float ValueEm(HeroCell c) { return Arrow + ArrowGap + Metrics.EmOf(c.Sample); }

        // the smallest room is label above value; a flat, wide box puts them next to each other
        public override float NeedWidth(Metrics m)
        {
            float w = all != null ? all.NeedWidth(m) : 0;
            foreach (var c in cells) w = Math.Max(w, Math.Max(m.Width(c.Label, Label), ValueEm(c) * m.Of(Digits) + 1) + 2 * Pad(m));
            return (float)Math.Ceiling(w);
        }

        public override float NeedHeight(Metrics m)
        {
            float h = m.Of(1.1f * Digits) + Metrics.Round(m.Size(Label) * 1.35f) + Math.Max(6, m.Of(0.3f));
            return Math.Max(h, all != null ? all.NeedHeight(m) : 0);
        }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            if (big == null) { all.Draw(p, x, y, w, h); return; }
            var m = p.M;
            // the same tint and track as other values that ask for attention, without a colour: up or down isn't good or bad
            float e = Math.Max(2, Metrics.Round(3 * m.Px));
            if (p.S.StateBlock) p.Rect(x + e, y + e, w - 2 * e, h - 2 * e, Argb.WithAlpha(p.S.Value, 0.2), p.S.BlockRadius * m.Px);
            else if (p.S.KeyBg != 0) p.Rect(x, y, w, h, p.S.KeyBg);

            // as big as this setting can be: its widest value decides, so turning a knob never changes the size
            float room = w - 2 * Pad(m), high = h - 6, least = m.Size(Label);
            float digits = Metrics.EmOf(big.Sample), value = ValueEm(big), label = Metrics.Em(big.Label);
            // label above the arrow and value, or in a flat box all on one line, with the label at half the size
            float above = Math.Min(room / value, (high - least * 1.35f) / 1.1f), beside = Math.Min(high / 1.1f, room / (value + LabelGap + label * LabelShare));
            bool flat = beside > above && beside * LabelShare >= least;

            float size = flat ? beside : above, lab = size * LabelShare;
            if (!flat) lab = Math.Max(least, Math.Min(room / label, Math.Min(lab, (high - size * 1.1f) / 1.35f)));
            float lw = label * lab + 1, vw = digits * size + 1, arrow = Metrics.Round(size * Arrow), gap = Metrics.Round(size * ArrowGap);
            float vh = size * 1.1f, lh = lab * 1.35f, top = y + (h - vh - (flat ? 0 : lh)) / 2, vy = flat ? top : top + lh;
            float valueW = arrow + gap + vw, group = flat ? lw + size * LabelGap + valueW : Math.Max(lw, valueW);
            float left = x + Metrics.Round(Math.Max(Pad(m), (w - group) / 2)), vx = flat ? left + Metrics.Round(lw + size * LabelGap) : left;

            p.List.Text(left, top, lw, flat ? vh : lh, big.Label, lab, p.S.Label, Align.Left, true, TextFit.Shrink);
            if (step != 0) p.List.Icon(vx, Metrics.Round(vy + (vh - arrow) / 2), arrow, step > 0 ? Icons.Up : Icons.Down, p.S.Value);
            p.List.Text(vx + arrow + gap, vy, vw, vh, big.Value, size, p.S.Value, Align.Left, true, TextFit.Shrink);
        }
    }
}
