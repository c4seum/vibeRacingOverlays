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
    }
}
