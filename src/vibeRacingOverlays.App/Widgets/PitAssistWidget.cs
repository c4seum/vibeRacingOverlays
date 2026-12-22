using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>Saved by name.</summary>
    public enum PitSpeedUnit { [Description("km/h")] Kmh, [Description("mph")] Mph }

    public sealed class PitAssistSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Pit assist"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        [Setting("Status line", Group = "Content", Order = 1, Tooltip = "A line on top that says where you are (pit entry, pit lane, in the box, pit exit) and warns in words: too fast, limiter off, past the box, or the limiter still on after the exit")]
        public bool ShowStatus { get; set; } = true;

        [Setting("Speed unit", Group = "Content", Order = 2, Tooltip = "Kilometres or miles per hour, for your speed and the limit")]
        public PitSpeedUnit Unit { get; set; } = PitSpeedUnit.Kmh;

        [Setting("Countdown stands out from (m)", Group = "Content", Min = 0, Max = 200, Step = 5, Order = 3, Tooltip = "The distance to your pit box gets a colour from this many metres before it. 0 = never")]
        public int EmphasiseFrom { get; set; } = 50;

        public static readonly IReadOnlyList<ColumnDef> AvailableParts = new[]
        {
            new ColumnDef("box", "Distance to the pit box", "", 0, true, Align.Left),
            new ColumnDef("speed", "Speed and limit", "", 0, true, Align.Left),
            new ColumnDef("limiter", "Pit limiter", "", 0, true, Align.Left),
            new ColumnDef("throttle", "Throttle", "", 0, false, Align.Left),
            new ColumnDef("clutch", "Clutch", "", 0, false, Align.Left),
        };

        public List<ColumnConfig> Parts { get; set; } = ItemList.Complete(null, AvailableParts);

        public void Normalize() { Parts = ItemList.Complete(Parts, AvailableParts); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get { return new[] { new ItemList("Content", "Order and on / off of the values. Throttle and clutch help with driving away from the box.", AvailableParts, () => Parts, v => Parts = v) }; }
        }

        public PitAssistSettings()
        {
            Title = "Pit assist";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 20;
            RefreshHz = 10;   // 60 km/h is 17 m/s: slower and the last metres jump
            Show = ShowWhen.InCar;
        }
    }

    public sealed class PitAssistWidget : Widget
    {
        const string Away = "Not in the pits", Entry = "Pit entry", Lane = "Pit lane", InBox = "In the box", Exit = "Pit exit",
            TooFast = "TOO FAST", LimiterOff = "LIMITER OFF", LimiterOn = "LIMITER ON", Past = "PAST THE BOX";
        static readonly string[] Texts = { Away, Entry, Lane, InBox, Exit, TooFast, LimiterOff, LimiterOn, Past };

        readonly PitAssistSettings s;
        double speed = double.NaN;   // as shown
        public PitAssistWidget(PitAssistSettings s) : base(s) { this.s = s; }

        public override bool ShouldShow(RaceSnapshot snap) { return base.ShouldShow(snap) && snap.PitAssist.Phase != PitPhase.None; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var info = ctx.Snap.PitAssist;
            var st = ctx.Style;
            var cells = s.Parts.Where(c => c.Enabled).Select(c => Cell(c.Key, info, ctx.Snap.PitSpeedLimit, st)).Where(c => c != null).ToList();

            Stack Plan(int columns)
            {
                var root = new Stack();
                if (s.ShowStatus || cells.Count == 0) root.Add(Status(info, st));
                if (cells.Count > 0) root.Add(new HeroBlock(cells, columns));
                return root;
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(Math.Max(1, cells.Count)) };
            if (cells.Count > 2) plans.Add(Plan(2));
            if (cells.Count > 1) plans.Add(Plan(1));
            return plans;
        }

        static PitStatusBlock Status(PitAssistInfo i, StyleTokens st)
        {
            // the most expensive mistake first
            string warning = i.Speeding ? TooFast : i.LimiterForgotten ? i.Phase == PitPhase.Exit ? LimiterOn : LimiterOff : i.Metres < 0 ? Past : null;
            string text = warning ?? (i.InBox ? InBox : i.Phase == PitPhase.Approach ? Entry : i.Phase == PitPhase.Lane ? Lane : i.Phase == PitPhase.Exit ? Exit : Away);
            return new PitStatusBlock { Text = text, Texts = Texts, Color = warning == null ? 0 : warning == LimiterOn ? st.Warn : st.Bad };
        }

        HeroCell Cell(string key, PitAssistInfo i, double limit, StyleTokens st)
        {
            bool here = i.Phase != PitPhase.None;
            switch (key)
            {
                case "box":
                {
                    var c = new HeroCell { Label = "To box", Value = "-", Sample = Widest("888 m", "8.8 km"), IsKey = true, Color = st.Quiet };
                    if (i.InBox) { c.Value = "OK"; c.Color = st.Good; c.State = Attention.Soft; }
                    else if (i.Metres.HasValue)
                    {
                        int m = i.Metres.Value;
                        c.Value = Math.Abs(m) >= 1000 ? Fmt.Num(m / 1000.0, "0.0") + " km" : Math.Abs(m) + " m";
                        c.Color = 0;
                        if (m < 0) { c.Label = "Past box"; c.Color = st.Bad; c.State = Attention.Full; }
                        else if (m <= s.EmphasiseFrom && s.EmphasiseFrom > 0) { c.Color = st.Warn; c.State = Attention.Full; }
                    }
                    return c;
                }
                case "speed":
                {
                    double unit = s.Unit == PitSpeedUnit.Mph ? 2.236936 : 3.6;
                    var c = new HeroCell { Label = limit > 0 ? "Limit " + Fmt.Num(limit * unit, "0") : "Speed", Value = "-", Sample = "888", Color = st.Quiet };
                    if (!here) return c;
                    // on the limiter the speed swings around a half: only a real change is shown
                    double v = i.Speed * unit;
                    if (!(Math.Abs(v - speed) <= 0.65)) speed = Math.Round(v);
                    c.Value = Fmt.Num(speed, "0");
                    c.Color = i.Speeding ? st.Bad : i.SlowDown ? st.Warn : 0;
                    c.State = i.Speeding ? Attention.Full : i.SlowDown ? Attention.Soft : Attention.None;
                    return c;
                }
                case "limiter":
                {
                    var c = new HeroCell { Label = "Limiter", Value = "-", Sample = Widest("ON", "OFF"), Color = st.Quiet };
                    if (!here || i.Limiter == PitLimiter.Unknown) return c;
                    bool on = i.Limiter == PitLimiter.On;
                    c.Value = on ? "ON" : "OFF";
                    c.Color = i.LimiterForgotten ? on ? st.Warn : st.Bad : on ? st.Good : 0;
                    c.State = i.LimiterForgotten ? Attention.Full : on ? Attention.Soft : Attention.None;
                    return c;
                }
                case "throttle": return Pedal("Throttle", i.Throttle, here, st);
                case "clutch": return Pedal("Clutch", i.Clutch, here, st);
                default: return null;
            }
        }

        /// <summary>In steps of 5 %: a foot is never still, and every step is a redraw.</summary>
        static HeroCell Pedal(string label, float v, bool here, StyleTokens st)
        {
            return new HeroCell { Label = label, Value = here ? Fmt.Num(Math.Round(v * 20) * 5, "0") + "%" : "-", Sample = "888%", Color = here ? 0 : st.Quiet };
        }

        static string Widest(string a, string b) { return Metrics.Em(a) >= Metrics.Em(b) ? a : b; }
    }
}
