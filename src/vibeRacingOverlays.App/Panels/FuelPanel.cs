using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>The Fuel calculator in the styles Klasse and Focus: big values, a bar and a row per estimate.</summary>
    public sealed partial class FuelWidget
    {
        sealed class EstimateRow { public string Name; public double PerLap; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            race = snap.IsRace;
            ctx.Flash = FlashNow;
            var st = ctx.Style;
            // the estimates change once a lap (AtLine, see Draw); level, laps and pit stay live
            FuelInfo live = snap.Fuel, f = live.AtLine ?? live;

            HeaderBlock header = null;
            if (s.ShowHeader)
            {
                bool real = s.Clock == ClockSource.RealTime;
                string clock = real ? DateTime.Now.ToString("HH:mm") : TimeSpan.FromSeconds(snap.TimeOfDay).ToString(@"hh\:mm");
                header = new HeaderBlock(new[] { new HeaderItem { Value = "Fuel" }, new HeaderItem { Label = real ? "Clock" : "Sim", Value = clock, Right = true } });
            }

            var cells = s.Values.Where(v => v.Enabled).Select(v => Hero(v.Key, live, f, st)).Where(c => c != null).ToList();
            BarBlock bar = null;
            double need = live.Need(Avg(live)) + (Avg(live) > 0 ? s.Margin : 0);
            if (s.ShowBar) bar = new BarBlock(need > 0 ? (float)(live.Level / need) : live.MaxFuel > 0 ? live.Level / live.MaxFuel : 0, need > live.Level ? st.Warn : st.Good);

            var table = new Table { Cell = (p, col, item, x, y, w, h, me) => DrawEstimate(p, col, (EstimateRow)item, f, x, y, w, h) };
            var rows = Estimates(f).Select(e => new EstimateRow { Name = e.Name, PerLap = e.PerLap }).ToList();
            float name = ctx.Memory.Keep("estimates", rows.Select(r => Metrics.Em(r.Name)).DefaultIfEmpty(0).Max());
            table.Columns.Add(new Column { Key = "name", Align = Align.Left, IsName = true, Width = m => name * m.T + 1 });
            foreach (var c in s.EstimateColumns)
            {
                if (!c.Enabled) continue;
                string title = c.Key == "per" ? "L/lap" : c.Key == "laps" ? "Laps" : c.Key == "refuel" ? "Refuel" : c.Key == "stops" ? "Stops" : "At end";
                string sample = c.Key == "per" ? "88.88" : c.Key == "stops" ? "8" : "188.8";
                bool key = c.Key == "refuel";
                table.Columns.Add(new Column { Key = c.Key, Title = title, IsKey = key, Width = m => m.Width(sample, key ? m.S.KeySize : 1) });
            }

            Stack Rows()
            {
                var t = new Stack();
                if (rows.Count == 0) return t;
                if (table.Columns.Count > 1) t.Add(new TitlesBlock(table) { Grow = 0.3f });
                for (int i = 0; i < rows.Count; i++) t.Add(new RowBlock(table, rows[i], i, i == rows.Count - 1));
                return t;
            }
            Stack Plan(int columns, bool side)
            {
                var root = new Stack();
                if (header != null) root.Add(header);
                if (side) root.Add(new Side(new Stack().Add(new HeroBlock(cells, columns)), Rows()));
                else if (cells.Count > 0) root.Add(new HeroBlock(cells, columns));
                if (bar != null) root.Add(bar);
                if (!side) root.Blocks.AddRange(Rows().Blocks);
                return root;
            }
            // the first is for Fit to content; an own size takes the one with the biggest text
            var plans = new List<Stack> { Plan(Math.Max(1, cells.Count), false) };
            if (cells.Count > 2) plans.Add(Plan(2, false));
            if (cells.Count > 0 && rows.Count > 0)
            {
                plans.Add(Plan(cells.Count, true));
                if (cells.Count > 2) plans.Add(Plan(2, true));
                if (cells.Count > 1) plans.Add(Plan(1, true));
            }
            return plans;
        }

        // litres to add and laps still to drive are rounded up, laps on this fuel and fuel left are cut: a rounded value
        // must never leave you short (all styles; the small rounding first: 47.0000001 is 47)
        static string Up(double v, int decimals = 1) { double k = Math.Pow(10, decimals); return Fmt.Num(Math.Ceiling(Math.Round(v * k, 3)) / k, decimals == 2 ? "0.00" : "0.0"); }
        static string Cut(double v, int decimals = 1) { double k = Math.Pow(10, decimals); return Fmt.Num(Math.Floor(Math.Round(Math.Max(0, v) * k, 3)) / k, decimals == 2 ? "0.00" : "0.0"); }

        HeroCell Hero(string key, FuelInfo live, FuelInfo f, StyleTokens st)
        {
            double avg = Avg(live);
            switch (key)
            {
                case "level": return new HeroCell { Label = "Fuel", Value = Cut(live.Level), Sample = "188.8" };
                case "refuel":
                    double refuel = RefuelAmount(s, live, race);   // also what the hotkey sends to iRacing
                    bool known = !double.IsNaN(refuel);
                    return new HeroCell { Label = "Refuel", Value = known ? Up(refuel) : "-", Sample = "188.8", IsKey = true, Color = !known ? st.Quiet : refuel > 0 ? st.Warn : st.Good };
                case "race": return new HeroCell { Label = "Race laps", Value = live.LapsToGo >= 0 ? Up(live.LapsToGo) : "-", Sample = "188.8" };
                case "pit":
                    // off / stop needed / box within 2 laps / box now: the same limits as DrawPit in Classic
                    var c = new HeroCell { Label = "Laps to pit", Value = "-", Sample = "NOW", Color = st.Quiet };
                    if (avg <= 0 || live.LapsToGo < 0) return c;
                    double left = live.LapsRemaining(avg);
                    if (live.Level >= live.Need(avg) + s.Margin) { c.Value = "OK"; c.Color = st.Good; c.State = Attention.Soft; }
                    else if (left < 1) { c.Value = "NOW"; c.Color = st.Bad; c.State = Attention.Full; }
                    else { c.Value = ((int)left).ToString(); c.Color = st.Warn; c.State = left < 2 ? Attention.Full : Attention.Soft; }
                    return c;
                default: return null;
            }
        }

        void DrawEstimate(Pen p, Column col, EstimateRow r, FuelInfo f, float x, float y, float w, float h)
        {
            var st = p.S;
            bool heavy = !st.KeyOnly || col.IsKey;
            if (col.Key == "name") { p.Text(x, y, w, h, r.Name, st.Label, Align.Left, 1, false); return; }
            string v = null;
            uint color = st.KeyOnly ? st.Label : st.Value;
            bool distance = f.LapsToGo >= 0;
            double refuel = f.Refuel(r.PerLap, s.Margin);
            if (r.PerLap <= 0) { if (col.Key == "per") { v = "-"; color = st.Quiet; } }
            else switch (col.Key)
            {
                case "per": v = Fmt.Num(r.PerLap, "0.00"); break;
                case "laps": v = Cut(f.LapsRemaining(r.PerLap)); break;
                case "refuel": if (distance) { v = Up(refuel); color = refuel > 0 ? st.Warn : st.Good; } break;
                // not when the tank size is unknown and fuel is still needed (that would read as 0)
                case "stops": if (distance && (f.MaxFuel > 0 || refuel <= 0)) v = f.StopsNeeded(r.PerLap, s.Margin).ToString(); break;
                // never below 0: what you are short of is the refuel amount; red says you are short
                case "end": if (distance) { double end = f.FuelAtEnd(r.PerLap); v = Cut(end); if (end < 0) color = st.Bad; } break;
            }
            if (v != null) p.Text(x, y, w, h, v, color, Align.Right, col.IsKey ? st.KeySize : 1, heavy);
        }
    }
}
