using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class FuelDeltaSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Fuel delta"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Target", Group = "Content", Order = 1, Tooltip = "The fuel per lap this lap is compared with. Average: your average of the last 10 valid laps (in a race, until your first race lap is done, the one of practice and qualifying). To finish: what you may use per lap to reach the finish without another stop; it says OK when your average is low enough and PIT when saving fuel can't replace a stop. Own value: the number below")]
        public FuelTarget Target { get; set; } = FuelTarget.Average;

        [Setting("Own target (L per lap)", Group = "Content", Min = 0.1, Max = 20, Step = 0.01, Order = 2, Tooltip = "Your own fuel per lap to aim for, for example to save fuel. Only used when Target is Own value")]
        public double OwnTarget { get; set; } = 3;

        [Setting("Safety margin (L)", Group = "Content", Min = 0, Max = 5, Step = 0.1, Order = 3, Tooltip = "Litres that stay in the tank: used for the target To finish and for the marks. Give it the same value as in your Fuel calculator")]
        public double Margin { get; set; } = 1;

        [Setting("Marks for one lap more / less", Group = "Content", Order = 4, Tooltip = "Marks on the bar for the fuel per lap that makes your fuel last one lap more (+1 lap) or one lap less (-1 lap) than at the target. With the bar past a mark at the end of the lap, that lap's use is enough for it. A mark only shows when it is within reach: at most 10% from the target")]
        public bool ShowMarks { get; set; } = true;

        [Setting("Projected lap", Group = "Content", Order = 5, Tooltip = "The fuel this lap will take: what you used so far plus your average for the rest of the lap")]
        public bool ShowProjected { get; set; } = true;

        [Setting("Target value", Group = "Content", Order = 6, Tooltip = "The fuel per lap you are compared with, as a number")]
        public bool ShowTarget { get; set; } = true;

        public FuelDeltaSettings()
        {
            Title = "Fuel delta";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 18;
            Show = ShowWhen.InCar;
            RefreshHz = 2;   // the values change about once a second at most
        }
    }

    public sealed class FuelDeltaWidget : Widget
    {
        /// <summary>The bar is full at this part of the target: about the most you can save by lifting.</summary>
        const double BarRange = 0.1;
        /// <summary>Closer to the target than this part of it is on target: no colour for what every lap does.</summary>
        const double OnTarget = 0.01;

        readonly FuelDeltaSettings s;
        public FuelDeltaWidget(FuelDeltaSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var st = ctx.Style;
            var info = ctx.Snap.FuelDelta;
            var r = info.Against(s.Target, s.OwnTarget, s.Margin);

            // which sign is the widest differs per font
            string widest = Metrics.Em("+8.88") >= Metrics.Em("-8.88") ? "+8.88" : "-8.88";
            var cell = new HeroCell { Label = Name(info), Value = "-", Sample = widest, IsKey = true, Color = st.Quiet };
            var bar = new FuelDeltaBarBlock { Marks = s.ShowMarks };
            switch (r.State)
            {
                case FuelDeltaState.Enough: cell.Value = "OK"; cell.Color = st.Good; cell.State = Attention.Soft; break;
                case FuelDeltaState.Stop: cell.Value = "PIT"; cell.Color = st.Warn; cell.State = Attention.Soft; break;
                case FuelDeltaState.Value:
                    // number, colour and bar all use the rounded value: they change together, and only when the number does
                    double target = r.Target.Value, d = Math.Round(r.Delta, 2, MidpointRounding.AwayFromZero);
                    bool on = Math.Abs(d) <= target * OnTarget;
                    cell.Value = Signed(d);
                    cell.Steady = true;
                    cell.Color = on ? 0 : d < 0 ? st.Good : st.Bad;
                    bar.Delta = d;
                    bar.Range = target * BarRange;
                    bar.Color = on ? st.Label : cell.Color;
                    bar.OneMore = r.OneMore - target;
                    bar.OneLess = r.OneLess - target;
                    break;
            }
            var cells = new List<HeroCell> { cell };
            if (s.ShowProjected) cells.Add(Litres("Projected lap", r.Projected, st));
            if (s.ShowTarget) cells.Add(Litres("Target", r.Target, st));

            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { new Stack().Add(new HeroBlock(cells, cells.Count)).Add(bar) };
            if (cells.Count > 1) plans.Add(new Stack().Add(new HeroBlock(cells, 1)).Add(bar));
            plans.Add(new Stack().Add(new Side(new Stack().Add(new HeroBlock(cells, cells.Count)), new Stack().Add(bar))));
            return plans;
        }

        string Name(FuelDeltaInfo info)
        {
            switch (s.Target)
            {
                case FuelTarget.Finish: return "To finish";
                case FuelTarget.Own: return "vs own target";
                default: return info.AverageIsPrevious ? "vs P/Q avg" : "vs average";
            }
        }

        static HeroCell Litres(string label, double? v, StyleTokens st)
        {
            return new HeroCell { Label = label, Value = v == null ? "-" : v < 100 ? Fmt.Num(v.Value, "0.00") : Fmt.Num(v.Value, "0"), Sample = "88.88", Color = v == null ? st.Quiet : 0 };
        }

        /// <summary>-0.12, +0.12; from 10 l on fewer decimals: the same width.</summary>
        static string Signed(double v)
        {
            double a = Math.Abs(v);
            string n = a < 10 ? Fmt.Num(a, "0.00") : a < 99.95 ? Fmt.Num(a, "0.0") : Fmt.Num(a, "0");
            return (v > 0 ? "+" : v < 0 ? "-" : "") + n;
        }
    }
}
