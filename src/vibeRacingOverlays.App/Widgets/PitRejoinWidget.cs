using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class PitRejoinSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Pit rejoin"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Clear from (s)", Group = "Content", Min = 1, Max = 15, Step = 0.5, Order = 1, Tooltip = "Clear: the nearest car at the pit exit, ahead or behind and of any class, is at least this many seconds away. Tight: at least half of it. Traffic: closer than that. The coloured part of the line shows this distance")]
        public double FreeGap { get; set; } = 3;

        [Setting("Track line", Group = "Content", Order = 2, Tooltip = "The track at the pit exit with you in the middle: cars behind you on the left, cars ahead on the right, and the nearest car on both sides with its gap and the laps between you (+1L = a lap ahead)")]
        public bool ShowLine { get; set; } = true;

        [Setting("Pit loss row", Group = "Content", Order = 3, Tooltip = "What the forecast counts with: the time the pit lane costs (your own value, or measured on this track) and the time you stand still")]
        public bool ShowLoss { get; set; } = true;

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            new ColumnDef("verdict", "Clear / tight / traffic", "", 0, true, Align.Left),
            new ColumnDef("now", "Position now", "", 0, true, Align.Left),
            new ColumnDef("after", "Position after the stop", "", 0, true, Align.Left),
            new ColumnDef("loss", "Time lost", "", 0, true, Align.Left),
        };

        /// <summary>The big values: order and on / off.</summary>
        public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);

        // ---- what a stop costs

        [Setting("Pit lane loss (s)", Group = "Estimates", Min = 5, Max = 120, Step = 0.5, Order = 1, Tooltip = "Time the pit lane costs against driving past it, braking and getting up to speed included, without the time you stand still. Used until a stop is measured on this track")]
        public double LaneLoss { get; set; } = 25;

        [Setting("Use the measured loss", Group = "Estimates", Order = 2, Tooltip = "Your own stops are measured and kept per track and car (the middle one of the last five counts). Until you have one: three or more stops of others in your class. Stops with repairs, a tow or a caution, and drive-throughs, don't count. Off: always your own value")]
        public bool UseMeasured { get; set; } = true;

        [Setting("Refuel", Group = "Estimates", Order = 3, Tooltip = "In races: count the time to add the fuel you need to finish (the Fuel calculator's average plus 0.5 L, at most a full tank)")]
        public bool Refuel { get; set; } = true;

        [Setting("Fill rate (L/s)", Group = "Estimates", Min = 0.2, Max = 20, Step = 0.1, Order = 4, Tooltip = "Litres per second your car takes in the pits. It differs per car: divide the litres of a stop by the seconds they took")]
        public double FillRate { get; set; } = 2.5;

        [Setting("Change tires", Group = "Estimates", Order = 5, Tooltip = "Count the time for changing tires")]
        public bool Tires { get; set; } = true;

        [Setting("Tire time (s)", Group = "Estimates", Min = 1, Max = 120, Step = 0.5, Order = 6, Tooltip = "Seconds your car stands still for the tires you change")]
        public double TireTime { get; set; } = 20;

        [Setting("Tires while refuelling", Group = "Estimates", Order = 7, Tooltip = "On: tires and fuel overlap, so only the longest of the two counts. Off: one after the other, the times are added. It depends on the car and the series")]
        public bool Together { get; set; } = true;

        public void Normalize() { Values = ItemList.Complete(Values, AvailableValues); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get { return new[] { new ItemList("Content", "Order and on / off of the big values. Cars that still have to stop count where they are now.", AvailableValues, () => Values, v => Values = v) }; }
        }

        [JsonIgnore]
        public PitPlan Plan
        {
            get { return new PitPlan { LaneLoss = LaneLoss, UseMeasured = UseMeasured, Refuel = Refuel, FillRate = FillRate, Tires = Tires, TireTime = TireTime, Together = Together }; }
        }

        public PitRejoinSettings()
        {
            Title = "Pit rejoin";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            RefreshHz = 2;
            Show = ShowWhen.InCar;
        }
    }

    public sealed class PitRejoinWidget : Widget
    {
        const double Step = 0.5, FarAway = 60;
        readonly PitRejoinSettings s;
        public PitRejoinWidget(PitRejoinSettings s) : base(s) { this.s = s; }

        // the gap shown per car: a forecast is no better than half a second, and a value that goes back and forth
        // between two steps costs redraws for nothing
        Dictionary<string, double> shown = new Dictionary<string, double>();

        double Steady(RejoinCar c, Dictionary<string, double> next)
        {
            double v;
            // the number and the side: a car that changes sides starts again
            string key = (c.Gap > 0 ? "+" : "-") + c.Number;
            if (!shown.TryGetValue(key, out v) || Math.Abs(c.Gap - v) > Step * 0.7) v = Math.Round(c.Gap / Step, MidpointRounding.AwayFromZero) * Step;
            next[key] = v;
            return v;
        }

        static string Gap(double v)
        {
            v = Math.Abs(v);
            return v > FarAway ? ">" + Fmt.Num(FarAway, "0") + " s" : Fmt.Num(v, v < 9.75 ? "0.0" : "0") + " s";
        }

        RejoinSide Side(RejoinCar c, double gap, StyleTokens st)
        {
            if (c == null) return new RejoinSide();
            int laps = Math.Max(-9, Math.Min(9, c.Laps));
            return new RejoinSide
            {
                Number = "#" + c.Number, Gap = Gap(gap), Color = Argb.FromRgb(c.ClassColor), Rank = c.ClassRank, Close = Math.Abs(gap) < s.FreeGap,
                Laps = laps == 0 ? "" : laps.ToString("+0;-0") + "L", LapsColor = laps > 0 ? st.LapAhead : st.LapBehind,
            };
        }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var st = ctx.Style;
            var f = ctx.Snap.PitRejoin.Forecast(s.Plan);

            var next = new Dictionary<string, double>();
            double ahead = f.Ahead != null ? Steady(f.Ahead, next) : 0, behind = f.Behind != null ? Steady(f.Behind, next) : 0;
            double nearest = Math.Min(f.Ahead != null ? ahead : double.MaxValue, f.Behind != null ? -behind : double.MaxValue);
            string verdict = !f.Valid ? "-" : nearest >= s.FreeGap ? "Clear" : nearest >= s.FreeGap / 2 ? "Tight" : "Traffic";
            uint color = !f.Valid ? st.Quiet : verdict == "Clear" ? st.Good : verdict == "Tight" ? st.Warn : st.Bad;

            HeroCell Cell(string key)
            {
                switch (key)
                {
                    case "verdict":
                        return new HeroCell
                        {
                            Label = "Pit exit", Value = verdict, Sample = "Traffic", IsKey = true, Color = color,
                            State = !f.Valid ? Attention.None : verdict == "Traffic" ? Attention.Full : Attention.Soft,
                        };
                    case "now":
                        bool ranked = ctx.Snap.IsRace && ctx.Snap.Player != null && ctx.Snap.Player.ClassPos > 0;
                        return new HeroCell { Label = "Pos now", Value = ranked ? ctx.Snap.Player.ClassPos.ToString() : "-", Sample = "88", Color = ranked ? 0 : st.Quiet };
                    case "after": return new HeroCell { Label = "Pos after", Value = f.Position > 0 ? f.Position.ToString() : "-", Sample = "88", Color = f.Position > 0 ? 0 : st.Quiet };
                    default: return new HeroCell { Label = "Time lost", Value = f.Valid ? Fmt.Num(f.Loss, "0") + " s" : "-", Sample = "188 s", Color = f.Valid ? 0 : st.Quiet };
                }
            }

            HeaderBlock loss = null;
            if (s.ShowLoss)
            {
                const string Own = " s measured", Others = " s from others", Set = " s own value";
                string lane = Fmt.Num(f.LaneLoss, "0.0") + (f.Source == LossSource.Own ? Own : f.Source == LossSource.Others ? Others : Set);
                float em = Math.Max(Metrics.Em("88.8" + Own), Math.Max(Metrics.Em("88.8" + Others), Metrics.Em("88.8" + Set)));
                loss = new HeaderBlock(new[]
                {
                    new HeaderItem { Label = "Pit lane", Value = lane, Em = em },
                    new HeaderItem { Label = "Stop", Value = f.Valid ? Fmt.Num(f.Standing, "0") + " s" : "-", Em = Metrics.Em("188 s"), Right = true },
                });
            }

            PitRejoinLineBlock line = null;
            if (s.ShowLine)
            {
                double range = Math.Max(10, 2 * s.FreeGap);
                var marks = new List<RejoinMark>();
                foreach (var c in f.Near)
                {
                    double gap = Steady(c, next);
                    if (Math.Abs(gap) <= range) marks.Add(new RejoinMark { Gap = gap, Color = Argb.FromRgb(c.ClassColor), Rank = c.ClassRank });
                }
                line = new PitRejoinLineBlock { Behind = Side(f.Behind, behind, st), Ahead = Side(f.Ahead, ahead, st), Marks = marks, Range = range, Free = s.FreeGap, Zone = f.Valid ? color : 0 };
            }
            shown = next;

            var cells = s.Values.Where(v => v.Enabled).Select(v => Cell(v.Key)).ToList();
            if (cells.Count == 0 && line == null && loss == null) cells.Add(Cell("verdict"));

            Stack Plan(int columns)
            {
                var root = new Stack();
                if (loss != null) root.Add(loss);
                if (cells.Count > 0) root.Add(new HeroBlock(cells, columns));
                if (line != null) root.Add(line);
                return root;
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(Math.Max(1, cells.Count)) };
            if (cells.Count > 2) plans.Add(Plan(2));
            if (cells.Count > 1) plans.Add(Plan(1));
            return plans;
        }
    }
}
