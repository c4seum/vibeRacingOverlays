using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>
    /// Simple Classic cells of columns and formats made after the styles, shared by Standings and Relative: so a widget
    /// that goes back to Classic keeps what it shows. Classic isn't developed further (WIDGET-STYLE.md).
    /// </summary>
    static class ClassicCells
    {
        /// <summary>The class as a symbol (1 to 4 pieces, 1 = the fastest class) or its name; false = the plain colour bar.</summary>
        public static bool Class(DisplayList dl, ColumnConfig col, CarInfo c, RaceSnapshot snap, float x, float y, float w, float h, float fs, uint color)
        {
            if (col.Format == "name") { dl.Text(x, y, w, h, c.ClassName, fs * 0.85f, color, Align.Left, true, TextFit.Shrink); return true; }
            if (col.Format != "symbol") return false;
            int n = Math.Max(1, Math.Min(4, snap.Classes.FindIndex(k => k.ClassId == c.ClassId) + 1));
            float piece = (h - 8 - 2 * (n - 1)) / n;
            for (int i = 0; i < n; i++) dl.Rect(x, y + 4 + i * (piece + 2), w, piece, color);
            return true;
        }

        const float BadgePad = 10, PartGap = 8;
        public const float RatingExtra = BadgePad + 2 * PartGap;

        static string License(string f) { return f.StartsWith("L1") ? "D4.9" : "D"; }
        static string IRating(string f) { return f.EndsWith("full") ? "8888" : "8.8k"; }
        /// <summary>Widest content of the combined license, iRating and gain column.</summary>
        public static string RatingSample(string f) { return License(f) + IRating(f) + "▲888"; }

        /// <summary>License badge, iRating and (in a race) the estimated gain in one column.</summary>
        public static void Rating(DisplayList dl, ColumnConfig col, CarInfo c, bool race, float x, float y, float w, float h, float fs, uint text, Func<uint, uint> fade)
        {
            const uint Dim = 0xFF9A9A9A, Green = 0xFF3CC850, Red = 0xFFE8433A;
            string f = col.Format ?? "L1k1";
            float lic = dl.Measure(License(f), fs * 0.85f) + BadgePad, ir = dl.Measure(IRating(f), fs) + 1;
            uint color = Fmt.LicenseColor(c.LicLetter);
            dl.Badge(x, y + 3, lic, h - 6, Fmt.License(c.LicLetter, c.LicSR, f.StartsWith("L1") ? "L1" : "L"), fs * 0.85f, fade(color), fade(Argb.ContrastText(color)), 4);
            dl.Text(x + lic + PartGap, y, ir, h, Fmt.Rating(c.IRating, f.EndsWith("full") ? "full" : "k1"), fs, text, Align.Right);
            if (!race || !c.IRatingDelta.HasValue) return;
            int d = (int)Math.Round(c.IRatingDelta.Value);
            float at = lic + ir + 2 * PartGap;
            dl.Text(x + at, y, w - at, h, (d > 0 ? "▲" : d < 0 ? "▼" : "") + Math.Abs(d), fs, d > 0 ? Green : d < 0 ? Red : Dim, Align.Left, true, TextFit.Shrink);
        }
    }
}
