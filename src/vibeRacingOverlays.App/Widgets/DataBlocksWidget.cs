using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>The block that stands out. The names in lower case are the keys of <see cref="DataBlocksSettings.AvailableBlocks"/>.</summary>
    public enum KeyBlock
    {
        None, Position, Lap,
        [Description("Laps to go")] ToGo,
        Time,
        Clock, Fuel,
        [Description("Laps of fuel left")] FuelLaps,
        [Description("Fuel per lap")] PerLap,
        [Description("Incidents and limits")] Incidents,
        [Description("Brake bias")] Bias,
        [Description("Last lap")] Last,
        [Description("Best lap")] Best,
        [Description("Gap to class leader")] Leader,
        [Description("Gap to the car ahead")] Ahead,
        [Description("Gap to the car behind")] Behind,
        [Description("Track temperature")] TrackTemp,
        [Description("Air temperature")] AirTemp,
        Humidity,
        [Description("Strength of field")] Sof,
        Cars,
    }

    public sealed class DataBlocksSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Data blocks"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        static readonly (string, string)[] LapDecimals = { ("1", "1:27.4"), ("2", "1:27.41"), ("3", "1:27.412") };
        static readonly (string, string)[] GapDecimals = { ("1", "3.7"), ("2", "3.72"), ("3", "3.721") };

        // what the header bar has too comes from there, with the same formats
        public static readonly IReadOnlyList<ColumnDef> AvailableBlocks = new[]
        {
            new ColumnDef("position", "Position", "", 0, true, Align.Left)
                .WithFormats("class_total", ("class_total", "5/24 (class)"), ("class", "5 (class)"), ("overall_total", "12/48 (overall)"), ("overall", "12 (overall)")),
            new ColumnDef("lap", "Lap", "", 0, true, Align.Left).WithFormats("both", ("both", "5/12"), ("current", "5")),
            HeaderBar.Item("time", true, "remain"),
            HeaderBar.Item("clock", true),
            new ColumnDef("fuel", "Fuel", "", 0, true, Align.Left),
            HeaderBar.Item("incidents", true, "dq"),
            new ColumnDef("bias", "Brake bias", "", 0, true, Align.Left),
            new ColumnDef("last", "Last lap", "", 0, true, Align.Left).WithFormats("3", LapDecimals),
            new ColumnDef("best", "Best lap", "", 0, false, Align.Left).WithFormats("3", LapDecimals),
            new ColumnDef("togo", "Laps to go", "", 0, false, Align.Left),
            new ColumnDef("fuellaps", "Laps of fuel left", "", 0, false, Align.Left),
            new ColumnDef("perlap", "Fuel per lap", "", 0, false, Align.Left),
            new ColumnDef("leader", "Gap to class leader", "", 0, false, Align.Left).WithFormats("1", GapDecimals),
            new ColumnDef("ahead", "Gap to the car ahead", "", 0, false, Align.Left).WithFormats("1", GapDecimals),
            new ColumnDef("behind", "Gap to the car behind", "", 0, false, Align.Left).WithFormats("1", GapDecimals),
            HeaderBar.Item("tracktemp", false),
            HeaderBar.Item("airtemp", false),
            HeaderBar.Item("humidity", false, "0"),
            HeaderBar.Item("sof", false),
            HeaderBar.Item("cars", false),
        };

        [Setting("Columns (0 = automatic)", Group = "Content", Min = 0, Max = 10, Order = 1, Tooltip = "How many blocks go next to each other. 0: up to four blocks in one row, more in an even grid; with Own size, the number that gives the biggest text in your box")]
        public int Columns { get; set; } = 0;

        [Setting("Key block", Group = "Content", Order = 2, Tooltip = "The one block that stands out, on a light background: what you look for first. It has to be switched on in the list below")]
        public KeyBlock KeyBlock { get; set; } = KeyBlock.Position;

        /// <summary>The blocks: order, on / off and format.</summary>
        public List<ColumnConfig> Blocks { get; set; } = TableColumns.Merge(null, AvailableBlocks);

        public void Normalize() { Blocks = TableColumns.Merge(Blocks, AvailableBlocks); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get { return new[] { new ItemList("Content", "Order, on / off and format of the blocks. Gaps are within your class; in practice and qualifying they compare best laps.", AvailableBlocks, () => Blocks, v => Blocks = v) }; }
        }

        public DataBlocksSettings()
        {
            Title = "Data blocks";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 4;
        }
    }

    public sealed class DataBlocksWidget : Widget
    {
        readonly DataBlocksSettings s;
        public DataBlocksWidget(DataBlocksSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            string key = s.KeyBlock.ToString().ToLowerInvariant();
            var cells = new List<HeroCell>();
            foreach (var b in s.Blocks)
            {
                var c = b.Enabled ? Cell(b, ctx) : null;
                if (c == null) continue;
                if (c.Value == null) { c.Value = "-"; c.Color = ctx.Style.Quiet; c.State = Attention.None; }
                if (b.Key == key)
                {
                    c.IsKey = true;
                    // Focus has its light track for the key figure; Klasse gets the same from a block in the colour of the value
                    if (c.State == Attention.None) c.State = Attention.Soft;
                }
                cells.Add(c);
            }
            // everything off: still something to see and to grab
            if (cells.Count == 0) cells.Add(new HeroCell { Label = "Data blocks", Value = "-", Sample = "-", Color = ctx.Style.Quiet });
            return Arrangements(cells.Count, s.Columns).Select(n => new Stack().Add(new HeroBlock(cells, n))).ToList();
        }

        /// <summary>The numbers of columns to choose from; the first is for Fit to content.</summary>
        public static List<int> Arrangements(int count, int columns)
        {
            if (columns > 0) return new List<int> { Math.Min(columns, count) };
            // one row up to four; then the grid of 3 to 5 columns with the fewest open places (the wider one when equal)
            int best = count;
            if (count > 4)
            {
                best = count > 12 ? 4 : 3;
                for (int n = best + 1; n <= 5; n++) if (n < count && Open(count, n) <= Open(count, best)) best = n;
            }
            var res = new List<int> { best };
            // for an own size: per number of rows the narrowest grid
            for (int rows = 1; rows <= count; rows++) { int n = (count + rows - 1) / rows; if (!res.Contains(n)) res.Add(n); }
            return res;
        }

        static int Open(int count, int columns) { return (columns - count % columns) % columns; }

        // ---------------------------------------------------------------- the blocks

        /// <summary>One block; Value null = there is no value now.</summary>
        static HeroCell Cell(ColumnConfig b, PanelContext ctx)
        {
            var snap = ctx.Snap;
            var st = ctx.Style;
            var me = snap.Player;
            var fuel = snap.Fuel;
            var mine = snap.PlayerClass;
            switch (b.Key)
            {
                case "position":
                {
                    bool overall = b.Format.StartsWith("overall"), total = b.Format.EndsWith("_total");
                    int pos = me == null ? 0 : overall ? me.OverallPos : me.ClassPos, of = overall ? snap.Cars.Count : mine != null ? mine.Cars.Count : 0;
                    return new HeroCell { Label = overall ? "Overall" : "Position", Value = pos > 0 ? pos + (total ? "/" + of : "") : null, Sample = total ? "88/88" : "88" };
                }
                case "lap": return Lap(b, ctx);
                case "togo": return new HeroCell { Label = "Laps to go", Value = fuel.LapsToGo >= 0 ? Fmt.Num(fuel.LapsToGo, "0.0") : null, Sample = "188.8" };
                case "time": return Time(b, ctx);
                case "clock":
                    return new HeroCell { Label = b.Format == "sim" ? "Sim time" : "Clock", Value = HeaderBar.Text(b, snap), Sample = "88:88" };
                // out of the car iRacing gives no fuel level
                case "fuel": return new HeroCell { Label = "Fuel", Value = snap.InCar || fuel.Level > 0 ? Cut(fuel.Level) : null, Sample = "188.8" };
                case "fuellaps":
                {
                    var c = new HeroCell { Label = "Fuel laps", Sample = "188.8" };
                    if (!fuel.Valid || !snap.InCar && fuel.Level <= 0) return c;
                    double left = fuel.LapsRemaining(fuel.AvgPerLap);
                    c.Value = Cut(left);
                    // the limits of the Fuel calculator, but not when it is enough to finish
                    if (left < 2 && (fuel.LapsToGo < 0 || left < fuel.LapsToGo)) { c.Color = left < 1 ? st.Bad : st.Warn; c.State = Attention.Full; }
                    return c;
                }
                case "perlap": return new HeroCell { Label = "Fuel / lap", Value = fuel.Valid ? Fmt.Num(fuel.AvgPerLap, "0.00") : null, Sample = "88.88" };
                case "incidents":
                {
                    string v = HeaderBar.Text(b, snap);
                    // the widths of what can come: two digits for your own, and the next penalty keeps its place when the last one is behind you
                    string digits = new string('8', (int)ctx.Memory.Keep("incident digits", Math.Max(2, v.IndexOf('x'))));
                    bool dq = b.Format != "count" && snap.IncidentLimit > 0, next = b.Format == "full" && snap.IncidentWarningInitial > 0;
                    return new HeroCell { Label = "Incidents", Value = snap.Car != null ? v : null, Sample = digits + "x" + (next ? "/" + digits + "x" : "") + (dq ? "/" + digits + "x" : "") };
                }
                case "bias":
                {
                    float? v = snap.Car != null ? snap.Car.BrakeBias : null;
                    // some cars count in steps or an offset instead of a part of the braking
                    bool percent = v >= 20 && v <= 100;
                    return new HeroCell { Label = "Brake bias", Value = v != null ? Fmt.Num(v.Value, "0.0") + (percent ? "%" : "") : null, Sample = "88.8%" };
                }
                case "last":
                {
                    var c = new HeroCell { Label = "Last lap", Value = me != null ? LapTime(me.LastLap, b) : null, Sample = "8:88." + Digits(b) };
                    // the label says it too: Focus has no blocks for a state
                    if (c.Value != null && me.LastIsClassBest) { c.Label = "Class best"; c.Color = st.Best; c.State = Attention.Full; }
                    else if (c.Value != null && me.LastIsPersonalBest) { c.Label = "Own best"; c.Color = st.Good; c.State = Attention.Soft; }
                    return c;
                }
                case "best": return new HeroCell { Label = "Best lap", Value = me != null ? LapTime(me.BestLap, b) : null, Sample = "8:88." + Digits(b) };
                case "leader":
                    // practice / qualifying: the first in the list may not have a time yet
                    if (me != null && me.ClassPos == 1 && (snap.IsRace || me.BestLap > 0)) return new HeroCell { Label = "Gap leader", Value = "P1", Sample = GapSample(b, snap) };
                    return Gap("Gap leader", b, snap, me != null ? me.GapToClassLeader : null, me != null ? me.LapsDown : 0);
                case "ahead": return Gap("Gap ahead", b, snap, me != null ? me.Interval : null, me != null ? me.IntervalLaps : 0);
                case "behind":
                {
                    int i = me != null && mine != null ? mine.Cars.IndexOf(me) : -1;
                    var next = i >= 0 && i + 1 < mine.Cars.Count ? mine.Cars[i + 1] : null;
                    return Gap("Gap behind", b, snap, next != null ? next.Interval : null, next != null ? next.IntervalLaps : 0);
                }
                case "tracktemp": return new HeroCell { Label = "Track", Value = snap.Car != null ? HeaderBar.Text(b, snap) : null, Sample = TempSample(b.Format) };
                case "airtemp": return new HeroCell { Label = "Air", Value = snap.Car != null ? HeaderBar.Text(b, snap) : null, Sample = TempSample(b.Format) };
                case "humidity": return new HeroCell { Label = "Humidity", Value = Text(b, snap), Sample = b.Format == "0" ? "100%" : "100.0%" };
                case "sof":
                {
                    string v = Text(b, snap);
                    return new HeroCell { Label = "SOF", Value = v != null && v.StartsWith("SOF ") ? v.Substring(4) : v, Sample = b.Format == "full" ? "8888" : b.Format == "k0" ? "88k" : "8.8k" };
                }
                case "cars": return new HeroCell { Label = "Cars", Value = snap.Cars.Count > 0 ? HeaderBar.Text(b, snap) : null, Sample = b.Format == "total" ? "88" : "88/88" };
                default: return null;
            }
        }

        /// <summary>
        /// Your own lap (the header bar has the leader's) and the length of the race as the header bar shows it. Only in a
        /// race: qualifying counts its laps without the out lap, "3/2" would say nothing.
        /// </summary>
        static HeroCell Lap(ColumnConfig b, PanelContext ctx)
        {
            var snap = ctx.Snap;
            int lap = snap.Player != null ? snap.Player.Lap : -1;
            bool both = b.Format != "current" && snap.IsRace, fixedLaps = snap.TotalLaps > 0;
            string v = null;
            if (lap >= 0)
            {
                v = (both && fixedLaps ? Math.Min(lap, snap.TotalLaps) : lap).ToString();   // after the finish iRacing counts on
                if (both && fixedLaps) v += "/" + snap.TotalLaps;
                else if (both && snap.EstTotalLaps > 0) v += "/≈" + Fmt.Num(snap.EstTotalLaps, "0.0");
            }
            int most = Math.Max(lap, both ? Math.Max(snap.TotalLaps, (int)Math.Ceiling(snap.EstTotalLaps)) : 0);
            string digits = new string('8', (int)ctx.Memory.Keep("lap digits", Math.Max(2, most.ToString().Length)));
            return new HeroCell { Label = "Lap", Value = v, Sample = !both ? digits : fixedLaps ? digits + "/" + digits : digits + "/≈" + digits + ".8" };
        }

        /// <summary>The session time in the formats of the header bar.</summary>
        static HeroCell Time(ColumnConfig b, PanelContext ctx)
        {
            var snap = ctx.Snap;
            double total = snap.TimeTotal, left = snap.TimeRemain;
            // the time is up and the last lap is on: that is 0:00, not "no time limit"
            if (left < 0 && total > 0 && snap.State >= SessionState.Racing) left = 0;
            bool elapsed = b.Format == "elapsed_total" && total > 0, both = b.Format != "remain" && total > 0;
            string of = both ? "/" + Fmt.Short(total) : "";
            double hours = ctx.Memory.Keep("session time", (float)Math.Max(total, left)) / 3600;
            return new HeroCell
            {
                Label = elapsed ? "Time" : "Time left",
                Value = left < 0 ? null : Fmt.Clock(elapsed ? Math.Max(0, total - left) : left) + of,
                Sample = (hours >= 10 ? "88:88:88" : hours >= 1 ? "8:88:88" : "88:88") + Eights(of),
            };
        }

        static HeroCell Gap(string label, ColumnConfig b, RaceSnapshot snap, double? gap, int laps)
        {
            return new HeroCell
            {
                Label = label, Sample = GapSample(b, snap),
                Value = snap.IsRace && laps > 0 ? "+" + laps + "L" : gap.HasValue ? StandingsWidget.GapText(gap.Value, Digits(b).Length, snap.IsRace) : null,
            };
        }

        // from a minute on a gap reads like a lap time
        static string GapSample(ColumnConfig b, RaceSnapshot snap) { return (snap.IsRace ? "8:88." : "+188.") + Digits(b); }

        static string TempSample(string f)
        {
            switch (f)
            {
                case "C0": return "88°C";
                case "F1": return "188.8°F";
                case "F0": return "188°F";
                case "CF": return "88.8°C 188.8°F";
                case "FC": return "188.8°F 88.8°C";
                default: return "88.8°C";
            }
        }

        static string Text(ColumnConfig b, RaceSnapshot snap) { string v = HeaderBar.Text(b, snap); return string.IsNullOrEmpty(v) ? null : v; }
        static string LapTime(double seconds, ColumnConfig b) { return seconds > 0 ? Fmt.Lap(seconds, Digits(b).Length) : null; }
        static string Digits(ColumnConfig b) { return new string('8', b.Format == "3" ? 3 : b.Format == "2" ? 2 : 1); }
        static string Eights(string text) { return new string(text.Select(ch => char.IsDigit(ch) ? '8' : ch).ToArray()); }
        /// <summary>Fuel and laps left are cut, as in the Fuel calculator: a rounded value must never leave you short.</summary>
        static string Cut(double v) { return Fmt.Num(Math.Floor(Math.Round(Math.Max(0, v) * 10, 3)) / 10, "0.0"); }
    }
}
