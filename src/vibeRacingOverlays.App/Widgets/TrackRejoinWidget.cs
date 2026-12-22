using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class TrackRejoinSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Track rejoin"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        [Setting("Wait below (s)", Group = "Content", Min = 1, Max = 20, Step = 0.5, Order = 1, Tooltip = "\"Wait\": the next car reaches you within this many seconds. The widget only says when cars arrive; you decide when to go")]
        public double WaitBelow { get; set; } = 5;

        [Setting("Look below (s)", Group = "Content", Min = 1, Max = 40, Step = 0.5, Order = 2, Tooltip = "\"Look\": the next car is further away than the wait time, but reaches you within this many seconds. Further away it says \"Clear\"")]
        public double LookBelow { get; set; } = 10;

        [Setting("Time until a gap", Group = "Content", Order = 3, Tooltip = "\"Gap in 8 s\": how long until no car comes by for at least the look time. \"-\" once you drive on the track again")]
        public bool ShowGap { get; set; } = true;

        public TrackRejoinSettings()
        {
            Title = "Track rejoin";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 20;
            RefreshHz = 5;
            Show = ShowWhen.InCar;
        }
    }

    public sealed class TrackRejoinWidget : Widget
    {
        enum Advice { Unknown, Wait, Look, Clear }

        const double Margin = 0.5;   // seconds past a limit before the advice gets milder; stricter goes at once
        const int LongestNext = 30, LongestGap = 60;
        static readonly string[] Words = { "-", "Wait", "Look", "Clear" };

        readonly TrackRejoinSettings s;
        Advice advice;
        int next = -1, gap = -1;     // the whole seconds shown
        public TrackRejoinWidget(TrackRejoinSettings s) : base(s) { this.s = s; }

        public override bool ShouldShow(RaceSnapshot snap) { return base.ShouldShow(snap) && snap.TrackRejoin.Active; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var r = ctx.Snap.TrackRejoin;
            var st = ctx.Style;
            double look = Math.Max(s.WaitBelow, s.LookBelow), first = r.Next, gapIn = r.GapIn(look);
            advice = !r.Known ? Advice.Unknown
                : first < s.WaitBelow + (advice == Advice.Wait ? Margin : 0) ? Advice.Wait
                : first < look + (advice == Advice.Wait || advice == Advice.Look ? Margin : 0) ? Advice.Look : Advice.Clear;

            uint color = advice == Advice.Wait ? st.Bad : advice == Advice.Look ? st.Warn : advice == Advice.Clear ? st.Good : st.Quiet;
            // the time to the next car is cut and the one to the gap rounded up: never better than it is
            string time = !r.Known ? "-" : double.IsInfinity(first) ? "none" : Seconds(first, ref next, LongestNext, false);
            var cells = new List<HeroCell>
            {
                new HeroCell
                {
                    Label = "Rejoin", Value = Words[(int)advice], Sample = Widest(Words), IsKey = true, Color = color,
                    State = advice == Advice.Wait ? Attention.Full : advice == Advice.Unknown ? Attention.None : Attention.Soft,
                },
                new HeroCell { Label = "Next car", Value = time, Sample = Widest(">88 s", "none", "now"), Color = r.Known ? 0 : st.Quiet },
            };
            if (s.ShowGap)
            {
                string wait = !r.Known || r.Rejoined ? "-" : advice == Advice.Clear ? "now" : Seconds(gapIn, ref gap, LongestGap, true);
                cells.Add(new HeroCell { Label = "Gap in", Value = wait, Sample = Widest(">88 s", "now"), Color = wait == "-" ? st.Quiet : 0 });
            }

            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { new Stack().Add(new HeroBlock(cells, cells.Count)) };
            if (cells.Count > 2) plans.Add(new Stack().Add(new HeroBlock(cells, 2)));
            plans.Add(new Stack().Add(new HeroBlock(cells, 1)));
            return plans;
        }

        static string Widest(params string[] samples) { return samples.OrderByDescending(x => Metrics.Em(x)).First(); }

        /// <summary>Whole seconds that stay until the value is clearly another, so they don't flicker between two.</summary>
        static string Seconds(double v, ref int shown, int longest, bool up)
        {
            if (v > longest) { shown = -1; return ">" + longest + " s"; }
            double low = up ? shown - 1 : shown;
            if (shown < 0 || v < low - 0.1 || v > low + 1.1) shown = (int)(up ? Math.Ceiling(v) : Math.Floor(v));
            return shown <= 0 ? "now" : shown + " s";
        }
    }
}
