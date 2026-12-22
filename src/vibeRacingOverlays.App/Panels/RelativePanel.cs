using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>The Relative in the styles Klasse and Focus.</summary>
    public sealed partial class RelativeWidget
    {
        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            var root = new Stack();
            if (s.ShowHeader)
            {
                var items = HeaderRow.From(s.Header, snap, "Relative", ctx.Memory);
                if (items.Count > 0) root.Add(new HeaderBlock(items));
            }
            var cells = new CarCells(snap, ctx.Memory) { Relative = true, FadePits = s.PitRows == PitRowStyle.DimRow };
            var table = new Table { Cell = cells.Draw };
            foreach (var c in s.Columns)
            {
                if (!s.Shows(c, snap.IsRace ? SessionKind.Race : SessionKind.PracticeQualify) || snap.Classes.Count <= 1 && c.Key == "classbar") continue;
                var col = cells.Make(c, RelativeSettings.Defs.First(d => d.Key == c.Key));
                if (col != null) table.Columns.Add(col);
            }
            // places, not cars: without a car its row stays empty, so your own row never moves
            var list = snap.Relative;
            int pi = snap.Player != null ? list.IndexOf(snap.Player) : -1, rows = s.CarsAhead + 1 + s.CarsBehind;
            for (int r = 0; r < rows; r++)
            {
                int i = pi - s.CarsAhead + r;
                var car = pi >= 0 && i >= 0 && i < list.Count ? list[i] : null;
                root.Add(new RowBlock(table, car, r, r == rows - 1, car != null && car.IsPlayer));
            }
            return new[] { root };
        }
    }
}
