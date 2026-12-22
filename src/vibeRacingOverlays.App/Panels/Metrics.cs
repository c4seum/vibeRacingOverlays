using vibeRacingOverlays.App.Rendering;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// A style at one text size: all distances in whole screen pixels. kx / ky (1..0) make them tighter; only used
    /// between the smallest text and the smallest window.
    /// </summary>
    public sealed class Metrics
    {
        public readonly StyleTokens S;
        /// <summary>Text size in screen pixels.</summary>
        public readonly float T;
        /// <summary>Windows scale (1 = 100 %): the limits in the style count at 100 %.</summary>
        public readonly float Px;
        public readonly int Row, Header, Titles, ClassHead, Separator, Pad, Gap;
        /// <summary>0..1: how loose the distances are (compares layouts with the same text size).</summary>
        public readonly float Loose;

        public Metrics(StyleTokens s, float t, float px, float kx = 1, float ky = 1)
        {
            S = s; T = t; Px = px; Loose = kx + ky;
            float tall = 0.84f + 0.16f * ky;
            Row = Round(t * s.RowHeight * tall);
            Header = Round(t * s.HeaderHeight * tall);
            Titles = Round(t * s.TitlesHeight * tall);
            ClassHead = Round(t * s.ClassHeadHeight * tall);
            Separator = Math.Max(3, Round(t * s.Separator));
            Pad = Round(t * s.Pad * (0.7f + 0.3f * kx));
            Gap = Round(t * s.ColumnGap * (0.6f + 0.4f * kx));
        }

        public static int Round(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }

        /// <summary>Pixels for a ratio of the text size.</summary>
        public int Of(float ratio) { return Round(T * ratio); }

        /// <summary>Text size for a ratio: small texts stop at the smallest label size.</summary>
        public float Size(float ratio) { return ratio >= 1 ? T * ratio : Math.Max(Math.Min(T, StyleTokens.MinLabel * Px), T * ratio); }

        /// <summary>Width of a text at a ratio of the text size, with a pixel of slack so it never gets cut off.</summary>
        public float Width(string text, float ratio = 1, bool bold = true) { return string.IsNullOrEmpty(text) ? 0 : Em(text, bold) * Size(ratio) + 1; }

        /// <summary>Width of a text at size 1: text widths grow evenly with the size, so one measurement serves every size.</summary>
        public static float Em(string text, bool bold = true) { return TextMeasure.Measure(text, 100, bold) / 100; }

        /// <summary>The widest of samples separated by "|", at size 1.</summary>
        public static float EmOf(string samples, bool bold = true)
        {
            if (samples.IndexOf('|') < 0) return Em(samples, bold);
            float w = 0;
            foreach (var s in samples.Split('|')) w = Math.Max(w, Em(s, bold));
            return w;
        }
    }

    /// <summary>
    /// Widths that only grow during a session: a clock going from 10:00 to 9:59 or a driver leaving must not make the
    /// widget jump. Starts over with another track, session or font.
    /// </summary>
    public sealed class WidthMemory
    {
        readonly Dictionary<string, float> widest = new Dictionary<string, float>();
        string session;

        public void Begin(string session)
        {
            if (session == this.session) return;
            this.session = session;
            widest.Clear();
        }

        public float Keep(string key, float width)
        {
            float w;
            if (widest.TryGetValue(key, out w) && w >= width) return w;
            widest[key] = width;
            return width;
        }
    }
}
