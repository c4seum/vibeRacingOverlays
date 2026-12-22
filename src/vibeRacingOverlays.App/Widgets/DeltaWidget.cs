using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.App.Widgets
{
    public enum DeltaReference
    {
        [Description("Best ever")] BestEver,
        [Description("Session best")] SessionBest,
        [Description("Optimal lap")] Optimal,
    }

    public enum DeltaRange { [Description("0.5 s")] Half, [Description("1 s")] One, [Description("2 s")] Two }

    public sealed class DeltaSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Delta"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Compare with", Group = "Content", Order = 1, Tooltip = "The lap you are compared with. Best ever: your best lap with this car on this track, also from earlier sessions. Session best: your best lap of this session. Optimal lap: your best sectors put together. Shows \"-\" while iRacing has no such lap to compare with")]
        public DeltaReference Reference { get; set; } = DeltaReference.SessionBest;

        [Setting("Bar range", Group = "Content", Order = 2, Tooltip = "The difference at which the bar is full: to the left you are faster, to the right slower. With a bigger difference the end of the bar gets a triangle; the number always shows the real difference")]
        public DeltaRange Range { get; set; } = DeltaRange.One;

        [Setting("Predicted lap time", Group = "Content", Order = 3, Tooltip = "The lap time you are heading for: your best lap of this session plus how far you are behind or ahead of it now. It always counts from your session best, because iRacing gives no lap time for the other two. Shows \"-\" until you have a lap time in this session")]
        public bool ShowPredicted { get; set; } = false;

        public DeltaSettings()
        {
            Title = "Delta";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 5;   // readable, and every new number is a redraw
        }
    }

    public sealed class DeltaWidget : Widget
    {
        readonly DeltaSettings s;
        readonly DeltaTrend trend = new DeltaTrend();
        public DeltaWidget(DeltaSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            var st = ctx.Style;
            var d = s.Reference == DeltaReference.BestEver ? snap.DeltaBest : s.Reference == DeltaReference.Optimal ? snap.DeltaOptimal : snap.DeltaSessionBest;
            // number, colour and bar all use the rounded value: they change together, and only when the number does
            double? now = Rounded(d);

            var cells = new List<DeltaCell>
            {
                new DeltaCell
                {
                    Label = s.Reference == DeltaReference.BestEver ? "vs best ever" : s.Reference == DeltaReference.Optimal ? "vs optimal lap" : "vs session best",
                    Value = now == null ? "-" : Text(now.Value), Sample = "+8.88|-8.88", Empty = now == null, IsKey = true,
                    Color = now == null ? st.Quiet : now < 0 ? st.Good : now > 0 ? st.Bad : 0,
                    HasTrend = true, Trend = trend.Next(s.Reference, d, snap.SessionTime),
                },
            };
            if (s.ShowPredicted)
            {
                string lap = Predicted(snap);
                cells.Add(new DeltaCell { Label = "Predicted lap", Value = lap ?? "-", Sample = "8:88.8", Empty = lap == null, Color = lap == null ? st.Quiet : 0 });
            }

            Block Bar() { return new DeltaBarBlock(now, s.Range == DeltaRange.Half ? 0.5 : s.Range == DeltaRange.Two ? 2 : 1); }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { new Stack().Add(new DeltaValuesBlock(cells, cells.Count)).Add(Bar()) };
            if (cells.Count > 1) plans.Add(new Stack().Add(new DeltaValuesBlock(cells, 1)).Add(Bar()));
            plans.Add(new Stack().Add(new Side(new Stack().Add(new DeltaValuesBlock(cells, cells.Count)), new Stack().Add(Bar()))));
            return plans;
        }

        /// <summary>In hundredths; null = nothing to compare with.</summary>
        static double? Rounded(LapDelta d)
        {
            if (!d.Valid || !float.IsFinite(d.Seconds)) return null;
            double r = Math.Round(d.Seconds, 2, MidpointRounding.AwayFromZero);
            return r == 0 ? 0 : r;   // no -0
        }

        /// <summary>+0.24, and from 10 s on fewer decimals (+12.3, +123): the same width, and hundredths don't matter then.</summary>
        static string Text(double v)
        {
            double a = Math.Abs(v);
            string n = a < 10 ? Fmt.Num(a, "0.00") : Math.Round(a, 1) < 100 ? Fmt.Num(a, "0.0") : Fmt.Num(Math.Min(a, 999), "0");
            return (v > 0 ? "+" : v < 0 ? "-" : "") + n;
        }

        /// <summary>Only from the session best: the one reference of which iRacing gives the lap time.</summary>
        static string Predicted(RaceSnapshot snap)
        {
            double? d = Rounded(snap.DeltaSessionBest);
            if (d == null || !(snap.LapBestLapTime > 0)) return null;
            return Fmt.Lap(snap.LapBestLapTime + d.Value);
        }
    }
}
