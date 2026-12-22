using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class FasterClassSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Faster class"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        [Setting("Warning time (s)", Group = "Content", Min = 1, Max = 15, Step = 0.5, Order = 1, Tooltip = "The widget appears when a faster car that is closing in is this many seconds behind you, and goes away when it has passed or stops closing in")]
        public double WarningTime { get; set; } = 5;

        [Setting("Own class lapping you", Group = "Content", Order = 2, Tooltip = "Also warn for cars of your own class that are a lap or more ahead of you. Only in races: elsewhere nobody is lapped")]
        public bool OwnClass { get; set; } = true;

        [Setting("Only in races", Group = "Content", Order = 3, Tooltip = "Off: also in practice and qualifying")]
        public bool OnlyRaces { get; set; } = true;

        [Setting("Time until it reaches you", Group = "Content", Order = 4, Tooltip = "\"Here in 20 s\": when the car reaches you if it keeps closing in as fast as in the last 8 seconds. \"-\": not closing in right now, or not measured long enough")]
        public bool ShowHereIn { get; set; } = true;

        public FasterClassSettings()
        {
            Title = "Faster class";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 20;
            RefreshHz = 5;
            Show = ShowWhen.InCar;
        }
    }

    public sealed class FasterClassWidget : Widget
    {
        const double Close = 1;   // seconds: from here on the gap stands out
        const string Faster = "Faster class", Lapping = "Laps you";
        readonly FasterClassSettings s;
        public FasterClassWidget(FasterClassSettings s) : base(s) { this.s = s; }

        FasterCar Warning(RaceSnapshot snap, out int more)
        {
            more = 0;
            return s.OnlyRaces && !snap.IsRace ? null : snap.FasterClass.Warning(s.WarningTime, s.OwnClass, out more);
        }

        public override bool ShouldShow(RaceSnapshot snap)
        {
            int more;
            return base.ShouldShow(snap) && Warning(snap, out more) != null;
        }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            int more;
            var car = Warning(ctx.Snap, out more);
            var st = ctx.Style;

            // Nearest and not the gap: it doesn't switch on and off around the limit
            bool close = car != null && (car.Passing || car.Nearest <= Close);
            var cells = new List<HeroCell>
            {
                new HeroCell
                {
                    Label = "Gap", Value = car == null ? "-" : Fmt.Num(car.Gap, "0.0"), Sample = "88.8", IsKey = true,
                    Color = car == null ? st.Quiet : close ? st.Warn : 0, State = close ? Attention.Full : Attention.None,
                },
            };
            if (s.ShowHereIn)
            {
                string v = car == null ? "-" : car.Passing ? "now" : car.HereIn < 0 ? "-" : car.HereIn == 0 ? "now" : car.HereIn > 60 ? ">60 s" : car.HereIn + " s";
                cells.Add(new HeroCell { Label = "Here in", Value = v, Sample = ">88 s|now", Color = v == "-" ? st.Quiet : 0 });
            }

            // room for the longest class name of the field, so the widget is as wide for every class
            float name = Metrics.Em("GTP");
            foreach (var c in ctx.Snap.Classes) name = Math.Max(name, Metrics.Em(c.Name));
            name = ctx.Memory.Keep("class", name);

            Stack Plan(FasterClassShape shape)
            {
                return new Stack().Add(new FasterClassBlock(cells, shape)
                {
                    Label = car != null && car.OwnClass ? Lapping : Faster, LabelSample = Faster + "|" + Lapping,
                    Name = car == null ? "-" : car.ClassName, NameEm = name, Color = car == null ? 0 : Argb.FromRgb(car.ClassColor), Rank = car == null ? 0 : car.ClassRank,
                    More = more > 0 ? "+" + Math.Min(9, more) : "", MoreSample = "+8",
                });
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(FasterClassShape.Row) };
            if (cells.Count > 1) plans.Add(Plan(FasterClassShape.ClassOnTop));
            plans.Add(Plan(FasterClassShape.Column));
            return plans;
        }
    }
}
