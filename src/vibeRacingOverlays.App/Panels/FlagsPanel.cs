using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// How a flag looks: its word, its real colours (not style roles: a flag is yellow in every style) and its picture,
    /// as filled shapes in a 24x24 box (see <see cref="Icons"/>) on top of each other. Flags that share a colour differ in
    /// shape: waved, striped, a disc, a cross, rolled up.
    /// </summary>
    public sealed class FlagArt
    {
        const uint Yellow = 0xFFFFD500, Red = 0xFFE0322B, Blue = 0xFF1F6FE5, Green = 0xFF2DBE5A, Orange = 0xFFF5821F, White = 0xFFFFFFFF, Black = 0xFF000000;

        const string Pole = "fill:M1.5,1 L3.3,1 L3.3,23 L1.5,23 Z";
        const string Cloth = "fill:M3.3,1.5 L23,1.5 L23,15.5 L3.3,15.5 Z", Inner = "fill:M3.3,2.4 L22.1,2.4 L22.1,14.6 L3.3,14.6 Z";
        const string Outline = "fill:M3.3,1.5 L23,1.5 L23,15.5 L3.3,15.5 Z M3.3,2.7 L3.3,14.3 L21.8,14.3 L21.8,2.7 Z";
        const string Wave = "fill:M3.3,2.6 C5.5,0.6 7.8,0.9 10,2.6 C12.2,4.3 14.3,4.6 16.5,2.9 C18.7,1.2 20.8,1.2 23,2.6 L23,16 C20.8,14.6 18.7,14.6 16.5,16.3 C14.3,18 12.2,17.7 10,16 C7.8,14.3 5.5,14 3.3,16 Z";
        const string Fold = "fill:M10,2.6 C12.2,4.3 14.3,4.6 16.5,2.9 L16.5,16.3 C14.3,18 12.2,17.7 10,16 Z";
        const string Stripes = "fill:M6.1,1.5 L8.9,1.5 L8.9,15.5 L6.1,15.5 Z M11.7,1.5 L14.5,1.5 L14.5,15.5 L11.7,15.5 Z M17.3,1.5 L20.1,1.5 L20.1,15.5 L17.3,15.5 Z";
        const string Disc = "fill:M12.7,4.1 A4.4,4.4 0 1 1 12.69,4.1 Z";
        const string CrossA = "fill:M3.3,2.4 L5.6,2.4 L22.1,13.1 L22.1,14.6 L19.8,14.6 L3.3,3.9 Z", CrossB = "fill:M22.1,2.4 L19.8,2.4 L3.3,13.1 L3.3,14.6 L5.6,14.6 L22.1,3.9 Z";
        // rolled around its pole, held at an angle
        const string RollPole = "fill:M0.9,21.9 L2.1,23.1 L9,16.2 L7.8,15 Z", Roll = "fill:M9.98,17.98 L6.02,14.02 L18.52,1.52 L22.48,5.48 Z", RollInner = "fill:M9.98,16.7 L7.3,14.02 L18.52,2.8 L21.2,5.48 Z";
        const string Bands = "fill:M10.54,10.78 L11.18,10.14 L13.86,12.82 L13.22,13.46 Z M14.74,6.58 L15.38,5.94 L18.06,8.62 L17.42,9.26 Z";
        static readonly string Squares = MakeSquares();

        /// <summary>A mark on a strip: a disc or a cross that fills its box.</summary>
        public const string StripDisc = Icons.Ball, StripCross = "M4,4 L20,20 M20,4 L4,20";

        public string Word;
        /// <summary>The main colour, and text on it.</summary>
        public uint Color, Ink;
        /// <summary>A black flag: gets a white edge, or it wouldn't show on a dark panel.</summary>
        public bool Edged;
        public (string Path, uint Color)[] Picture;

        static string MakeSquares()
        {
            // 6 x 4 squares, every second one
            const float W = 19.7f / 6, H = 14f / 4;
            var sb = new System.Text.StringBuilder(Icons.FillPrefix);
            for (int r = 0; r < 4; r++)
                for (int c = r % 2; c < 6; c += 2)
                    sb.Append(FormattableString.Invariant($"M{3.3f + c * W:0.###},{1.5f + r * H:0.###} h{W:0.###} v{H:0.###} h-{W:0.###} Z "));
            return sb.ToString();
        }

        static readonly Dictionary<FlagKind, FlagArt> all = new Dictionary<FlagKind, FlagArt>
        {
            { FlagKind.Disqualified, new FlagArt { Word = "DISQUALIFIED", Color = Black, Ink = White, Edged = true, Picture = new[] { (Cloth, White), (Inner, Black), (CrossA, White), (CrossB, White) } } },
            { FlagKind.Black, new FlagArt { Word = "BLACK", Color = Black, Ink = White, Edged = true, Picture = new[] { (Cloth, White), (Inner, Black) } } },
            { FlagKind.Repair, new FlagArt { Word = "REPAIR", Color = Black, Ink = White, Edged = true, Picture = new[] { (Cloth, White), (Inner, Black), (Disc, Orange) } } },
            { FlagKind.FurledBlack, new FlagArt { Word = "WARNING", Color = Black, Ink = White, Edged = true, Picture = new[] { (Roll, White), (RollInner, Black), (Bands, White) } } },
            { FlagKind.Red, Plain("RED", Red, White) },
            { FlagKind.YellowWaving, new FlagArt { Word = "YELLOW WAVING", Color = Yellow, Ink = Black, Picture = new[] { (Wave, Yellow), (Fold, Shade(Yellow)) } } },
            { FlagKind.Yellow, Plain("YELLOW", Yellow, Black) },
            { FlagKind.Debris, new FlagArt { Word = "DEBRIS", Color = Yellow, Ink = Black, Picture = new[] { (Cloth, Yellow), (Stripes, Red) } } },
            { FlagKind.Blue, Plain("BLUE", Blue, White) },
            { FlagKind.Checkered, new FlagArt { Word = "CHECKERED", Color = White, Ink = Black, Picture = new[] { (Cloth, White), (Squares, Black) } } },
            { FlagKind.White, Plain("WHITE", White, Black) },
            { FlagKind.Green, Plain("GREEN", Green, Black) },
        };

        static FlagArt Plain(string word, uint color, uint ink) { return new FlagArt { Word = word, Color = color, Ink = ink, Picture = new[] { (Cloth, color) } }; }
        static uint Shade(uint c) { return Argb.Mix(c, Black, 0.28); }

        /// <summary>None: an empty outline, for Edit layout and the preview.</summary>
        public static FlagArt Of(FlagKind k, StyleTokens s)
        {
            FlagArt a;
            return all.TryGetValue(k, out a) ? a : new FlagArt { Word = "NO FLAG", Color = s.Soft, Ink = s.Quiet, Picture = new[] { (Outline, s.Quiet) } };
        }

        public static void Draw(Pen p, FlagKind k, float x, float y, float size)
        {
            p.List.Icon(x, y, size, k == FlagKind.FurledBlack ? RollPole : Pole, p.S.Label);
            foreach (var part in Of(k, p.S).Picture) p.List.Icon(x, y, size, part.Path, part.Color);
        }

        /// <summary>A surface in the colour of the flag; black gets its white edge.</summary>
        public void Surface(Pen p, float x, float y, float w, float h, float radius)
        {
            if (!Edged) { p.Rect(x, y, w, h, Color, radius); return; }
            float e = Math.Max(1, Metrics.Round(1.5f * p.M.Px));
            p.Rect(x, y, w, h, White, radius);
            p.Rect(x + e, y + e, w - 2 * e, h - 2 * e, Color, Math.Max(0, radius - e));
        }

        /// <summary>
        /// The flag as a strip: stripes and squares run along its length, marks stand on both sides of the word (which
        /// covers from <paramref name="wordAt"/> over <paramref name="wordLength"/>).
        /// </summary>
        public static void Strip(Pen p, FlagKind k, float x, float y, float w, float h, bool upright, float wordAt, float wordLength)
        {
            float length = upright ? h : w, t = upright ? w : h;
            // a part of the strip, by its place along and across it
            void Part(float along, float across, float l, float c, uint color)
            {
                l = Math.Min(l, length - along);
                if (upright) p.Rect(x + across, y + along, c, l, color); else p.Rect(x + along, y + across, l, c, color);
            }
            // whole pixels, and never hundreds of pieces on a thin strip along the whole screen
            float step = Math.Max(4, Metrics.Round(Math.Max(t, length / 80)));
            void Marks(string icon, uint color)
            {
                float size = Metrics.Round(t * 0.66f), gap = Math.Max(4 * t, length / 24), off = Metrics.Round((t - size) / 2);
                for (float d = t; wordAt - d - size >= 0; d += gap)
                    foreach (float a in new[] { Metrics.Round(wordAt - d - size), Metrics.Round(wordAt + wordLength + d) })
                        if (a + size <= length) p.List.Icon(upright ? x + off : x + a, upright ? y + a : y + off, size, icon, color);
            }

            var art = Of(k, p.S);
            switch (k)
            {
                case FlagKind.FurledBlack:
                    // rolled up: a narrow black band with white edges
                    float band = Math.Max(3, Metrics.Round(t * 0.5f)), at = Metrics.Round((t - band) / 2), e = Math.Max(1, Metrics.Round(1.5f * p.M.Px));
                    Part(0, at, length, band, White);
                    Part(0, at + e, length, Math.Max(1, band - 2 * e), Black);
                    return;
                case FlagKind.Checkered:
                    float half = Metrics.Round(t / 2);
                    step = Math.Max(3, Metrics.Round(Math.Max(half, length / 160)));
                    Part(0, 0, length, t, White);
                    int i = 0;
                    for (float a = 0; a < length; a += step, i++) Part(a, i % 2 == 0 ? 0 : half, step, i % 2 == 0 ? half : t - half, Black);
                    return;
                default:
                    art.Surface(p, x, y, w, h, 0);
                    if (k == FlagKind.YellowWaving || k == FlagKind.Debris)
                        for (float a = step; a < length; a += 2 * step) Part(a, 0, step, t, k == FlagKind.Debris ? Red : Shade(Yellow));
                    else if (k == FlagKind.Repair) Marks(StripDisc, Orange);
                    else if (k == FlagKind.Disqualified) Marks(StripCross, White);
                    return;
            }
        }
    }

    public enum FlagShape { Above, Beside, Bar }

    /// <summary>The picture of a flag with its word below or next to it. Klasse: the word on a block in the flag's colour; Focus: on the light track.</summary>
    public sealed class FlagBlock : Block
    {
        readonly FlagKind flag;
        readonly string samples;
        readonly FlagShape shape;
        readonly float picture, word;   // sizes as a ratio of the text size

        public FlagBlock(FlagKind flag, IEnumerable<string> words, FlagShape shape)
        {
            this.flag = flag;
            this.shape = shape;
            samples = string.Join("|", words);
            picture = shape == FlagShape.Above ? 4.2f : shape == FlagShape.Beside ? 2.8f : 1.35f;
            word = shape == FlagShape.Bar ? 1 : 1.25f;
        }

        // not m.Pad: that one gets tighter with the width, and these distances count for the height too
        static float Edge(Metrics m) { return Math.Max(3 * m.Px, m.Of(0.36f)); }
        float WordWidth(Metrics m) { return (float)Math.Ceiling(Metrics.EmOf(samples) * m.Size(word)) + 2 * m.Pad + 2; }
        float WordHeight(Metrics m) { return Metrics.Round(m.Row * word); }

        public override float NeedWidth(Metrics m)
        {
            float e = Edge(m);
            return (float)Math.Ceiling(shape == FlagShape.Above ? Math.Max(m.Of(picture), WordWidth(m)) + 2 * e : m.Of(picture) + WordWidth(m) + 3 * e);
        }

        public override float NeedHeight(Metrics m)
        {
            float e = Edge(m);
            return (float)Math.Ceiling(shape == FlagShape.Above ? m.Of(picture) + WordHeight(m) + 3 * e : Math.Max(m.Of(picture), WordHeight(m)) + 2 * e);
        }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            var art = FlagArt.Of(flag, p.S);
            float e = Metrics.Round(Edge(m)), size, bx, by, bw, bh;
            if (shape == FlagShape.Above)
            {
                // the word grows along with the height, the picture gets the rest
                bh = Metrics.Round(Math.Max(WordHeight(m), h * 0.27f));
                bw = w - 2 * e;
                size = (float)Math.Floor(Math.Min(w - 2 * e, h - bh - 3 * e));
                bx = x + e;
                by = y + h - e - bh;
                FlagArt.Draw(p, flag, x + Metrics.Round((w - size) / 2), y + e + Metrics.Round((h - bh - 3 * e - size) / 2), size);
            }
            else
            {
                size = (float)Math.Floor(Math.Min(h - 2 * e, w - 3 * e - WordWidth(m)));
                bx = x + size + 2 * e;
                bw = w - size - 3 * e;
                by = y + e;
                bh = h - 2 * e;
                FlagArt.Draw(p, flag, x + e, y + Metrics.Round((h - size) / 2), size);
            }
            uint ink = p.S.Value;
            if (flag == FlagKind.None) ink = art.Ink;
            else if (p.S.StateBlock) { art.Surface(p, bx, by, bw, bh, p.S.BlockRadius * m.Px); ink = art.Ink; }
            else p.Rect(bx, by, bw, bh, p.S.KeyBg, p.S.BlockRadius * m.Px);
            float room = bw - 2 * m.Pad, text = Math.Min(bh * 0.62f, (room - 1) / Metrics.EmOf(samples));
            p.List.Text(bx + m.Pad, by, room, bh, art.Word, text, ink, Align.Center, true, TextFit.Shrink);
        }
    }

    /// <summary>
    /// A strip in the colours of the flag, for an edge of the screen, with the word in the middle on a dark plate.
    /// Deliberately a strip and not a frame around the whole screen: a see-through window costs GPU time for the pixels
    /// it covers, every frame of the game, also where it is empty. A strip is a small part of the screen.
    /// </summary>
    public sealed class FlagStripBlock : Block
    {
        const float Thick = 1.5f, Long = 40, Pitch = 1.1f, SpaceShare = 0.5f;
        readonly FlagKind flag;
        readonly IReadOnlyList<string> words;
        readonly bool upright, stretched;

        public FlagStripBlock(FlagKind flag, IReadOnlyList<string> words, bool upright, bool stretched)
        {
            this.flag = flag; this.words = words; this.upright = upright; this.stretched = stretched;
        }

        /// <summary>Room before and after the word on its plate (not m.Pad: that follows the width, a side edge is upright).</summary>
        static float Air(Metrics m) { return m.Of(0.5f); }

        /// <summary>Length of a word below each other, in letters: a space takes less.</summary>
        static float Letters(string word) { return word.Sum(c => c == ' ' ? SpaceShare : 1); }

        /// <summary>Length of the words along the strip at size 1.</summary>
        float Longest() { return upright ? words.Max(Letters) * Pitch : Metrics.EmOf(string.Join("|", words)); }

        float NeedLength(Metrics m)
        {
            float plate = (float)Math.Ceiling(Longest() * m.T) + 2 * Air(m) + 2;
            return Math.Max(stretched ? m.Of(Long) : 0, plate + 4 * m.Of(Thick));   // some flag on both sides of the word
        }

        public override float NeedWidth(Metrics m) { return upright ? m.Of(Thick) : NeedLength(m); }
        public override float NeedHeight(Metrics m) { return upright ? NeedLength(m) : m.Of(Thick); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            var art = FlagArt.Of(flag, p.S);
            float t = upright ? w : h, length = upright ? h : w;
            float size = Math.Min(t * 0.68f, (length - 2 * Air(m) - 2 - 2 * t) / Longest());
            size = Math.Max(m.T * 0.98f, size);
            float pitch = size * Pitch;
            float plate = Metrics.Round((upright ? Letters(art.Word) * pitch : Metrics.Em(art.Word) * size + 2) + 2 * Air(m)), at = Metrics.Round((length - plate) / 2);
            FlagArt.Strip(p, flag, x, y, w, h, upright, at, plate);
            uint ink = flag == FlagKind.None ? art.Ink : p.S.Value, back = Argb.FromRgb(p.S.Bg);
            if (!upright)
            {
                p.Rect(x + at, y, plate, h, back);
                p.List.Text(x + at, y, plate, h, art.Word, size, ink, Align.Center, true, TextFit.Shrink);
                return;
            }
            p.Rect(x, y + at, w, plate, back);
            float ly = y + at + Air(m);
            foreach (char c in art.Word)
            {
                if (c != ' ') p.List.Text(x, ly, w, pitch, c.ToString(), size, ink, Align.Center, true, TextFit.Shrink);
                ly += pitch * (c == ' ' ? SpaceShare : 1);
            }
        }
    }
}
