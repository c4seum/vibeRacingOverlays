using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public enum ClockSource { RealTime, SimTime }

    /// <summary>
    /// Whether the number of pit stops has a column. NextToRefuel (small, above the refuel value) was removed on the
    /// user's wish (2026-10-04): it is only read from older settings and becomes Column (FuelSettings.Normalize).
    /// </summary>
    public enum StopsDisplay { Off, [System.ComponentModel.Browsable(false)] NextToRefuel, Column }

    /// <summary>Classic: big values in a free grid (the original look). Table: header bar, big fuel level and laps, then one row per estimate, like the Relative and Standings.</summary>
    public enum FuelLayout { Classic, Table }

    public sealed class FuelSettings : WidgetSettings, INormalizable, IItemLists
    {
        public override string TypeName { get { return "Fuel calculator"; } }
        // the rows of the Table layout are 0.58 x the size of the big values
        [System.Text.Json.Serialization.JsonIgnore]
        public override double ClassicTextSize { get { return FontSize * 0.58; } }

        // Classic keeps the look of existing widgets; the Default preset uses Table (DEVELOPMENT.md, "Changing a widget")
        [Setting("Layout", ClassicOnly = true, Group = "Content", Order = 1, Tooltip = "Table: in the style of the Relative and Standings (header bar, big fuel level and laps, a row per estimate). Classic: the original free layout.")]
        public FuelLayout Layout { get; set; } = FuelLayout.Classic;

        [Setting("Safety margin (L)", Group = "Content", Min = 0, Max = 5, Step = 0.1, Order = 4, Tooltip = "Extra litres added to the refuel amount, so you don't run dry on the last lap")] public double Margin { get; set; } = 0.5;
        // off keeps the old behaviour of existing widgets; the Default preset has it on (DEVELOPMENT.md, "Changing a widget")
        [Setting("Race: practice / qualifying average", Group = "Estimates", Order = 0, Tooltip = "In a race, until your first race lap is done (on the grid, the pace lap and lap 1), the Average row uses your average of practice and qualifying with this car on this track. The race average starts at the green, so the pace lap is not in it")]
        public bool UsePreviousSessions { get; set; } = false;
        [Setting("Custom per lap (0 = average)", Group = "Estimates", Min = 0, Max = 20, Step = 0.01, Order = 6, Tooltip = "Your own fuel use per lap for the Custom row (a fuel saving target). 0 uses your average")] public double CustomPerLap { get; set; } = 0;
        [Setting("Show header bar", Group = "Header bar", Order = 0, Tooltip = "The bar at the top with the title and the clock (Classic style: only in the Table layout). Hotkey confirmations show here for 2 s; without the bar they show over the big values")]
        public bool ShowHeader { get; set; } = true;
        [Setting("Clock", Group = "Content", Order = 2, Tooltip = "Real time (the clock of your PC) or the time of day in the sim")] public ClockSource Clock { get; set; } = ClockSource.RealTime;
        [Setting("Laps for 'Last N' average", Group = "Estimates", Min = 2, Max = 50, Order = 3, Tooltip = "How many of your last valid laps the 'Last N' row averages")] public int LastNLaps { get; set; } = 5;

        /// <summary>The estimate rows: order and on / off (user's wish, 2026-10-27; the editor's list in the Estimates card).</summary>
        public List<ColumnConfig> EstimateRows { get; set; } = DefaultEstimateRows();

        public static readonly IReadOnlyList<ColumnDef> AvailableEstimates = new[]
        {
            new ColumnDef("avg", "Average", "", 0, true, Align.Left),
            new ColumnDef("last", "Last", "", 0, true, Align.Left),
            new ColumnDef("lastn", "Last N laps", "", 0, false, Align.Left),
            new ColumnDef("stint", "Stint average", "", 0, false, Align.Left),
            new ColumnDef("custom", "Custom", "", 0, true, Align.Left),
        };

        static List<ColumnConfig> DefaultEstimateRows() { return ItemList.Complete(null, AvailableEstimates); }

        // ---- Klasse and Focus: the big values, the bar and the columns are yours to choose

        [Setting("Fuel bar", Group = "Content", PanelOnly = true, Order = 5, Tooltip = "A bar that shows how much of the fuel you need for the rest of the race is in the tank")]
        public bool ShowBar { get; set; } = false;

        // the only setting that lets the app change something in iRacing: off everywhere, also in the Default preset
        [Setting("Send refuel to iRacing", Group = "Content", Order = 6, Tooltip = "Lets the hotkey \"Send refuel to iRacing\" (Hotkeys menu) set the fuel amount in iRacing's pit menu. It sends the Refuel amount for your average, in whole litres rounded up and at most a full tank, and switches refuelling on. Only when you press the hotkey, sit in the car and this widget is on screen; the widget then shows whether iRacing took it over. Nothing else in iRacing is changed")]
        public bool SendToPitMenu { get; set; } = false;

        /// <summary>The big values: order and on / off.</summary>
        public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            new ColumnDef("level", "Fuel level", "", 0, true, Align.Left),
            new ColumnDef("refuel", "Refuel", "", 0, true, Align.Left),
            new ColumnDef("race", "Race laps", "", 0, true, Align.Left),
            new ColumnDef("pit", "Laps to pit", "", 0, true, Align.Left),
        };

        /// <summary>The columns of the estimate rows: order and on / off.</summary>
        public List<ColumnConfig> EstimateColumns { get; set; } = ItemList.Complete(null, AvailableEstimateColumns);

        public static readonly IReadOnlyList<ColumnDef> AvailableEstimateColumns = new[]
        {
            new ColumnDef("per", "Fuel per lap", "", 0, true, Align.Right),
            new ColumnDef("laps", "Laps left", "", 0, true, Align.Right),
            new ColumnDef("refuel", "Refuel amount", "", 0, true, Align.Right),
            new ColumnDef("stops", "Pit stops", "", 0, true, Align.Right),
            new ColumnDef("end", "Fuel at the end", "", 0, true, Align.Right),
        };

        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                var res = new List<ItemList>();
                if (!IsClassic) res.Add(new ItemList("Content", "Order and on / off of the big values.", AvailableValues, () => Values, v => Values = v));
                res.Add(new ItemList("Estimates", "Order and on / off of the rows.", AvailableEstimates, () => EstimateRows, v => EstimateRows = v));
                if (!IsClassic) res.Add(new ItemList("Columns", "Order and on / off of the columns. Widths follow the content.", AvailableEstimateColumns, () => EstimateColumns, v => EstimateColumns = v));
                return res;
            }
        }

        public override void SetStyle(Panels.WidgetStyle style, double px = 1)
        {
            // the Classic setting for stops is an item in the column list here
            if (IsClassic && style != Panels.WidgetStyle.Classic) EstimateColumns.First(c => c.Key == "stops").Enabled = Stops != StopsDisplay.Off;
            base.SetStyle(style, px);
        }

        // the on / off switches of before the list: only read from older files and presets, then turned into EstimateRows (Normalize)
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] public bool? ShowLast { get; set; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] public bool? ShowCustom { get; set; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] public bool? ShowLastN { get; set; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] public bool? ShowStint { get; set; }

        /// <summary>Whether an estimate row is on.</summary>
        public bool Shows(string key) { var r = EstimateRows.FirstOrDefault(x => x.Key == key); return r != null && r.Enabled; }
        [Setting("Stops", ClassicOnly = true, Group = "Content", Order = 3, Tooltip = "Pit stops needed to finish (0 = you make it without refuelling): the refuel amount divided by the tank capacity, rounded up. "
            + "Column: a column of its own.")]
        public StopsDisplay Stops { get; set; } = StopsDisplay.Column;

        // "next to refuel" is gone: widgets that used it (it was the default) keep seeing their stops, in a column
        public void Normalize()
        {
            if (Stops == StopsDisplay.NextToRefuel) Stops = StopsDisplay.Column;
            // older files: the switches become the list, in the fixed order of before (Average was always on)
            if (ShowLast != null || ShowCustom != null || ShowLastN != null || ShowStint != null)
            {
                EstimateRows = new List<ColumnConfig>
                {
                    new ColumnConfig { Key = "avg", Enabled = true },
                    new ColumnConfig { Key = "last", Enabled = ShowLast ?? true },
                    new ColumnConfig { Key = "lastn", Enabled = ShowLastN ?? false },
                    new ColumnConfig { Key = "stint", Enabled = ShowStint ?? false },
                    new ColumnConfig { Key = "custom", Enabled = ShowCustom ?? true },
                };
                ShowLast = ShowCustom = ShowLastN = ShowStint = null;
            }
            EstimateRows = ItemList.Complete(EstimateRows, AvailableEstimates);
            Values = ItemList.Complete(Values, AvailableValues);
            EstimateColumns = ItemList.Complete(EstimateColumns, AvailableEstimateColumns);
        }

        [Setting("Value font size", ClassicOnly = true, Group = "Text & size", Min = 12, Max = 40, Order = 3, Tooltip = "Size of the big values; the rest of the widget scales with it (Table: 24 gives the rows the size of the Relative's 14).")] public double FontSize { get; set; } = 24;
        [Setting("Background (classic)", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 1, Tooltip = "Background of the Classic layout")] public string BackgroundColor { get; set; } = "#FF2B2B2B";
        // Table layout: the same colours as the Relative (these defaults are what Table drew before they were settings)
        [Setting("Header background", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 2, Tooltip = "Table layout")] public string HeaderColor { get; set; } = "#FF1C1C1C";
        [Setting("Row background", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 3, Tooltip = "Table layout")] public string RowColor { get; set; } = "#FF1E1E1E";
        [Setting("Alternate row", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 4, Tooltip = "Table layout")] public string RowAltColor { get; set; } = "#FF282828";
        [Setting("Average color", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 10, Tooltip = "Colour of the Average row (and its label)")] public string AvgColor { get; set; } = "#FF8FA8F0";
        [Setting("Last color", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 11, Tooltip = "Colour of the Last row")] public string LastColor { get; set; } = "#FFF0C36A";
        [Setting("Custom color", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 14, Tooltip = "Colour of the Custom row")] public string CustomColor { get; set; } = "#FF7ED67E";
        [Setting("Last N color", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 12, Tooltip = "Colour of the 'Last N' row")] public string LastNColor { get; set; } = "#FFD99AF0";
        [Setting("Stint color", ClassicOnly = true, Group = "Colors", IsColor = true, Order = 13, Tooltip = "Colour of the Stint row")] public string StintColor { get; set; } = "#FF6FD3D8";

        public FuelSettings() { Title = "Fuel calculator"; RefreshHz = 4; Show = ShowWhen.InCar; }
    }

    public sealed partial class FuelWidget : Widget
    {
        const uint White = 0xFFFFFFFF, Red = 0xFFE8433A, Yellow = 0xFFF2C318;
        readonly FuelSettings s;
        float stopsX, stopsW;   // the optional stops column (width 0 = no column)

        public FuelWidget(FuelSettings s) : base(s) { this.s = s; }

        static string flashText;
        static DateTime flashUntil;

        /// <summary>A short confirmation of a hotkey (custom per lap set, averages reset), shown 2 s in the widget's header.</summary>
        public static void Flash(string text, double seconds = 2) { flashText = text; flashUntil = DateTime.UtcNow.AddSeconds(seconds); }

        static string FlashNow { get { return DateTime.UtcNow < flashUntil ? flashText : null; } }

        bool race;   // the session being drawn is a race (practice / qualifying averages only stand in there)

        /// <summary>
        /// The average the estimates use: the measured one, or in a race that has no lap of its own yet (the grid, the
        /// pace lap, lap 1) the practice / qualifying average when the widget asks for it. previous = that one is used.
        /// </summary>
        public static double Average(FuelSettings s, FuelInfo f, bool race, out bool previous)
        {
            previous = false;
            if (f.AvgPerLap > 0) return f.AvgPerLap;
            if (race && s.UsePreviousSessions && f.PreviousAvgPerLap > 0) { previous = true; return f.PreviousAvgPerLap; }
            return 0;
        }

        /// <summary>The refuel amount for the average as the widget shows it (taken at the last line crossing); NaN = not known yet.</summary>
        public static double RefuelAmount(FuelSettings s, FuelInfo fuel, bool race)
        {
            var f = fuel.AtLine ?? fuel;
            bool previous;
            double avg = Average(s, f, race, out previous);
            return avg > 0 && f.LapsToGo >= 0 ? f.Refuel(avg, s.Margin) : double.NaN;
        }

        double Avg(FuelInfo f) { bool p; return Average(s, f, race, out p); }

        string AvgName(FuelInfo f) { bool p; Average(s, f, race, out p); return p ? "Average (P/Q)" : "Average"; }

        public override void Draw(DisplayList dl, RaceSnapshot snap)
        {
            race = snap.IsRace;
            if (s.Layout == FuelLayout.Table) { DrawTable(dl, snap); return; }
            var f = snap.Fuel;
            float big = (float)s.FontSize, label = big * 0.46f;
            float pad = big * 0.42f;
            // columns are 3.3x the value size (the original look); wider fonts (Orbitron, mono) get the room their values and labels need
            float need = Math.Max(dl.Measure("88.88", big), new[] { "Laps in Race", "Laps Remain", "Fuel at End", "Clock 24h" }.Max(t => dl.Measure(t, label)));
            float colW = Math.Max(big * 3.3f, need + big * 0.5f);
            float lblH = label * 1.35f, valH = big * 1.2f, block = lblH + valH + big * 0.25f;
            int rows = 1 + s.EstimateRows.Count(r => r.Enabled);
            // optional stops column between "Refuel" and "Fuel at End" (narrower: it only holds a small number)
            stopsW = s.Stops == StopsDisplay.Column ? colW * 0.6f : 0;
            stopsX = pad + colW * 3;
            float width = pad * 2 + colW * 4 + stopsW, height = pad + block * rows;

            dl.Rect(0, 0, width, height, Bg(Argb.Parse(s.BackgroundColor)), 6);
            float[] x = { pad, pad + colW, pad + colW * 2, pad + colW * 3 + stopsW };
            float y = pad * 0.6f;

            // top row: level, laps to go, pit indicator, clock
            dl.Text(x[0], y, colW, lblH, "Fuel Level", label, White);
            dl.Text(x[0], y + lblH, colW, valH, Fmt.Num(f.Level, "0.00"), big, White);
            dl.Text(x[1], y, colW, lblH, "Laps in Race", label, White);
            dl.Text(x[1], y + lblH, colW, valH, f.LapsToGo >= 0 ? Fmt.Num(f.LapsToGo, "0.0") : "-", big, White);
            DrawPit(dl, f, x[2] + colW * 0.12f, y + lblH * 0.4f, colW * 0.62f, valH * 0.8f, label * 1.15f);
            dl.Text(x[3], y, colW, lblH, s.Clock == ClockSource.RealTime ? "Clock 24h" : "Sim time", label, White);
            string clock = s.Clock == ClockSource.RealTime ? DateTime.Now.ToString("HH:mm") : TimeSpan.FromSeconds(snap.TimeOfDay).ToString(@"hh\:mm");
            dl.Text(x[3], y + lblH, colW, valH, clock, big, White);
            y += block;

            // the per-lap rows use the values from the last line crossing (or pit exit): they change once a lap,
            // not with every drop of fuel; level, laps in race and the pit indicator above stay live
            f = f.AtLine ?? f;
            // in the user's order; the first row carries the column labels
            bool firstRow = true;
            foreach (var r in Estimates(f))
            {
                DrawRow(dl, f, r.Name, r.PerLap, r.Color, x, y, colW, lblH, valH, label, big, firstRow);
                firstRow = false;
                y += block;
            }

            // a hotkey confirmation over the top label row (Classic has no header bar), up to the clock label, which stays
            string flash = FlashNow;
            if (flash != null)
            {
                dl.Rect(0, 0, x[3] - pad * 0.5f, lblH + pad, Bg(Argb.Parse(s.BackgroundColor)), 6);
                dl.Text(pad, pad * 0.3f, x[3] - pad * 2, lblH + pad * 0.4f, flash, label * 1.25f, Yellow);
            }

            dl.Width = width;
            dl.Height = height;
        }

        void DrawRow(DisplayList dl, FuelInfo f, string name, double perLap, uint color, float[] x, float y, float colW, float lblH, float valH, float label, float big, bool headers)
        {
            dl.Text(x[0], y, colW, lblH, name, label, color);
            if (headers)
            {
                dl.Text(x[1], y, colW, lblH, "Laps Remain", label, color);
                dl.Text(x[2], y, colW, lblH, "Refuel", label, color);
                if (stopsW > 0) dl.Text(stopsX, y, stopsW, lblH, "Stops", label, color);
                dl.Text(x[3], y, colW, lblH, "Fuel at End", label, color);
            }
            float vy = y + lblH;
            if (perLap <= 0)
            {
                dl.Text(x[0], vy, colW, valH, "-", big, color);
                return;
            }
            dl.Text(x[0], vy, colW, valH, Fmt.Num(perLap, "0.00"), big, color);
            dl.Text(x[1], vy, colW, valH, Fmt.Num(f.LapsRemaining(perLap), "0.00"), big, color);
            if (f.LapsToGo >= 0)
            {
                dl.Text(x[2], vy, colW, valH, Fmt.Num(f.Refuel(perLap, s.Margin), "0.00"), big, color);
                int stops = f.StopsNeeded(perLap, s.Margin);
                // "0 stops" too; but not when the tank size is unknown and fuel is still needed (that would read as 0)
                bool known = f.MaxFuel > 0 || f.Refuel(perLap, s.Margin) <= 0;
                if (known && s.Stops == StopsDisplay.Column)
                    dl.Text(stopsX, vy, stopsW, valH, stops.ToString(), big, color);
                double end = f.FuelAtEnd(perLap);
                // never below 0: what you are short of is the refuel amount; red says you are short
                dl.Text(x[3], vy, colW, valH, Fmt.Num(Math.Max(0, end), "0.00"), big, end < 0 ? Red : color);
            }
        }

        // ---------------------------------------------------------------- Table layout (like the Relative and Standings)

        const uint Dim = 0xFF9A9A9A;

        /// <summary>The estimates shown, in the user's order: name, fuel per lap, colour.</summary>
        List<(string Name, double PerLap, uint Color)> Estimates(FuelInfo f)
        {
            var list = new List<(string Name, double PerLap, uint Color)>();
            foreach (var r in s.EstimateRows)
            {
                if (!r.Enabled) continue;
                switch (r.Key)
                {
                    case "avg": list.Add((AvgName(f), Avg(f), Argb.Parse(s.AvgColor))); break;
                    case "last": list.Add(("Last", f.LastPerLap, Argb.Parse(s.LastColor))); break;
                    case "lastn":
                        // "Last 3/5 avg" while there aren't n valid laps yet
                        int n = Math.Max(2, s.LastNLaps), have = Math.Min(n, f.Laps.Length);
                        list.Add(("Last " + (have > 0 && have < n ? have + "/" : "") + n + " avg", f.AverageOfLast(n), Argb.Parse(s.LastNColor)));
                        break;
                    // "Stint avg (4)": number of valid laps since the last pit stop
                    case "stint": list.Add(("Stint avg" + (f.StintValidLaps > 0 ? " (" + f.StintValidLaps + ")" : ""), f.StintAvgPerLap, Argb.Parse(s.StintColor))); break;
                    case "custom": list.Add((s.CustomPerLap > 0 ? "Custom" : "Custom (avg)", s.CustomPerLap > 0 ? s.CustomPerLap : Math.Round(Avg(f), 2), Argb.Parse(s.CustomColor))); break;
                }
            }
            return list;
        }

        /// <summary>
        /// Header bar (title and clock), a band with the fuel level and laps in race big and the pit indicator, column
        /// titles, then a row per estimate with a colour bar. One rounded shape, like the Relative and Standings.
        /// "Value font size" scales it all: the rows are 0.58x (24 = the Relative's 14).
        /// </summary>
        void DrawTable(DisplayList dl, RaceSnapshot snap)
        {
            var live = snap.Fuel;
            var f = live.AtLine ?? live;   // estimates change once a lap (see Draw); level, laps and pit stay live
            float fs = (float)s.FontSize * 0.58f, small = fs * 0.75f;
            float rh = (float)Math.Round(fs * 1.8f), hh = rh + 2, sp = (float)Math.Round(fs * 0.7f), pad = 8;
            float heroFs = fs * 1.9f, heroLbl = fs * 0.7f;
            var rows = Estimates(f);
            bool stopsCol = s.Stops != StopsDisplay.Off;
            // measured widths get 2 px of slack: text is placed on whole pixels and must never be cut off by a hair
            Func<string, float, float> M = (t, size) => dl.Measure(t, size) + 2;

            // columns: colour bar | name | L/lap | laps | refuel | (stops) | at end
            float num = Math.Max(M("188.88", fs), M("REFUEL", small));
            var w = new List<float> { 4, rows.Select(r => M(r.Name, fs)).DefaultIfEmpty(M("Average", fs)).Max(), num, num, num };
            if (stopsCol) w.Add(Math.Max(M("8", fs), M("STOPS", small)));
            w.Add(Math.Max(M("-188.88", fs), M("AT END", small)));
            var x = new float[w.Count];
            for (int i = 1; i < w.Count; i++) x[i] = x[i - 1] + w[i - 1] + sp;
            float width = x[w.Count - 1] + w[w.Count - 1] + pad;

            string level = Fmt.Num(live.Level, "0.00"), laps = live.LapsToGo >= 0 ? Fmt.Num(live.LapsToGo, "0.0") : "-";
            float levelW = Math.Max(M("188.88", heroFs), M("FUEL LEVEL", heroLbl)), lapsW = Math.Max(M("188.8", heroFs), M("LAPS IN RACE", heroLbl));
            float pitW = dl.Measure("PIT", fs) + fs * 1.4f, pitH = rh * 0.85f;
            width = Math.Max(width, pad + levelW + fs * 1.5f + lapsW + fs * 1.5f + pitW + pad);

            // header bar: title, clock
            float y = 0;
            string flashed = FlashNow;
            if (s.ShowHeader)
            {
                dl.Rect(0, y, width, hh, Bg(Argb.Parse(s.HeaderColor)));
                dl.Text(pad, y, width / 2, hh, "FUEL", fs, White);
                string clock = s.Clock == ClockSource.RealTime ? DateTime.Now.ToString("HH:mm") : TimeSpan.FromSeconds(snap.TimeOfDay).ToString(@"hh\:mm");
                float clockW = M("88:88", fs);
                dl.Text(width - pad - clockW, y, clockW, hh, clock, fs, White, Align.Right);
                float fuelW = dl.Measure("FUEL", fs) + fs;
                // the clock label always stays; a hotkey confirmation shows for 2 s in the space between the title and the label
                string clockLbl = s.Clock == ClockSource.RealTime ? "Clock" : "Sim time";
                float lblW = dl.Measure(clockLbl, small);
                float lblX = width - pad - clockW - fs * 0.6f - lblW;
                dl.Text(lblX, y, lblW, hh, clockLbl, small, Dim, Align.Right);
                if (flashed != null) dl.Text(pad + fuelW, y, lblX - fs * 0.6f - pad - fuelW, hh, flashed, fs, Yellow);
                y += hh;
            }

            // big band: fuel level, laps in race, pit indicator
            float lblH = heroLbl * 1.5f, valH = heroFs * 1.15f, heroH = lblH + valH + 6;
            dl.Rect(0, y, width, heroH, Bg(Argb.Parse(s.RowColor)));
            float hx = pad + 2;
            // no header bar: a hotkey confirmation takes the place of the labels of the band for 2 s
            bool flashInBand = !s.ShowHeader && flashed != null;
            if (!flashInBand) dl.Text(hx, y + 3, levelW, lblH, "FUEL LEVEL", heroLbl, Dim);
            dl.Text(hx, y + 3 + lblH, levelW, valH, level, heroFs, White);
            hx += levelW + fs * 1.5f;
            if (!flashInBand) dl.Text(hx, y + 3, lapsW, lblH, "LAPS IN RACE", heroLbl, Dim);
            dl.Text(hx, y + 3 + lblH, lapsW, valH, laps, heroFs, White);
            DrawPit(dl, live, width - pad - pitW, y + (heroH - pitH) / 2, pitW, pitH, fs);
            if (flashInBand) dl.Text(pad + 2, y + 2, width - pad * 2 - pitW - fs * 0.5f, lblH + 1, flashed, heroLbl * 1.25f, Yellow);
            y += heroH;

            // column titles
            dl.Rect(0, y, width, rh, Bg(Argb.Parse(s.HeaderColor)));
            var titles = new List<string> { "", "", "L/LAP", "LAPS", "REFUEL" };
            if (stopsCol) titles.Add("STOPS");
            titles.Add("AT END");
            for (int i = 2; i < titles.Count; i++) dl.Text(x[i], y, w[i], rh, titles[i], small, Dim, Align.Right);
            y += rh;

            // a row per estimate
            for (int r = 0; r < rows.Count; r++)
            {
                var (name, perLap, color) = rows[r];
                dl.Rect(0, y, width, rh, Bg(Argb.Parse(r % 2 == 1 ? s.RowAltColor : s.RowColor)));
                dl.Rect(x[0], y + 2, w[0], rh - 4, color);
                dl.Text(x[1], y, w[1], rh, name, fs, color);
                if (perLap > 0)
                {
                    int c = 2;
                    dl.Text(x[c], y, w[c], rh, Fmt.Num(perLap, "0.00"), fs, White, Align.Right); c++;
                    dl.Text(x[c], y, w[c], rh, Fmt.Num(f.LapsRemaining(perLap), "0.00"), fs, White, Align.Right); c++;
                    if (f.LapsToGo >= 0)
                    {
                        dl.Text(x[c], y, w[c], rh, Fmt.Num(f.Refuel(perLap, s.Margin), "0.00"), fs, White, Align.Right); c++;
                        if (stopsCol)
                        {
                            // not when the tank size is unknown and fuel is still needed (that would read as 0)
                            bool known = f.MaxFuel > 0 || f.Refuel(perLap, s.Margin) <= 0;
                            if (known) dl.Text(x[c], y, w[c], rh, f.StopsNeeded(perLap, s.Margin).ToString(), fs, White, Align.Right);
                            c++;
                        }
                        double end = f.FuelAtEnd(perLap);
                        // never below 0: what you are short of is the refuel amount; red says you are short
                        dl.Text(x[c], y, w[c], rh, Fmt.Num(Math.Max(0, end), "0.00"), fs, end < 0 ? Red : White, Align.Right);
                    }
                }
                else dl.Text(x[2], y, w[2], rh, "-", fs, Dim, Align.Right);
                y += rh;
            }

            dl.Width = width;
            dl.Height = y;
            dl.RoundCorners(6);
        }

        void DrawPit(DisplayList dl, FuelInfo f, float x, float y, float w, float h, float size)
        {
            // off / stop needed / box within 2 laps / box now
            int state = 0;
            double avg = Avg(f);
            if (avg > 0 && f.LapsToGo >= 0 && f.Level < f.Need(avg) + s.Margin)
            {
                double left = f.LapsRemaining(avg);
                state = left < 1 ? 3 : left < 2 ? 2 : 1;
            }
            switch (state)
            {
                case 3: dl.Badge(x, y, w, h, "PIT", size, Red, White); break;
                case 2: dl.Badge(x, y, w, h, "PIT", size, Yellow, 0xFF000000); break;
                case 1:
                    dl.Rect(x, y, w, h, 0x40F2C318, 3);
                    dl.Text(x, y, w, h, "PIT", size, Yellow, Align.Center);
                    break;
                default:
                    dl.Rect(x, y, w, h, 0x30FFFFFF, 3);
                    dl.Text(x, y, w, h, "PIT", size, 0xFF6A6A6A, Align.Center);
                    break;
            }
        }
    }
}
