using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class DuelSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Duel"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Opponent", Group = "Content", Order = 1, Tooltip = "Closest: the car ahead or behind you in your class, whichever is nearer (it doesn't change for a short moment). Ahead / Behind: always the car one position ahead or behind")]
        public DuelTarget Opponent { get; set; } = DuelTarget.Closest;

        [Setting("Last laps", Group = "Columns", Min = 1, Max = DuelModule.LapsShown, Order = 1, Tooltip = "How many laps the Lap times column shows, for you and your opponent")]
        public int LastLaps { get; set; } = 3;

        /// <summary>The big values: order and on / off.</summary>
        public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            new ColumnDef("gap", "Gap", "", 0, true, Align.Left),
            new ColumnDef("gain3", "Won or lost in 3 laps", "", 0, true, Align.Left),
            new ColumnDef("gain5", "Won or lost in 5 laps", "", 0, true, Align.Left),
            new ColumnDef("catch", "Lap of the catch", "", 0, true, Align.Left),
        };

        /// <summary>The columns of the two rows: order and on / off.</summary>
        public List<ColumnConfig> Columns { get; set; } = ItemList.Complete(null, AvailableColumns);

        public static readonly IReadOnlyList<ColumnDef> AvailableColumns = new[]
        {
            new ColumnDef("pos", "Class position", "", 0, true, Align.Right),
            new ColumnDef("name", "Driver name", "", 0, true, Align.Left).WithFormats("short", ("full", "Full name"), ("short", "J. Groenewegen"), ("last", "Last name")),
            StandingsDefs.RatingColumn(),
            new ColumnDef("pit", "Pit status and flags", "", 0, true, Align.Center),
            new ColumnDef("laps", "Lap times", "", 0, true, Align.Right),
        };

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[]
                {
                    new ItemList("Content", "Order and on / off of the big values. Practice and qualifying only have the gap: the difference between your fastest laps.", AvailableValues, () => Values, v => Values = v),
                    new ItemList("Columns", "Order, on / off and format of the columns. Widths follow the content.", AvailableColumns, () => Columns, v => Columns = v),
                };
            }
        }

        public void Normalize()
        {
            Values = ItemList.Complete(Values, AvailableValues);
            Columns = ItemList.Complete(Columns, AvailableColumns);
            foreach (var c in Columns)
            {
                var def = AvailableColumns.First(d => d.Key == c.Key);
                if (!def.HasFormat(c.Format)) c.Format = def.DefaultFormat;
            }
            LastLaps = Math.Max(1, Math.Min(DuelModule.LapsShown, LastLaps));
        }

        public DuelSettings()
        {
            Title = "Duel";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            RefreshHz = 4;
            Show = ShowWhen.InCar;
            Normalize();
        }
    }

    public sealed class DuelWidget : Widget
    {
        readonly DuelSettings s;
        public DuelWidget(DuelSettings s) : base(s) { this.s = s; }

        /// <summary>One of the two; without a car the row says why.</summary>
        sealed class Row { public CarInfo Car; public bool Me; public string Text = ""; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            var st = ctx.Style;
            var duel = snap.Duel.For(s.Opponent);
            var other = duel.CarIdx < 0 ? null : snap.Cars.FirstOrDefault(c => c.CarIdx == duel.CarIdx);

            // the trend and the catch are about cars that race each other on track: not in practice and qualifying
            var cells = s.Values.Where(v => v.Enabled && (snap.IsRace || v.Key == "gap")).Select(v => Hero(v.Key, duel, snap, st)).ToList();

            var cars = new CarCells(snap, ctx.Memory);
            var table = new Table();
            table.Cell = (p, col, item, x, y, w, h, me) =>
            {
                var r = (Row)item;
                if (col.Key == "time") DrawLap(p, duel, int.Parse(col.Format), r, x, y, w, h);
                else if (r.Car != null) cars.Draw(p, col, r.Car, x, y, w, h, me);
                else if (col.IsName) p.Text(x, y, w, h, r.Text, p.S.QuietOf(me), Align.Left, 1, false);
            };
            foreach (var c in s.Columns)
            {
                if (!c.Enabled) continue;
                if (c.Key != "laps")
                {
                    var col = cars.Make(c, DuelSettings.AvailableColumns.First(d => d.Key == c.Key));
                    if (c.Key == "name")
                    {
                        var width = col.Width;
                        col.Width = m => Math.Max(width(m), m.Width("No car behind", 1, false));
                    }
                    table.Columns.Add(col);
                    continue;
                }
                // practice and qualifying: the gap is between the fastest laps, so show those
                if (!snap.IsRace) table.Columns.Add(cars.Make(new ColumnConfig { Key = "best" }, BestLap));
                for (int i = s.LastLaps - 1; i >= 0; i--)
                {
                    int lap = duel.Laps[i].Lap;
                    table.Columns.Add(new Column
                    {
                        Key = "time", Format = i.ToString(), Width = m => m.Width("8:88.8"),
                        Title = snap.IsRace ? lap > 0 ? "L" + lap : "" : i == 0 ? "Last" : "-" + i,
                    });
                }
            }

            var mine = new Row { Car = snap.Player, Me = true, Text = "-" };
            var theirs = new Row { Car = other, Text = snap.Player == null ? "-" : NoCar(duel, snap) };
            Stack Rows()
            {
                var t = new Stack();
                if (table.Columns.Count == 0) return t;
                t.Add(new TitlesBlock(table) { Grow = 0.3f });
                // as on the track: the car that is ahead is on top
                var order = duel.Ahead ? new[] { theirs, mine } : new[] { mine, theirs };
                for (int i = 0; i < 2; i++) t.Add(new RowBlock(table, order[i], i, i == 1, order[i].Me));
                return t;
            }
            Stack Plan(int columns, bool side)
            {
                var root = new Stack();
                if (side) return root.Add(new Side(new Stack().Add(new HeroBlock(cells, columns)), Rows()));
                if (cells.Count > 0) root.Add(new HeroBlock(cells, columns));
                root.Blocks.AddRange(Rows().Blocks);
                return root;
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(Math.Max(1, cells.Count), false) };
            if (cells.Count > 2) plans.Add(Plan(2, false));
            if (cells.Count > 0 && table.Columns.Count > 0)
            {
                plans.Add(Plan(cells.Count, true));
                if (cells.Count > 2) plans.Add(Plan(2, true));
            }
            return plans;
        }

        static readonly ColumnDef BestLap = new ColumnDef("best", "Best lap", "", 0, true, Align.Right).WithFormats("3", ("3", "1:35.764"));

        static string NoCar(DuelCar d, RaceSnapshot snap)
        {
            if (!snap.IsRace && snap.Player.BestLap <= 0) return "No lap time";
            return d.Ahead ? "No car ahead" : "No car behind";
        }

        static HeroCell Hero(string key, DuelCar d, RaceSnapshot snap, StyleTokens st)
        {
            switch (key)
            {
                case "gap":
                    // from a minute on without tenths; practice and qualifying: thousandths, like the lap times
                    string gap = d.LapsApart > 0 ? "+" + d.LapsApart + "L" : d.Gap == null ? "-"
                        : !snap.IsRace ? Fmt.Gap(d.Gap.Value, 3) : d.Gap < 59.95 ? Fmt.Gap(d.Gap.Value, 1) : Fmt.Gap(d.Gap.Value, 0);
                    return new HeroCell { Label = snap.IsRace ? "Gap" : "Best lap gap", Value = gap, Sample = snap.IsRace ? "88.8" : "88.888", IsKey = true, Color = gap == "-" ? st.Quiet : 0 };
                case "gain3": return Gain("Last 3 laps", d.Gain3, st);
                case "gain5": return Gain("Last 5 laps", d.Gain5, st);
                default:
                    var c = new HeroCell { Label = "Catch", Value = "-", Sample = snap.TotalLaps > 99 || snap.EstTotalLaps > 99 ? "L888" : Metrics.Em("Now") > Metrics.Em("L88") ? "Now" : "L88", Color = st.Quiet };
                    if (d.Catch == DuelCatch.TooLate) c.Value = "No";
                    else if (d.Catch != DuelCatch.Unknown)
                    {
                        c.Value = d.Catch == DuelCatch.Now ? "Now" : "L" + d.CatchLap;
                        c.Color = d.Ahead ? st.Good : st.Warn;
                    }
                    return c;
            }
        }

        /// <summary>+ is always good: seconds won on the opponent, ahead or behind.</summary>
        static HeroCell Gain(string label, double? v, StyleTokens st)
        {
            string text = v == null ? "-" : Fmt.Signed(Math.Max(-99.9, Math.Min(99.9, v.Value)));
            return new HeroCell { Label = label, Value = text, Sample = "+88.8", Color = v == null ? st.Quiet : text[0] == '+' ? st.Good : text[0] == '-' ? st.Bad : 0 };
        }

        static void DrawLap(Pen p, DuelCar d, int index, Row r, float x, float y, float w, float h)
        {
            var t = r.Me ? d.Laps[index].Mine : d.Laps[index].Theirs;
            var st = p.S;
            if (t.Pit) p.Text(x, y, w, h, "PIT", st.QuietOf(r.Me), Align.Right, 1, false);
            else if (t.Seconds <= 0) p.Text(x, y, w, h, "-", st.QuietOf(r.Me), Align.Right, 1, false);
            else p.Text(x, y, w, h, Fmt.Lap(t.Seconds), st.KeyOnly ? st.LabelOf(r.Me) : st.ValueOf(r.Me), Align.Right, 1, !st.KeyOnly);
        }
    }
}
