using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>What a widget needs to say what it shows (see Widget.Plans).</summary>
    public sealed class PanelContext
    {
        public StyleTokens Style;
        public RaceSnapshot Snap;
        public WidthMemory Memory;
        /// <summary>A short message over the top of the widget (hotkey confirmations); null = none.</summary>
        public string Flash;
    }

    /// <summary>The size a panel was drawn at, in screen pixels.</summary>
    public sealed class PanelSize
    {
        /// <summary>The box the content fills. The drawing can be lower: Standings with fewer cars than rows.</summary>
        public int Width, Height;
        /// <summary>The smallest box for the chosen content; Own size: the smallest width at this height and the smallest height at this width.</summary>
        public int MinWidth, MinHeight;
        public float TextSize;
    }

    /// <summary>
    /// Sizes and draws a widget in the new styles. The content decides: Fit = the size it needs at the chosen text size,
    /// Own = the biggest text that fits the chosen box, with what is left over shared between columns and rows. Below the
    /// smallest text the distances get tighter; a box smaller than that grows. Nothing is ever left out.
    /// </summary>
    public static class PanelLayout
    {
        sealed class Fitted { public Stack Plan; public Metrics M; public float W, H, Over; }

        public static PanelSize Draw(DisplayList dl, WidgetSettings ws, PanelContext ctx, IReadOnlyList<Stack> plans, float px)
        {
            var s = ctx.Style;
            float min = Smallest(px);
            float text = Math.Max(min, Math.Min(StyleTokens.MaxText * px, (float)ws.TextSize));
            Fitted f;
            var tight = new Metrics(s, min, px, 0, 0);
            var needs = plans.Select(p => (W: p.NeedWidth(tight), H: p.NeedHeight(tight))).OrderBy(x => x.W * x.H).ToList();
            var smallest = needs[0];
            if (ws.SizeMode == SizeMode.Own && ws.Width > 0 && ws.Height > 0)
            {
                // a box is big enough when one arrangement fits it (a flat row or a narrow column); if none does, the one that needs the least extra
                var near = needs.OrderBy(n => Math.Max(0, n.W - ws.Width) + Math.Max(0, n.H - ws.Height)).First();
                float w = Math.Max(ws.Width, near.W), h = Math.Max(ws.Height, near.H);
                f = Fit(plans, s, px, w, h);
                // how narrow it can get at this height, and how low at this width
                smallest = (needs.Where(n => n.H <= h).Min(n => n.W), needs.Where(n => n.W <= w).Min(n => n.H));
            }
            else
            {
                var m = new Metrics(s, text, px);
                f = new Fitted { Plan = plans[0], M = m, W = plans[0].NeedWidth(m), H = plans[0].NeedHeight(m) };
            }

            uint bg = Argb.WithAlpha(s.Bg, ws.BackgroundOpacity);
            dl.CapCenter = true;
            dl.Rect(0, 0, f.W, f.H, bg);
            var pen = new Pen(dl, f.M);
            float used = f.Plan.DrawIn(pen, 0, 0, f.W, f.H);
            if (f.H - used <= f.M.Separator + 2) used = f.H;   // a separator that isn't there doesn't make the panel shorter
            if ((bg >> 24) != 0) dl.Ops[0] = dl.Ops[0] with { H = used };
            if (ctx.Flash != null)
            {
                int h = Math.Min(f.M.Header, (int)used);
                dl.Rect(0, 0, f.W, h, Argb.FromRgb(s.Bg));
                dl.Rect(0, h - 1, f.W, 1, s.Line);
                pen.Text(f.M.Pad, 0, f.W - 2 * f.M.Pad, h, ctx.Flash, s.Warn);
            }
            dl.Width = f.W;
            dl.Height = used;
            dl.RoundCorners(s.Radius * px);

            return new PanelSize { Width = (int)f.W, Height = (int)f.H, MinWidth = (int)smallest.W, MinHeight = (int)smallest.H, TextSize = f.M.T };
        }

        /// <summary>The smallest text on this Windows scale, in the steps of a tenth of a pixel the search uses.</summary>
        static float Smallest(float px) { return (float)Math.Ceiling(Math.Round(StyleTokens.MinText * px * 10, 2)) / 10; }

        static bool Fits(Stack p, Metrics m, float w, float h) { return p.NeedWidth(m) <= w && p.NeedHeight(m) <= h; }

        static Fitted Fit(IReadOnlyList<Stack> plans, StyleTokens s, float px, float w, float h)
        {
            Fitted best = null;
            foreach (var p in plans)
            {
                var f = Fit(p, s, px, w, h);
                if (best == null || f.Over < best.Over - 0.5f
                    || Math.Abs(f.Over - best.Over) <= 0.5f && (f.M.T > best.M.T + 0.05f || Math.Abs(f.M.T - best.M.T) <= 0.05f && f.M.Loose > best.M.Loose + 0.01f)) best = f;
            }
            return best;
        }

        static Fitted Fit(Stack p, StyleTokens s, float px, float w, float h)
        {
            // steps of a tenth of a pixel
            int lo = Metrics.Round(Smallest(px) * 10), hi = (int)(StyleTokens.MaxText * px * 10);
            if (Fits(p, new Metrics(s, lo / 10f, px), w, h))
            {
                while (hi - lo > 1) { int mid = (lo + hi) / 2; if (Fits(p, new Metrics(s, mid / 10f, px), w, h)) lo = mid; else hi = mid; }
                return new Fitted { Plan = p, M = new Metrics(s, lo / 10f, px), W = w, H = h };
            }
            // smaller than that: the smallest text with tighter distances, as loose as the box allows in each direction
            float t = lo / 10f, kx = 0, ky = 0;
            for (int i = 20; i > 0 && kx == 0; i--) if (p.NeedWidth(new Metrics(s, t, px, i / 20f, 0)) <= w) kx = i / 20f;
            for (int i = 20; i > 0 && ky == 0; i--) if (p.NeedHeight(new Metrics(s, t, px, kx, i / 20f)) <= h) ky = i / 20f;
            var m = new Metrics(s, t, px, kx, ky);
            float nw = Math.Max(w, p.NeedWidth(m)), nh = Math.Max(h, p.NeedHeight(m));
            return new Fitted { Plan = p, M = m, W = nw, H = nh, Over = nw - w + nh - h };
        }
    }
}
