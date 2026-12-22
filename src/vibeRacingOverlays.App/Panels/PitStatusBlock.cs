using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>One line that says where you are in the pits, or what is wrong: a warning gets the whole line.</summary>
    public sealed class PitStatusBlock : Block
    {
        const float Height = 1.9f;
        public string Text;
        /// <summary>Every text it can have: the size doesn't change with the text.</summary>
        public IReadOnlyList<string> Texts;
        /// <summary>Colour of a warning; 0 = nothing wrong.</summary>
        public uint Color;

        public PitStatusBlock() { Grow = 1.2f; }

        float Longest { get { return Texts.Max(t => Metrics.Em(t)); } }
        static float Pad(Metrics m) { return Math.Max(6 * m.Px, m.Of(0.5f)); }   // the same as the values below it (HeroBlock)

        public override float NeedWidth(Metrics m) { return (float)Math.Ceiling(Longest * m.T + 1 + 2 * Pad(m)); }
        public override float NeedHeight(Metrics m) { return Metrics.Round(Height * m.Row / m.S.RowHeight); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float pad = Pad(m), size = Math.Max(m.T, Math.Min(h * 0.5f, (w - 2 * pad - 1) / Longest));
            uint ink = Color != 0 ? Color : p.S.Label;
            if (Color != 0 && p.S.StateBlock)
            {
                float e = Math.Max(2, Metrics.Round(3 * m.Px));
                p.Rect(x + e, y + e, w - 2 * e, h - 2 * e, Color, p.S.BlockRadius * m.Px);
                ink = p.S.OnBlock;
            }
            else p.Rect(x, y + h - 1, w, 1, p.S.Line);
            p.List.Text(x + pad, y, w - 2 * pad, h, Text, size, ink, Align.Left, Color != 0 || !p.S.KeyOnly, TextFit.Shrink);
        }
    }
}
