using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public enum CornerSpeedUnit { [Description("km/h")] Kmh, [Description("mph")] Mph }

    public sealed class CornerSpeedSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Corner speed"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Speed unit", Group = "Content", Order = 1, Tooltip = "The unit of all speeds and differences in this widget")]
        public CornerSpeedUnit Unit { get; set; } = CornerSpeedUnit.Kmh;

        [Setting("Show corner list", Group = "Rows", Order = 1, Tooltip = "A list of the corners you drove, the last one at the top")]
        public bool ShowList { get; set; } = false;
        [Setting("Corners in the list", Group = "Rows", Min = 2, Max = 30, Order = 2, Tooltip = "How many of the last corners the list shows")]
        public int ListRows { get; set; } = 6;

        /// <summary>The big values of the last corner: order and on / off.</summary>
        public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);
        /// <summary>The columns of the list: order and on / off.</summary>
        public List<ColumnConfig> ListColumns { get; set; } = ItemList.Complete(null, AvailableColumns);

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            new ColumnDef("corner", "Corner number", "", 0, true, Align.Left),
            new ColumnDef("low", "Lowest speed", "", 0, true, Align.Left),
            new ColumnDef("lowdiff", "Lowest speed, difference with your best lap", "", 0, true, Align.Left),
            new ColumnDef("brake", "Speed at braking", "", 0, true, Align.Left),
            new ColumnDef("brakediff", "Speed at braking, difference with your best lap", "", 0, true, Align.Left),
        };

        public static readonly IReadOnlyList<ColumnDef> AvailableColumns = new[]
        {
            new ColumnDef("low", "Lowest speed", "", 0, true, Align.Right),
            new ColumnDef("lowdiff", "Lowest speed, difference with your best lap", "", 0, true, Align.Right),
            new ColumnDef("brake", "Speed at braking", "", 0, true, Align.Right),
            new ColumnDef("brakediff", "Speed at braking, difference with your best lap", "", 0, true, Align.Right),
        };

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[]
                {
                    new ItemList("Content", "Order and on / off of the big values of the last corner.", AvailableValues, () => Values, v => Values = v),
                    new ItemList("Columns", "Order and on / off of the columns of the corner list. Widths follow the content.", AvailableColumns, () => ListColumns, v => ListColumns = v),
                };
            }
        }

        public void Normalize()
        {
            Values = ItemList.Complete(Values, AvailableValues);
            ListColumns = ItemList.Complete(ListColumns, AvailableColumns);
        }

        public CornerSpeedSettings()
        {
            Title = "Corner speed";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            RefreshHz = 4;   // something changes once per corner
            Show = ShowWhen.InCar;
        }
    }

    /// <summary>The last corner: lowest speed and speed at braking, against the best lap; and a list of the corners before it.</summary>
    public sealed class CornerSpeedWidget : Widget
    {
        const string SpeedSample = "888", DiffSample = "-188";
        readonly CornerSpeedSettings s;
        public CornerSpeedWidget(CornerSpeedSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var info = ctx.Snap.CornerSpeed;
            var st = ctx.Style;
            if (!info.Learned) ctx.Flash = "Drive one clean lap";
            else if (info.CornerCount == 0) ctx.Flash = "No corners found";

            var last = info.Recent.Length > 0 ? info.Recent[0] : new CornerPass();
            var cells = s.Values.Where(v => v.Enabled).Select(v => Hero(v.Key, last, st)).ToList();
            if (ctx.Flash != null) foreach (var c in cells) c.Value = "";   // the message lies partly over them
            var rows = s.ShowList || cells.Count == 0 ? Rows(info) : new List<Block>();

            Stack Plan(int columns, bool side)
            {
                var root = new Stack();
                var hero = new HeroBlock(cells, columns);
                if (side)
                {
                    var list = new Stack();
                    list.Blocks.AddRange(rows);
                    return root.Add(new Side(new Stack().Add(hero), list));
                }
                if (cells.Count > 0) root.Add(hero);
                root.Blocks.AddRange(rows);
                return root;
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(Math.Max(1, cells.Count), false) };
            if (cells.Count > 2) plans.Add(Plan(2, false));
            if (cells.Count > 1) plans.Add(Plan(1, false));
            if (cells.Count > 0 && rows.Count > 0)
            {
                plans.Add(Plan(1, true));
                if (cells.Count > 2) plans.Add(Plan(2, true));
            }
            return plans;
        }

        List<Block> Rows(CornerSpeedInfo info)
        {
            var table = new Table { Cell = DrawCell };
            table.Columns.Add(new Column { Key = "corner", Title = "Corner", Align = Align.Right, Width = m => m.Width("88") });
            foreach (var c in s.ListColumns)
            {
                if (!c.Enabled) continue;
                bool diff = c.Key == "lowdiff" || c.Key == "brakediff", key = c.Key == "lowdiff";
                string sample = diff ? DiffSample : SpeedSample;
                table.Columns.Add(new Column { Key = c.Key, Title = Name(c.Key), IsKey = key, Width = m => m.Width(sample, key ? m.S.KeySize : 1) });
            }
            var res = new List<Block> { new TitlesBlock(table) { Grow = 0.3f } };
            int count = Math.Max(2, Math.Min(30, s.ListRows));
            // corners that aren't driven yet keep their row
            for (int i = 0; i < count; i++) res.Add(new RowBlock(table, i < info.Recent.Length ? info.Recent[i] : null, i, i == count - 1));
            return res;
        }

        static string Name(string key)
        {
            switch (key)
            {
                case "corner": return "Corner";
                case "low": return "Lowest";
                case "lowdiff": return "Lowest +/-";
                case "brake": return "Braking";
                default: return "Braking +/-";
            }
        }

        HeroCell Hero(string key, CornerPass c, StyleTokens st)
        {
            var v = Value(key, c, st);
            bool diff = key == "lowdiff" || key == "brakediff";
            return new HeroCell { Label = Name(key), Value = v.Text, Color = v.Color, Sample = key == "corner" ? "88" : diff ? DiffSample : SpeedSample, IsKey = key == "lowdiff" };
        }

        void DrawCell(Pen p, Column col, object item, float x, float y, float w, float h, bool me)
        {
            var st = p.S;
            var v = Value(col.Key, (CornerPass)item, st);
            uint color = v.Color != 0 ? v.Color : col.Key == "corner" || st.KeyOnly ? st.Label : st.Value;
            p.Text(x, y, w, h, v.Text, color, Align.Right, col.IsKey ? st.KeySize : 1, col.IsKey || !st.KeyOnly && col.Key != "corner");
        }

        /// <summary>A value as text; colour 0 = the style's own.</summary>
        (string Text, uint Color) Value(string key, CornerPass c, StyleTokens st)
        {
            switch (key)
            {
                case "corner": return c.Number > 0 ? (c.Number.ToString(), 0) : ("-", st.Quiet);
                case "low": return Speed(c.Min, st);
                case "brake": return Speed(c.Brake, st);
                case "lowdiff": return Diff(c.Min, c.BestMin, st);
                default: return Diff(c.Brake, c.BestBrake, st);
            }
        }

        int Shown(float speed) { return Metrics.Round(speed * (s.Unit == CornerSpeedUnit.Mph ? 2.236936 : 3.6)); }

        (string Text, uint Color) Speed(float v, StyleTokens st) { return float.IsNaN(v) ? ("-", st.Quiet) : (Shown(v).ToString(), 0); }

        /// <summary>Of the rounded speeds, so it is always the difference of what you read. Faster = green and +.</summary>
        (string Text, uint Color) Diff(float v, float best, StyleTokens st)
        {
            if (float.IsNaN(v) || float.IsNaN(best)) return ("-", st.Quiet);
            int d = Shown(v) - Shown(best);
            return d > 0 ? ("+" + d, st.Good) : d < 0 ? (d.ToString(), st.Bad) : ("0", st.Quiet);
        }
    }
}
