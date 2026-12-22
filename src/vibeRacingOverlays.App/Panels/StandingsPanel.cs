using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>The Standings in the styles Klasse and Focus. The rules of what shows are those of the Classic Draw.</summary>
    public sealed partial class StandingsWidget
    {
        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            pr = s.For(snap.IsRace);
            bool multi = snap.Classes.Count > 1, alone = HidesOthers(snap);
            var root = new Stack();
            if (pr.ShowHeader)
            {
                var items = HeaderRow.From(pr.Header, snap, "Standings", ctx.Memory);
                if (items.Count > 0) root.Add(new HeaderBlock(items));
            }

            var leaders = new HashSet<CarInfo>();
            var cells = new CarCells(snap, ctx.Memory)
            {
                IsLeader = c => leaders.Contains(c),
                // hide others: position, gap and interval say how you compare to the others, so they stay empty too
                Hidden = k => alone && (k == "pos" || k == "gap" || k == "int"),
            };
            var table = new Table { Cell = cells.Draw };
            foreach (var c in pr.Columns)
            {
                if (!c.Enabled || !multi && c.Key == "classbar" || !Shows(c, snap)) continue;
                var col = cells.Make(c, pr.AvailableColumns.First(d => d.Key == c.Key));
                if (col != null) table.Columns.Add(col);
            }
            if (pr.ShowColumnTitles) root.Add(new TitlesBlock(table));
            // while the others are hidden their rows keep counting, so your row keeps its size
            if (alone) root.Add(new RowBlock(table, snap.Player, 0, true, true));

            if (multi)
            {
                var classes = snap.Classes.ToList();
                if (pr.PlayerClassFirst && snap.PlayerClass != null && classes.Remove(snap.PlayerClass)) classes.Insert(0, snap.PlayerClass);
                foreach (var cs in classes)
                {
                    bool mine = cs == snap.PlayerClass;
                    int rows = mine ? pr.MyClassRows : pr.OtherClassRows;
                    if (rows <= 0 || cs.Cars.Count == 0) continue;
                    if (pr.ShowClassHeaders) root.Add(new ClassHeadBlock(cs.Name, Argb.FromRgb(cs.Color), snap.Classes.IndexOf(cs) + 1, ClassItems(cs, ctx.Memory)) { Absent = alone });
                    else if (root.Blocks.Any(b => b is RowBlock)) root.Add(new SeparatorBlock { Absent = alone });
                    leaders.Add(cs.Cars[0]);
                    AddRows(root, table, snap, cs.Cars, rows, mine ? Math.Max(0, Math.Min(pr.MyClassTopRows, rows - 1)) : rows, alone);
                }
            }
            else
            {
                var field = snap.PlayerClass != null ? snap.PlayerClass.Cars : snap.Cars;
                int total = Math.Max(1, pr.Rows);
                if (field.Count > 0) leaders.Add(field[0]);
                AddRows(root, table, snap, field, total, Math.Max(0, Math.Min(pr.TopRows, total)), alone);
            }
            // one of the rows that keep counting is your own, drawn above
            if (alone) { int k = root.Blocks.FindLastIndex(b => b is RowBlock && b.Absent); if (k >= 0) root.Blocks.RemoveAt(k); }
            return new[] { root };
        }

        IReadOnlyList<HeaderItem> ClassItems(ClassStandings cs, WidthMemory memory)
        {
            var items = new List<HeaderItem>();
            void Add(string label, string value) { items.Add(new HeaderItem { Label = label, Value = value, Right = true, Em = memory.Keep("class " + label, Metrics.Em(value)) }); }
            var sof = pr.HeaderItem("sof");
            if (cs.BestLap > 0) Add("Best", Fmt.Lap(cs.BestLap, Dec(pr.Column("best"), 3)));
            if (cs.Sof > 0) Add("SOF", Fmt.Rating(cs.Sof, sof != null ? sof.Format : "full"));
            Add("Cars", cs.Cars.Count(c => c.InWorld) + "/" + cs.Cars.Count);
            return items;
        }

        /// <summary>The leaders, then a window around you. The chosen number of rows counts for the size, also with fewer cars.</summary>
        static void AddRows(Stack root, Table table, RaceSnapshot snap, List<CarInfo> field, int total, int top, bool absent)
        {
            int start = top;
            bool more = field.Count > total;
            if (more)
            {
                int bottom = total - top, pi = snap.Player != null ? field.IndexOf(snap.Player) : -1;
                start = Math.Max(top, Math.Min(pi < 0 ? top : pi - bottom / 2, field.Count - bottom));
            }
            // the line keeps its place while you are among the leaders: the height stays the same
            bool split = more && top > 0 && top < total;
            for (int r = 0; r < total; r++)
            {
                int i = r < top || !more ? r : start + r - top;
                if (split && r == top) root.Add(new SeparatorBlock { Absent = absent });
                var car = i < field.Count ? field[i] : null;
                root.Add(new RowBlock(table, car, r, r == total - 1 || r == field.Count - 1 || split && r == top - 1, car != null && car.IsPlayer) { Absent = absent || car == null });
            }
        }
    }
}
