using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>A car on the line of <see cref="PitRejoinLineBlock"/>: seconds from you (+ = ahead) in its class colour.</summary>
    public struct RejoinMark
    {
        public double Gap;
        public uint Color;
        public int Rank;
    }

    /// <summary>The nearest car on one side: number, gap and how many laps it is away from yours.</summary>
    public sealed class RejoinSide
    {
        public string Number = "-", Gap = "", Laps = "";
        /// <summary>0 = nobody there.</summary>
        public uint Color;
        public int Rank;
        public uint LapsColor;
        public bool Close;
    }

    /// <summary>
    /// The track at the pit exit as a line, you in the middle: who is behind (left) and ahead (right), with the zone that
    /// has to be free around you. The text above it names the nearest car on both sides.
    /// </summary>
    public sealed class PitRejoinLineBlock : Block
    {
        const float LabelGap = 0.35f, Between = 1.2f, MarkWidth = 0.28f, Names = 1.55f, Line = 1.45f;
        const string NumberSample = "#888", LapsSample = "+8L", BehindLabel = "Behind", AheadLabel = "Ahead";
        /// <summary>Widest gap: ">60 s", never cut off by a car far away.</summary>
        const string GapSample = ">88 s|8.8 s";

        public RejoinSide Behind = new RejoinSide(), Ahead = new RejoinSide();
        public IReadOnlyList<RejoinMark> Marks = new RejoinMark[0];
        /// <summary>Seconds from the middle to the end of the line, and the part of them that has to be free.</summary>
        public double Range = 10, Free = 3;
        /// <summary>Colour of the zone: that of the verdict.</summary>
        public uint Zone;

        public PitRejoinLineBlock() { Grow = 1.3f; }

        static float Mark(Metrics m) { return Math.Max(3, m.Of(MarkWidth)); }
        static float GapWidth(Metrics m) { return Metrics.EmOf(GapSample) * m.T + 1; }

        static float SideWidth(Metrics m, string label)
        {
            float g = m.Of(LabelGap);
            return m.Width(label, m.S.LabelSize, false) + g + Mark(m) + g + m.Width(NumberSample) + g + GapWidth(m) + g + m.Width(LapsSample, m.S.SmallSize);
        }

        public override float NeedWidth(Metrics m) { return 2 * m.Pad + SideWidth(m, BehindLabel) + SideWidth(m, AheadLabel) + m.Of(Between); }
        public override float NeedHeight(Metrics m) { return m.Of(Names) + m.Of(Line); }

        void Side(Pen p, RejoinSide s, string label, float x, float y, float w, float h, bool right)
        {
            var m = p.M;
            float g = m.Of(LabelGap), at = right ? x + w : x, mark = Mark(m);
            // the right side is the mirror of the left: the label at the edge, the gap towards the middle
            float Take(float width) { if (right) { at -= width; float r = at; at -= g; return r; } float l = at; at += width + g; return l; }
            var align = right ? Align.Right : Align.Left;
            float lw = m.Width(label, p.S.LabelSize, false);
            p.Text(Take(lw), y, lw, h, label, p.S.Label, align, p.S.LabelSize, false);
            float mx = Take(mark), mh = Math.Min(Metrics.Round(h * 0.68f), m.Of(1.1f));
            if (s.Color != 0) p.ClassMark(mx, y + Metrics.Round((h - mh) / 2), mark, mh, s.Rank, s.Color);
            float nw = m.Width(NumberSample);
            p.Text(Take(nw), y, nw, h, s.Number, s.Color == 0 ? p.S.Quiet : p.S.KeyOnly ? p.S.Label : p.S.Value, align, 1, !p.S.KeyOnly);
            float gw = GapWidth(m);
            p.Text(Take(gw), y, gw, h, s.Gap, s.Close ? p.S.Warn : p.S.Value, align);
            float tw = m.Width(LapsSample, p.S.SmallSize);
            p.Text(Take(tw), y, tw, h, s.Laps, s.LapsColor, align, p.S.SmallSize);
        }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            var m = p.M;
            float names = Metrics.Round(h * Names / (Names + Line)), pad = m.Pad, half = Metrics.Round((w - 2 * pad) / 2);
            float lx = x + pad, lw = SideWidth(m, BehindLabel), rw = SideWidth(m, AheadLabel);
            Side(p, Behind, BehindLabel, lx, y, lw, names, false);
            Side(p, Ahead, AheadLabel, x + w - pad - rw, y, rw, names, true);

            float full = w - 2 * pad, mid = lx + half, top = y + names, room = h - names;
            float thick = Math.Max(3, m.Of(0.22f)), tall = Math.Min(room - 4, m.Of(0.95f)), cy = top + Metrics.Round((room - tall) / 2) - m.Of(0.12f);
            float ty = cy + Metrics.Round((tall - thick) / 2), mark = Mark(m);
            p.Rect(lx, ty, full, thick, p.S.Line, thick / 2);
            float zone = Metrics.Round(half * Math.Min(1, Free / Range));
            p.Rect(mid - zone, ty, 2 * zone, thick, Zone != 0 ? Argb.WithAlpha(Zone, 0.75) : p.S.Line);
            foreach (var c in Marks)
            {
                float cx = mid + Metrics.Round((half - mark / 2) * c.Gap / Range) - Metrics.Round(mark / 2);
                cx = Math.Max(lx, Math.Min(lx + full - mark, cx));
                p.ClassMark(cx, cy, mark, tall, c.Rank, c.Color);
            }
            // you: wider and higher than every other car, so the shape says it too
            float me = Math.Max(5, m.Of(0.5f)), up = Math.Min(m.Of(0.15f), cy - top);
            p.Rect(mid - Metrics.Round(me / 2), cy - up, me, tall + 2 * up, p.S.Value, p.S.BlockRadius * m.Px);
        }
    }
}
