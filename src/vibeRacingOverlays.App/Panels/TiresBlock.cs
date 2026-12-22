using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>One value of a tire, with a colour and a sign when it needs attention.</summary>
    public struct TireValue
    {
        public string Text;
        /// <summary>0 = the style's.</summary>
        public uint Color;
        /// <summary>The sign of this tire is about this value.</summary>
        public bool Marked;
    }

    /// <summary>A kind of value: its label stands in the middle of the car, with the values of the tires on both sides.</summary>
    public sealed class TireRow
    {
        public string Label, Sample;
        public bool IsKey;
        /// <summary>Per tire (LF, RF, LR, RR): one value, or three across the tread.</summary>
        public TireValue[][] Values = new TireValue[4][];
        /// <summary>Per tire: the sign that goes with the colour; null = none.</summary>
        public string[] Marks = new string[4];
    }

    /// <summary>The picture of a tire: how much tread is left (1 or 3 parts), or a word when that isn't known of this tire.</summary>
    public sealed class TirePicture
    {
        public float[] Tread;
        public uint[] Colors;
        public string Word;
    }

    /// <summary>The four tires where they are on the car, seen from above.</summary>
    public sealed class TiresBlock : Block
    {
        public const string MarkSample = "▲|▼|!";
        const float WordPad = 0.3f, MarkSize = 0.7f, ZoneGap = 0.45f, LabelGap = 0.7f;
        readonly IReadOnlyList<TireRow> rows;
        readonly TirePicture[] tires;
        readonly int zones;
        readonly string word;

        /// <param name="zones">1, or 3 for the values across the tread.</param>
        /// <param name="word">The widest word a picture can have.</param>
        public TiresBlock(IReadOnlyList<TireRow> rows, TirePicture[] tires, int zones, string word) { this.rows = rows; this.tires = tires; this.zones = zones; this.word = word; }

        float Picture(Metrics m) { return m.Width(word, m.S.SmallSize) + 2 * m.Of(WordPad); }
        static float Mark(Metrics m) { return (float)Math.Ceiling(Metrics.EmOf(MarkSample) * m.Size(MarkSize)) + 1; }
        float Zone(Metrics m) { return (float)Math.Ceiling(rows.Max(r => m.Width(r.Sample, r.IsKey ? m.S.KeySize : 1))); }
        float Values(Metrics m) { return zones * Zone(m) + (zones - 1) * m.Of(ZoneGap); }
        float Labels(Metrics m) { return (float)Math.Ceiling(rows.Max(r => m.Width(r.Label, m.S.LabelSize, false))); }
        static float Edge(Metrics m) { return Math.Max(2, m.Of(0.2f)); }

        public override float NeedWidth(Metrics m) { return 2 * (m.Pad + Picture(m) + m.Gap + Mark(m) + Values(m) + m.Of(LabelGap)) + Labels(m); }
        public override float NeedHeight(Metrics m) { return 2 * (rows.Count * m.Row + 2 * Edge(m)) + 1; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            var s = p.S;
            float zone = Zone(m), zoneGap = m.Of(ZoneGap), values = Values(m), mark = Mark(m), edge = Edge(m), labels = Labels(m);
            // extra width: a bit for the pictures (a tire is about twice as long as wide), the rest between everything
            float half = Metrics.Round((h - 1) / 2), free = w - NeedWidth(m);
            float picture = Metrics.Round(Math.Max(Picture(m), Math.Min((half - 2 * edge) * 0.45f, Picture(m) + free * 0.2f)));
            free = Math.Max(0, w - NeedWidth(m) - 2 * (picture - Picture(m)));
            float gap = m.Gap + Metrics.Round(free * 0.2f), labelGap = m.Of(LabelGap) + Metrics.Round(free * 0.15f);
            float pad = m.Pad + Metrics.Round(free * 0.15f);
            float left = x + pad + picture + gap + mark, right = x + w - pad - picture - gap - mark - values;   // the values
            float from = left - mark, to = right + values + mark;

            for (int axle = 0; axle < 2; axle++)
            {
                float top = axle == 0 ? y : y + h - half, th = half - 2 * edge;
                DrawPicture(p, x + pad, top + edge, picture, th, tires[axle * 2]);
                DrawPicture(p, x + w - pad - picture, top + edge, picture, th, tires[axle * 2 + 1]);
                for (int r = 0; r < rows.Count; r++)
                {
                    var row = rows[r];
                    float y0 = top + edge + Metrics.Round(th * r / rows.Count), rh = top + edge + Metrics.Round(th * (r + 1) / rows.Count) - y0;
                    if (row.IsKey && s.KeyBg != 0) p.Rect(from - m.Of(0.2f), y0, to - from + 2 * m.Of(0.2f), rh, s.KeyBg);
                    if (s.RowLines && r < rows.Count - 1) p.Rect(from, y0 + rh - 1, to - from, 1, s.Soft);
                    p.Text(left + values, y0, right - left - values, rh, row.Label, s.Label, Align.Center, s.LabelSize, false);
                    for (int side = 0; side < 2; side++)
                    {
                        int tire = axle * 2 + side;
                        float at = side == 0 ? left : right;
                        var v = row.Values[tire];
                        bool bold = !s.KeyOnly || row.IsKey;
                        float ratio = row.IsKey ? s.KeySize : 1;
                        for (int k = 0; k < v.Length; k++)
                        {
                            float vx = at + (v.Length == 1 && zones == 3 ? 1 : k) * (zone + zoneGap);   // one value among rows of three: in the middle
                            p.Text(vx, y0, zone, rh, v[k].Text, v[k].Color != 0 ? v[k].Color : bold ? s.Value : s.Label, Align.Right, ratio, bold);
                            // which of the three the sign is about, also without colour
                            if (v.Length == 3 && v[k].Marked)
                            {
                                float tw = Math.Min(zone, m.Width(v[k].Text, ratio, bold)), t = Math.Max(1, Metrics.Round(m.Px));
                                p.Rect(vx + zone - tw, y0 + Metrics.Round((rh + m.Size(ratio) * 0.72f) / 2) + 1, tw, t, v[k].Color);
                            }
                        }
                        if (row.Marks[tire] != null)
                            p.Text(side == 0 ? left - mark : right + values, y0, mark, rh, row.Marks[tire], v.First(z => z.Marked).Color, side == 0 ? Align.Left : Align.Right, MarkSize);
                    }
                }
            }
            p.Rect(x, y + half, w, 1, s.Line);
        }

        static void DrawPicture(Pen p, float x, float y, float w, float h, TirePicture t)
        {
            float r = p.S.BlockRadius * p.M.Px;
            if (t.Tread == null)
            {
                p.Rect(x, y, w, h, p.S.Line, r);
                if (t.Word != null) p.Text(x + 1, y, w - 2, h, t.Word, p.S.Label, Align.Center, p.S.SmallSize);
                return;
            }
            int n = t.Tread.Length;
            float gap = Math.Max(1, Metrics.Round(p.M.Px * 2));
            for (int i = 0; i < n; i++)
            {
                float x0 = Metrics.Round((w + gap) * i / n), x1 = Metrics.Round((w + gap) * (i + 1) / n) - gap;
                float fill = Metrics.Round(h * Math.Max(0, Math.Min(1, t.Tread[i])));
                p.Rect(x + x0, y, x1 - x0, h, p.S.Line, r);
                p.Rect(x + x0, y + h - fill, x1 - x0, fill, t.Colors[i], r);
            }
        }
    }
}
