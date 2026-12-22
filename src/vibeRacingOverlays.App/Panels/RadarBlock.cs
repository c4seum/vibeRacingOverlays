using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The cars alongside: a lane on the left and / or right of your own car, with a bar per car that is as long as a car
    /// and lies where it is along yours. The lanes only say left or right; how far sideways nobody knows. As a radar the
    /// cars ahead and behind are lines across the full width, because iRacing doesn't say on which side they are.
    /// </summary>
    public sealed class RadarBlock : Block
    {
        // sizes as a ratio of the text size
        const float Lane = 2.2f, Middle = 2.6f, Own = 0.5f, Gap = 0.45f, Height = 12;

        readonly RadarInfo info;
        readonly float ahead, behind;
        readonly bool left, right, radar;

        public RadarBlock(RadarInfo info, float ahead, float behind, bool left, bool right, bool radar)
        {
            this.info = info; this.ahead = Math.Max(1, ahead); this.behind = Math.Max(1, behind);
            this.left = left; this.right = right; this.radar = radar;
        }

        bool Both { get { return left && right; } }
        static float Edge(Metrics m) { return Math.Max(4, m.Of(Gap)); }

        // a single bar is never narrower than 40 px: Edit layout has no room for its frame below that
        public override float NeedWidth(Metrics m) { return Both ? 2 * m.Of(Lane) + m.Of(Middle) + 2 * Edge(m) : Math.Max(40, m.Of(Lane) + m.Of(Own) + 3 * Edge(m)); }
        public override float NeedHeight(Metrics m) { return m.Of(Height); }

        public override void Draw(Pen p, float x, float y, float w, float h)
        {
            float edge = Edge(p.M), grow = w / NeedWidth(p.M), lane = Metrics.Round(p.M.Of(Lane) * grow);
            float top = y + edge, height = h - 2 * edge, scale = height / (ahead + behind), own = Metrics.Round(ahead * scale);
            float car = Math.Max(4, Metrics.Round(RadarModule.CarLength * scale));

            if (radar)
                foreach (var c in info.Cars)
                    if (c.Side == 0) Across(p, x + edge, top, w - 2 * edge, height, own - c.Metres * scale, car, c.Metres);

            if (Both)
            {
                float mid = w - 2 * edge - 2 * lane, body = Math.Max(3, Metrics.Round(Math.Min(mid * 0.5f, Math.Max(car * 0.45f, p.M.Of(Own)))));
                OwnCar(p, x + Metrics.Round((w - body) / 2), top, body, height, own, car);
                Side(p, x + edge, top, lane, height, -1, info.Left, scale, own, car);
                Side(p, x + w - edge - lane, top, lane, height, 1, info.Right, scale, own, car);
                return;
            }
            // one side: your own car is a thin bar on the side where it is
            float me = Math.Max(3, Metrics.Round(p.M.Of(Own) * grow)), bar = w - me - 3 * edge;
            OwnCar(p, left ? x + w - edge - me : x + edge, top, me, height, own, car);
            Side(p, left ? x + edge : x + 2 * edge + me, top, bar, height, left ? -1 : 1, left ? info.Left : info.Right, scale, own, car);
        }

        static void OwnCar(Pen p, float x, float top, float w, float height, float own, float car)
        {
            Clipped(p, x, top, w, height, own, car, p.S.Label);
        }

        /// <summary>A bar of a car's length around a place in the lane; what is outside the lane falls off. Returns false when nothing is left.</summary>
        static bool Clipped(Pen p, float x, float top, float w, float height, float at, float car, uint color)
        {
            float a = Math.Max(0, Metrics.Round(at - car / 2)), b = Math.Min(height, Metrics.Round(at - car / 2) + car);
            if (b - a < 1) return false;
            p.Rect(x, top + a, w, b - a, color, Math.Min(p.S.BlockRadius * p.M.Px, (b - a) / 2));
            return true;
        }

        void Side(Pen p, float x, float top, float w, float height, int side, int count, float scale, float own, float car)
        {
            var st = p.S;
            float radius = st.BlockRadius * p.M.Px;
            // the radar has no empty lanes: it is about where the cars are
            if (!radar || count > 0) p.Rect(x, top, w, height, st.KeyBg != 0 ? st.KeyBg : st.Soft, radius);
            if (count == 0) return;

            int placed = 0;
            foreach (var c in info.Cars) if (c.Side == side) placed++;
            if (placed < count)
            {
                // a car is there, but not known where: the whole lane, with a frame so it reads without colour
                float line = Math.Max(2, Metrics.Round(2 * p.M.Px));
                p.Rect(x, top, w, height, Argb.WithAlpha(st.Warn, 0.3), radius);
                p.Rect(x, top, w, line, st.Warn);
                p.Rect(x, top + height - line, w, line, st.Warn);
                p.Rect(x, top, line, height, st.Warn);
                p.Rect(x + w - line, top, line, height, st.Warn);
            }
            float inset = st.StateBlock ? 0 : Metrics.Round(w * 0.22f), cut = Math.Max(2, Metrics.Round(2 * p.M.Px));
            foreach (var c in info.Cars)
            {
                if (c.Side != side) continue;
                // more than half a car next to you = red; the bar itself lies further along yours then
                uint color = Math.Abs(c.Metres) <= RadarModule.CarLength / 2 ? st.Bad : st.Warn;
                float at = own - c.Metres * scale;
                if (!Clipped(p, x + inset, top, w - 2 * inset, height, at, car, color)) continue;
                // the nose: two cars that overlap still show as two
                float nose = Metrics.Round(at - car / 2);
                if (nose > 0 && nose < height - cut) p.Rect(x + inset, top + nose, w - 2 * inset, cut, st.OnBlock);
            }
            if (count > 1)
            {
                float bh = Math.Min(p.M.Of(st.BlockHeight), height);
                p.Rect(x, top + height - bh, w, bh, st.Value, radius);
                p.Text(x + 1, top + height - bh, w - 2, bh, count.ToString(), st.OnBlock, Align.Center);
            }
        }

        /// <summary>A car ahead or behind: a quiet surface over the full width with a line at the end nearest to you.</summary>
        static void Across(Pen p, float x, float top, float w, float height, float at, float car, float metres)
        {
            if (!Clipped(p, x, top, w, height, at, car, p.S.Line)) return;
            float line = Math.Max(2, Metrics.Round(2 * p.M.Px)), edge = Metrics.Round(at - car / 2) + (metres > 0 ? car - line : 0);
            if (edge >= 0 && edge + line <= height) p.Rect(x, top + edge, w, line, p.S.Quiet);
        }
    }
}
