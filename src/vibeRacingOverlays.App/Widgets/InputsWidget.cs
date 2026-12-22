using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public enum InputsSpeedUnit { [Description("km/h")] Kmh, [Description("mph")] Mph }

    public sealed class InputsSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Inputs"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public InputsSettings()
        {
            Title = "Inputs";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            RefreshHz = 20;
            Show = ShowWhen.InCar;
        }

        [Setting("Trace length (s)", Group = "Content", Min = 3, Max = InputTraceInfo.MaxSeconds, Step = 1, Order = 1, Tooltip = "How many seconds the trace of your pedals shows. Shorter: more detail. Longer: you still see the last corner")]
        public int TraceSeconds { get; set; } = 8;

        [Setting("Clutch in the trace", Group = "Content", Order = 2, Tooltip = "Adds a line for the clutch to the trace (top = pedal pressed)")]
        public bool TraceClutch { get; set; }

        [Setting("Steering in the trace", Group = "Content", Order = 3, Tooltip = "Adds a line for the steering wheel to the trace: the middle is straight ahead, up is left, and the edges are half a turn (180°)")]
        public bool TraceSteering { get; set; }

        [Setting("Speed unit", Group = "Content", Order = 4, Tooltip = "Kilometres or miles per hour")]
        public InputsSpeedUnit SpeedUnit { get; set; } = InputsSpeedUnit.Kmh;

        /// <summary>The parts of the widget: order and on / off.</summary>
        public List<ColumnConfig> Parts { get; set; } = ItemList.Complete(null, AvailableParts);

        public static readonly IReadOnlyList<ColumnDef> AvailableParts = new[]
        {
            new ColumnDef("trace", "Trace of throttle and brake", "", 0, true, Align.Left),
            new ColumnDef("throttle", "Throttle bar", "", 0, true, Align.Left),
            new ColumnDef("brake", "Brake bar", "", 0, true, Align.Left),
            new ColumnDef("clutch", "Clutch bar", "", 0, false, Align.Left),
            new ColumnDef("gear", "Gear", "", 0, true, Align.Left),
            new ColumnDef("speed", "Speed", "", 0, true, Align.Left),
            new ColumnDef("steering", "Steering angle", "", 0, false, Align.Left),
        };

        // Clamp: a file made by hand; the trace never holds more
        public void Normalize()
        {
            Parts = ItemList.Complete(Parts, AvailableParts);
            TraceSeconds = Math.Max(3, Math.Min((int)InputTraceInfo.MaxSeconds, TraceSeconds));
        }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get { return new[] { new ItemList("Content", "Order and on / off of the parts. Extra width goes to the trace.", AvailableParts, () => Parts, v => Parts = v) }; }
        }
    }

    /// <summary>What the driver's feet and hands do. The trace comes from a 60 Hz buffer (InputTraceModule), so it is complete at any refresh rate.</summary>
    public sealed class InputsWidget : Widget
    {
        readonly InputsSettings s;
        readonly TraceBuffer buffer = new TraceBuffer();
        public InputsWidget(InputsSettings s) : base(s) { this.s = s; }

        // a trace that scrolls in uneven steps looks jerky; the bars alone don't need it
        public override bool ExactRefresh { get { return s.Parts.Any(p => p.Key == "trace" && p.Enabled); } }

        enum Kind { Trace, Pedals, Values }

        static Kind KindOf(string key)
        {
            return key == "trace" ? Kind.Trace : key == "throttle" || key == "brake" || key == "clutch" ? Kind.Pedals : Kind.Values;
        }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var parts = s.Parts.Where(p => p.Enabled).Select(p => p.Key).ToList();
            if (parts.Count == 0) parts.Add("gear");   // an empty widget can't be found back on the screen
            bool trace = parts.Contains("trace");
            buffer.Count = ctx.Snap.InCar && ctx.Snap.Car != null ? ctx.Snap.Inputs.Read(ref buffer.Samples, trace ? s.TraceSeconds : AbsHold) : 0;

            Block Make(Kind kind, IEnumerable<string> keys, float traceWidth)
            {
                switch (kind)
                {
                    case Kind.Trace: return new TraceBlock(buffer, s.TraceSeconds, traceWidth, s.TraceClutch, s.TraceSteering);
                    case Kind.Pedals: return new PedalBlock(keys.Select(k => Pedal(k, ctx.Style)).ToList());
                    default: var cells = keys.Select(k => Value(k, ctx.Snap, ctx.Style)).ToList(); return new HeroBlock(cells, cells.Count);
                }
            }
            // everything next to each other in the user's order; neighbours of one kind are one block
            Stack Strip(IReadOnlyList<string> keys, float traceWidth)
            {
                var blocks = new List<Block>();
                for (int i = 0; i < keys.Count; )
                {
                    int from = i;
                    var kind = KindOf(keys[i]);
                    while (i < keys.Count && KindOf(keys[i]) == kind) i++;
                    blocks.Add(Make(kind, keys.Skip(from).Take(i - from), traceWidth));
                }
                return new Stack().Add(new RowOfBlocks(blocks));
            }

            // the first is for Fit to content; an own size takes the one with the biggest text
            const float Roomy = 16, Small = 8;
            var plans = new List<Stack> { Strip(parts, Roomy) };
            if (trace) plans.Add(Strip(parts, Small));
            var rest = parts.Where(k => k != "trace").ToList();
            Stack Rows(params IReadOnlyList<string>[] rows)
            {
                var st = new Stack();
                foreach (var row in rows.OrderBy(r => parts.IndexOf(r[0])))
                {
                    var b = (RowOfBlocks)Strip(row, Small).Blocks[0];
                    b.LineAbove = st.Blocks.Count > 0;
                    st.Add(b);
                }
                return st;
            }
            if (trace && rest.Count > 0) plans.Add(Rows(new[] { "trace" }, rest));
            var pedals = rest.Where(k => KindOf(k) == Kind.Pedals).ToList();
            var values = rest.Where(k => KindOf(k) == Kind.Values).ToList();
            if (pedals.Count > 0 && values.Count > 0) plans.Add(trace ? Rows(new[] { "trace" }, pedals, values) : Rows(pedals, values));
            return plans;
        }

        /// <summary>How long the brake bar still says ABS after the last pulse (s).</summary>
        const double AbsHold = 0.15;

        PedalCell Pedal(string key, StyleTokens st)
        {
            bool data = buffer.Count > 0;
            var now = data ? buffer.Samples[buffer.Count - 1] : default;
            switch (key)
            {
                case "throttle": return new PedalCell { Name = "Thr", Color = InputInk.Throttle(st), Part = data ? Clamp(now.Throttle) : -1 };
                case "clutch": return new PedalCell { Name = "Clu", Color = InputInk.Clutch(st), Part = data ? Clamp(now.Clutch) : -1 };
                default:
                    bool abs = false;
                    for (int i = buffer.Count - 1; i >= 0 && now.Time - buffer.Samples[i].Time < AbsHold; i--) abs |= buffer.Samples[i].Abs;
                    return new PedalCell { Name = abs ? "ABS" : "Brk", Color = abs ? InputInk.Abs(st) : InputInk.Brake(st), Part = data ? Clamp(now.Brake) : -1 };
            }
        }

        static float Clamp(float v) { return Math.Max(0, Math.Min(1, v)); }

        HeroCell Value(string key, RaceSnapshot snap, StyleTokens st)
        {
            var car = buffer.Count > 0 ? snap.Car : null;
            uint quiet = car == null ? st.Quiet : 0;
            switch (key)
            {
                case "gear":
                    return new HeroCell { Label = "Gear", Value = car == null ? "-" : car.Gear < 0 ? "R" : car.Gear == 0 ? "N" : car.Gear.ToString(), Sample = "N", IsKey = true, Color = quiet };
                case "speed":
                    bool mph = s.SpeedUnit == InputsSpeedUnit.Mph;
                    return new HeroCell { Label = mph ? "mph" : "km/h", Value = car == null ? "-" : Metrics.Round(car.Speed * (mph ? 2.236936 : 3.6)).ToString(), Sample = "888", Color = quiet };
                default:
                    int angle = car == null ? 0 : Metrics.Round(buffer.Samples[buffer.Count - 1].Steering * 180 / Math.PI);
                    return new HeroCell { Label = "Steering", Value = car == null ? "-" : (angle > 0 ? "L " : angle < 0 ? "R " : "") + Math.Abs(angle) + "°", Sample = "R 888°", Color = quiet };
            }
        }
    }
}
