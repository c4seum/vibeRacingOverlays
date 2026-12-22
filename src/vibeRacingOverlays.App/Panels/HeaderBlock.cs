using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>One item of a header: a value, with a label or an icon that says what it is.</summary>
    public sealed class HeaderItem
    {
        public string Key, Label, Value, Icon;
        public bool Right;
        /// <summary>Room to keep for the value at text size 1 (the widest it has been); 0 = its own width.</summary>
        public float Em;
        /// <summary>Colour of the value; 0 = the style's.</summary>
        public uint Color;
    }

    /// <summary>A row of label and value pairs, some to the left and some to the right.</summary>
    public static class HeaderRow
    {
        const float LabelGap = 0.32f, IconSize = 1.15f;

        static float Before(Metrics m, HeaderItem i)
        {
            float w = 0;
            if (i.Icon != null) w += m.Of(IconSize) + m.Of(LabelGap);
            if (!string.IsNullOrEmpty(i.Label)) w += m.Width(i.Label, m.S.LabelSize, false) + m.Of(LabelGap);
            return w;
        }

        public static float Need(Metrics m, IReadOnlyList<HeaderItem> items, float ratio = 1)
        {
            float w = 0;
            foreach (var i in items) w += Before(m, i) + Math.Max(i.Em, Metrics.Em(i.Value)) * m.Size(ratio) + 1;
            return w + m.Of(m.S.ItemGap) * Math.Max(0, items.Count - 1);
        }

        public static void Draw(Pen p, float x, float y, float w, float h, IReadOnlyList<HeaderItem> items, float ratio = 1)
        {
            var m = p.M;
            float gap = m.Of(m.S.ItemGap), lx = x, rx = x + w;
            float Put(HeaderItem i, float at)
            {
                if (i.Icon != null)
                {
                    float s = m.Of(IconSize);
                    p.List.Icon(at, y + Metrics.Round((h - s) / 2), s, i.Icon, p.S.Label);
                    at += s + m.Of(LabelGap);
                }
                if (!string.IsNullOrEmpty(i.Label))
                {
                    float lw = m.Width(i.Label, p.S.LabelSize, false);
                    p.Text(at, y, lw, h, i.Label, p.S.Label, Align.Left, p.S.LabelSize, false);
                    at += lw + m.Of(LabelGap);
                }
                float vw = m.Width(i.Value, ratio);
                p.Text(at, y, vw, h, i.Value, i.Color != 0 ? i.Color : p.S.Value, Align.Left, ratio);
                return at + vw;
            }
            foreach (var i in items) if (!i.Right) lx = Put(i, lx) + gap;
            for (int k = items.Count - 1; k >= 0; k--)
            {
                if (!items[k].Right) continue;
                rx -= Before(m, items[k]) + m.Width(items[k].Value, ratio);
                Put(items[k], rx);
                rx -= gap;
            }
        }

        /// <summary>The header items a widget's settings ask for (HeaderBar: the same items and formats as in Classic), as label and value.</summary>
        public static List<HeaderItem> From(IEnumerable<ColumnConfig> items, RaceSnapshot snap, string title, WidthMemory memory)
        {
            var res = new List<HeaderItem>();
            bool right = false;
            foreach (var c in items)
            {
                if (!c.Enabled) continue;
                if (c.Key == "spacer") { right = true; continue; }
                string v = c.Key == "title" ? title : HeaderBar.Text(c, snap);
                if (string.IsNullOrEmpty(v)) continue;
                string label = null;
                switch (c.Key)
                {
                    case "laps": label = "Lap"; if (v.StartsWith("Lap ")) v = v.Substring(4); break;
                    case "time": label = c.Format == "elapsed_total" ? "Time" : "Left"; break;
                    case "sof": label = "SOF"; if (v.StartsWith("SOF ")) v = v.Substring(4); break;
                    case "cars": label = "Cars"; break;
                    case "incidents": label = "Inc"; break;
                    case "clock": label = c.Format == "sim" ? "Sim" : "Clock"; break;
                }
                res.Add(new HeaderItem { Key = c.Key, Label = label, Value = v, Icon = HeaderBar.IconOf(c.Key), Right = right, Em = memory.Keep("header " + c.Key + c.Format, Metrics.Em(v)) });
            }
            return res;
        }
    }

    /// <summary>The header of a widget.</summary>
    public sealed class HeaderBlock : Block
    {
        readonly IReadOnlyList<HeaderItem> items;
        public HeaderBlock(IReadOnlyList<HeaderItem> items) { this.items = items; Grow = 0.6f; }

        public override float NeedWidth(Metrics m) { return HeaderRow.Need(m, items) + 2 * m.Pad; }
        public override float NeedHeight(Metrics m) { return m.Header; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            HeaderRow.Draw(p, x + p.M.Pad, y, w - 2 * p.M.Pad, h, items);
            p.Rect(x, y + h - 1, w, 1, p.S.Line);
        }
    }

    /// <summary>The header of a class: its mark and name in the class colour, and what the class did.</summary>
    public sealed class ClassHeadBlock : Block
    {
        const float NameSize = 0.95f, MarkWidth = 0.28f, MarkGap = 0.5f, ChipPad = 0.4f;
        readonly string name;
        readonly uint color;
        readonly int rank;
        readonly IReadOnlyList<HeaderItem> items;

        public ClassHeadBlock(string name, uint color, int rank, IReadOnlyList<HeaderItem> items)
        {
            this.name = name; this.color = color; this.rank = rank; this.items = items;
            Grow = 0.6f;
        }

        static float Mark(Metrics m) { return Math.Max(3, m.Of(MarkWidth)); }
        float Chip(Metrics m) { return Mark(m) + m.Of(MarkGap) + m.Width(name, NameSize) + (m.S.ClassChip ? 2 * m.Of(ChipPad) : 0); }

        public override float NeedWidth(Metrics m) { return 2 * m.Pad + Chip(m) + (items.Count > 0 ? m.Of(m.S.ItemGap) + HeaderRow.Need(m, items, NameSize) : 0); }
        public override float NeedHeight(Metrics m) { return m.ClassHead; }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float at = x + m.Pad, chip = Chip(m), mark = Mark(m);
            if (p.S.ClassHeadBg != 0) p.Rect(x, y, w, h, p.S.ClassHeadBg); else p.Rect(x, y, w, 1, p.S.Line);
            uint ink = color;
            if (p.S.ClassChip)
            {
                var b = p.Block(at, y, chip, h, color);
                ink = Argb.ContrastText(color);
                float mh = Metrics.Round(b.H * 0.62f);
                p.ClassMark(at + m.Of(ChipPad), b.Y + Metrics.Round((b.H - mh) / 2), mark, mh, rank, ink);
                p.Text(at + m.Of(ChipPad) + mark + m.Of(MarkGap), y, m.Width(name, NameSize), h, name, ink, Align.Left, NameSize);
            }
            else
            {
                float mh = Math.Min(Metrics.Round(h * 0.68f), m.Of(1.2f));
                p.ClassMark(at, y + Metrics.Round((h - mh) / 2), mark, mh, rank, color);
                p.Text(at + mark + m.Of(MarkGap), y, m.Width(name, NameSize), h, name, color, Align.Left, NameSize);
            }
            float from = at + chip + m.Of(p.S.ItemGap);
            HeaderRow.Draw(p, from, y, x + w - m.Pad - from, h, items, NameSize);
        }
    }
}
