using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The bar of the Fuel delta widget, from the middle: to the left = less fuel than the target, to the right = more.
    /// Two marks show how many litres a lap make the fuel last a lap more or a lap less.
    /// </summary>
    public sealed class FuelDeltaBarBlock : Block
    {
        const string More = "+1 lap", Less = "-1 lap";
        // beyond the end of the bar: a triangle that points outwards
        const string Left = "fill:M4,12 L19,2.5 L19,21.5 Z", Right = "fill:M20,12 L5,2.5 L5,21.5 Z";
        const float BarHeight = 1.3f, MarkText = 1.1f;

        /// <summary>Litres against the target, + = too much; null = nothing to compare: no bar, because an empty one reads as "exactly on target".</summary>
        public double? Delta;
        /// <summary>Litres at which the bar is full.</summary>
        public double Range = 1;
        /// <summary>Colour of the bar; the direction is the second sign.</summary>
        public uint Color;
        /// <summary>Keeps room for the marks, also while there are none.</summary>
        public bool Marks;
        /// <summary>Litres a lap from the target to a lap more (negative) and a lap less (positive).</summary>
        public double? OneMore, OneLess;

        static float TextWidth(Metrics m) { return Math.Max(m.Width(More, m.S.TitleSize, false), m.Width(Less, m.S.TitleSize, false)); }
        static int Space(Metrics m) { return Math.Max(2, m.Of(0.2f)); }

        public override float NeedWidth(Metrics m) { return 2 * m.Pad + (float)Math.Ceiling(Math.Max(m.Of(9), Marks ? 2 * (TextWidth(m) + Space(m) + 1) : 0)); }
        public override float NeedHeight(Metrics m) { return m.Of(BarHeight) + (Marks ? m.Of(MarkText) : 0); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            if (Delta == null) return;
            var m = p.M;
            float text = Marks ? Metrics.Round(h * MarkText / (BarHeight + MarkText)) : 0, room = h - text;
            // clearly a bar, not a block, also in a high window; with marks it stays close to their words
            float t = Math.Max(5, Metrics.Round(Math.Min(room * 0.56f, w * 0.12f))), top = y + Metrics.Round(Marks ? room - t - room * 0.14f : (room - t) / 2);
            float mid = x + Metrics.Round(w / 2), half = Metrics.Round(w / 2) - m.Pad - 1, line = Math.Max(2, Metrics.Round(2 * m.Px));
            float over = Math.Min(Math.Max(2, Metrics.Round(t * 0.16f)), top - y);
            double v = Delta.Value;
            float len = Metrics.Round(half * Math.Min(1, Math.Abs(v) / Range));
            p.Rect(mid - half, top, 2 * half, t, p.S.Soft, p.S.BlockRadius * m.Px);
            p.Rect(v < 0 ? mid - len : mid, top, len, t, Color);
            if (Math.Abs(v) > Range)
            {
                float s = Metrics.Round(t * 0.8f);
                p.List.Icon(v < 0 ? mid - half + 2 : mid + half - 2 - s, top + Metrics.Round((t - s) / 2), s, v < 0 ? Left : Right, p.S.OnBlock);
            }
            if (Marks)
            {
                Mark(p, OneMore, More, mid, half, line, top, t, over, text);
                Mark(p, OneLess, Less, mid, half, line, top, t, over, text);
            }
            p.Rect(mid - Metrics.Round(line / 2), top - over, line, t + 2 * over, p.S.Value);
        }

        /// <summary>A mark that is further away than the bar goes isn't within reach this lap: then it isn't there.</summary>
        void Mark(Pen p, double? at, string word, float mid, float half, float line, float top, float t, float over, float text)
        {
            if (at == null || Math.Abs(at.Value) > Range) return;
            var m = p.M;
            bool left = at.Value < 0;
            float mx = mid + Metrics.Round(half * at.Value / Range) - Metrics.Round(line / 2), w = m.Width(word, p.S.TitleSize, false), gap = Space(m);
            float end = top + t + over;
            p.Rect(mx, top - over, line, t + 2 * over, p.S.Label);
            // the words go outwards from their own side of the middle, so they never meet
            float tx = left ? Math.Max(mid - half, Math.Min(mx + line, mid - gap) - w) : Math.Min(mid + half - w, Math.Max(mx, mid + gap));
            p.Text(tx, end, w, text - over, word, p.S.Label, left ? Align.Right : Align.Left, p.S.TitleSize, false);
        }
    }
}
