using System.IO;
using System.Text;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// --layout-check: draws every widget type in Klasse and Focus with everything on, the defaults and almost nothing on,
    /// in the demo sessions, fonts and Windows scales, at the size of the content, its smallest size and many boxes.
    /// Checks that text fits its box, doesn't overlap other text or get too small, that nothing sticks out, and that the
    /// same content is there at every size. A new widget type in Widget.Catalog is checked without extra code.
    /// </summary>
    public static class LayoutCheck
    {
        static readonly WidgetFont[] Fonts = { WidgetFont.Lexend, WidgetFont.TitilliumWeb, WidgetFont.Orbitron, WidgetFont.JetBrainsMono, WidgetFont.Rajdhani };

        public static bool Run(string file, string[] only = null)
        {
            var log = new StringBuilder();
            int drawings = 0, errors = 0;
            double ms = 0;
            foreach (var (multi, practice) in new[] { (false, false), (true, false), (false, true), (true, true) })
            foreach (bool events in new[] { false, true })
            {
                var catalog = Widget.Catalog.Where(e => e.Make().DemoEvents == events && (only == null || only.Contains(e.Name, StringComparer.OrdinalIgnoreCase))).ToList();
                if (catalog.Count == 0) continue;
                using var svc = new TelemetryService { Mode = SourceMode.Demo, DemoMultiClass = multi, DemoPractice = practice, DemoEvents = events };
                svc.Start();
                var until = DateTime.UtcNow.AddSeconds(30);
                while (svc.Latest.SessionTime < 600 && DateTime.UtcNow < until) System.Threading.Thread.Sleep(50);
                var snap = svc.Latest;
                Awkward(snap);
                foreach (var entry in catalog)
                foreach (var style in new[] { WidgetStyle.Klasse, WidgetStyle.Focus })
                foreach (var content in new[] { "default", "all", "little" })
                foreach (var font in Fonts)
                foreach (float px in new[] { 1f, 1.25f, 1.5f })
                {
                    if (px != 1 && font != WidgetFont.Lexend) continue;
                    var ws = AppSettings.CloneWidget(Defaults.Preset(entry.Make().GetType()));
                    ws.Style = style;
                    ws.Font = font;
                    if (content != "default") Switch(ws, content == "all");
                    var widget = Widget.Create(ws);
                    widget.Px = px;
                    string name = ws.TypeName + " " + style + " " + content + " " + font + " " + px * 100 + "% " + (multi ? "multi" : "single") + (practice ? " P&Q" : " race");
                    int content0 = -1;

                    void Check(string size)
                    {
                        var dl = new DisplayList();
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        widget.Paint(dl, snap);
                        ms += watch.Elapsed.TotalMilliseconds;
                        drawings++;
                        var s = widget.Size;
                        void Fail(string what) { errors++; if (errors < 400) log.AppendLine(name + " " + size + " -> " + s.Width + "x" + s.Height + " text " + s.TextSize.ToString("0.0") + ": " + what); }
                        int texts = 0;
                        var boxes = new List<(float L, float T, float R, float B, string Text)>();
                        using (TextMeasure.Use(dl.Font))
                        foreach (var op in dl.Ops)
                        {
                            if (op.X < -0.5f || op.Y < -0.5f || op.X + op.W > dl.Width + 0.5f || op.Y + op.H > dl.Height + 0.5f) Fail("outside: " + op.Kind + " " + op.Text + " at " + op.X + "," + op.Y + " " + op.W + "x" + op.H);
                            if (op.Kind != OpKind.Text) continue;
                            texts++;
                            float w = TextMeasure.Measure(op.Text, op.FontSize, op.Bold);
                            if (w > op.W + 0.6f)
                            {
                                if (op.Fit != TextFit.Ellipsis) Fail("doesn't fit: '" + op.Text + "' " + w.ToString("0.0") + " in " + op.W);
                                w = op.W;
                            }
                            if (op.FontSize < StyleTokens.MinLabel * px * 0.8f) Fail("too small: '" + op.Text + "' " + op.FontSize.ToString("0.0"));
                            if (op.FontSize * 0.72f > op.H + 0.5f) Fail("too high: '" + op.Text + "' " + op.FontSize.ToString("0.0") + " in " + op.H);
                            float x = op.Align == Align.Right ? op.X + op.W - w : op.Align == Align.Center ? op.X + (op.W - w) / 2 : op.X;
                            float cap = op.FontSize * 0.72f, y = op.Y + (op.H - cap) / 2;
                            var b = (L: x, T: y, R: x + w, B: y + cap, op.Text);
                            foreach (var o in boxes)
                                if (b.L < o.R - 0.7f && o.L < b.R - 0.7f && b.T < o.B - 0.7f && o.T < b.B - 0.7f) Fail("overlap: '" + b.Text + "' and '" + o.Text + "'");
                            boxes.Add(b);
                        }
                        if (content0 < 0) content0 = texts;
                        else if (texts != content0) Fail("shows " + texts + " texts instead of " + content0);
                        if (ws.SizeMode == SizeMode.Own && (s.Width < ws.Width || s.Height < ws.Height)) Fail("smaller than its box " + ws.Width + "x" + ws.Height);
                    }

                    ws.SizeMode = SizeMode.Fit;
                    foreach (double t in new[] { 11 * px, 15, 21.5, 34 }) { ws.TextSize = t; Check("fit " + t); }
                    ws.TextSize = 15 * px;
                    Check("fit");
                    var fit = widget.Size;
                    ws.SizeMode = SizeMode.Own;
                    void Own(double w, double h) { ws.Width = (int)w; ws.Height = (int)h; Check("own " + ws.Width + "x" + ws.Height); }
                    Own(10, 10);                                   // grows to the smallest size
                    Own(fit.MinWidth, fit.MinHeight);
                    if (widget.Size.Width > fit.MinWidth || widget.Size.Height > fit.MinHeight) { errors++; log.AppendLine(name + ": the smallest size " + fit.MinWidth + "x" + fit.MinHeight + " isn't enough"); }
                    foreach (double fw in new[] { 0.8, 1, 1.13, 1.7, 3 })
                        foreach (double fh in new[] { 0.8, 1, 1.21, 1.9, 3 }) Own(fit.Width * fw, fit.Height * fh);
                }
            }
            log.Insert(0, drawings + " drawings, " + errors + " errors, " + (ms / Math.Max(1, drawings)).ToString("0.000") + " ms each\r\n");
            File.WriteAllText(file, log.ToString());
            return errors == 0;
        }

        /// <summary>Everything on with its widest format, or everything off but the first two.</summary>
        static void Switch(WidgetSettings ws, bool all)
        {
            var lists = new List<(List<ColumnConfig> List, IReadOnlyList<ColumnDef> Defs)>();
            void Table(object o)
            {
                if (o is ITableSettings t) lists.Add((t.Columns, t.AvailableColumns));
                if (o is IHeaderItems h) lists.Add((h.Header, h.AvailableHeader));
                if (o is IItemLists i) lists.AddRange(i.ItemLists.Select(x => (x.Get(), x.Defs)));
            }
            Table(ws);
            if (ws is ISessionProfiles p) { Table(p.Profile(SessionKind.Race)); Table(p.Profile(SessionKind.PracticeQualify)); }
            foreach (var l in lists)
                for (int i = 0; i < l.List.Count; i++)
                {
                    var c = l.List[i];
                    c.Enabled = all || i < 2;
                    var def = l.Defs.First(d => d.Key == c.Key);
                    if (all && def.Formats != null) c.Format = def.Formats.OrderByDescending(f => TextMeasure.Measure(f.Label, 100, true)).First().Key;
                }
            if (ws is StandingsSettings s) s.Race.ShowColumnTitles = s.PracticeQualify.ShowColumnTitles = all;
        }

        /// <summary>The cases a demo race doesn't have: flags, tows, pit cars, laps ahead and behind, long names.</summary>
        static void Awkward(RaceSnapshot snap)
        {
            var cars = snap.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                var c = cars[i];
                switch (i % 12)
                {
                    case 1: c.DriverFlags = Data.Telemetry.SessionFlags.Repair; break;
                    case 2: c.DriverFlags = Data.Telemetry.SessionFlags.Black; break;
                    case 3: c.Towing = true; break;
                    case 4: c.OnPitRoad = true; break;
                    case 5: c.DriverFlags = Data.Telemetry.SessionFlags.Disqualify; break;
                    case 6: c.OutLap = true; break;
                    case 7: c.PitCount = 12; c.LapsDown = 12; c.IntervalLaps = 12; break;
                    case 8: c.Name = "Maximiliaan-Alexander van der Westhuizen Jr"; c.ShortName = "M. van der Westhuizen Jr"; break;
                    case 9: c.Number = "888"; c.PositionsGained = -28; c.IRatingDelta = -188; break;
                    case 10: c.LastIsClassBest = true; break;
                    case 11: c.LastIsPersonalBest = true; c.RelativeLap = -12; c.RelativeTime = -88.8; break;
                }
            }
        }
    }
}
