using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Widgets
{
    public enum SectorReference { [Description("Best lap")] BestLap, [Description("Best sectors")] BestSectors }

    public enum SectorArrangement { [Description("Below each other")] Rows, [Description("Side by side")] Columns }

    public sealed class SectorsSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Sectors"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Compare with", Group = "Content", Order = 1, Tooltip = "What the differences are measured against, always your own times of this session. Best lap: the sectors of your fastest lap. Best sectors: your fastest time in each sector, also from different laps")]
        public SectorReference Reference { get; set; } = SectorReference.BestLap;

        [Setting("Arrangement", Group = "Content", Order = 2, Tooltip = "Sectors below each other (narrow and high) or side by side (wide and low)")]
        public SectorArrangement Arrangement { get; set; } = SectorArrangement.Rows;

        [Setting("Lap total", Group = "Content", Order = 3, Tooltip = "The time of the whole lap, with the difference of the sectors done so far. On a track with one sector it is always there")]
        public bool ShowLap { get; set; } = true;

        [Setting("Decimals", Group = "Content", Min = 1, Max = 3, Step = 1, Order = 4, Tooltip = "Decimals of the times and differences. From 10 seconds on a difference has fewer")]
        public int Decimals { get; set; } = 2;

        public SectorsSettings()
        {
            Title = "Sectors";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 5;   // running times are in whole seconds: this is only how soon a finished sector shows
        }
    }

    public sealed class SectorsWidget : Widget
    {
        const float Edge = 0.2f;   // room beside the difference, for the block behind a best one

        sealed class Line { public string Name; public SectorTime Time; }

        readonly SectorsSettings s;
        public SectorsWidget(SectorsSettings s) : base(s) { this.s = s; }

        int Decimals { get { return Math.Max(1, Math.Min(3, s.Decimals)); } }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var info = ctx.Snap.Sectors;
            var lines = new List<Line>();
            // one sector is the lap itself
            if (info.Sectors.Length > 1)
                for (int i = 0; i < info.Sectors.Length; i++) lines.Add(new Line { Name = "S" + (i + 1), Time = info.Sectors[i] });
            int sectors = lines.Count;
            if (s.ShowLap || sectors == 0) lines.Add(new Line { Name = "Lap", Time = info.Lap });

            // a sector of a minute or more is rare: only then the column gets wider, and stays so
            string dec = "." + new string('8', Decimals);
            float sectorEm = ctx.Memory.Keep("sector" + dec, lines.Take(sectors).Select(l => Metrics.Em(Widest(l.Time))).Append(Metrics.Em("88" + dec)).Max());
            float lapEm = ctx.Memory.Keep("lap" + dec, lines.Skip(sectors).Select(l => Metrics.Em(Widest(l.Time))).Append(Metrics.Em("8:88" + dec)).Max());
            string diff = "+8" + dec + "|+88" + dec.Substring(0, Decimals) + "|+888|Best";

            var root = new Stack();
            if (s.Arrangement == SectorArrangement.Rows)
            {
                float time = lines.Count > sectors ? Math.Max(sectorEm, lapEm) : sectorEm;
                var t = new Table { Cell = (p, col, item, x, y, w, h, me) => Draw(p, col.Key, (Line)item, x, y, w, h) };
                t.Columns.Add(new Column { Key = "name", Align = Align.Left, IsName = true, Width = m => Math.Max(m.Width("S8"), m.Width("Lap")) });
                t.Columns.Add(new Column { Key = "time", Width = m => time * m.T + 1 });
                t.Columns.Add(new Column { Key = "diff", IsKey = true, Width = m => DiffWidth(m, diff) });
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i == sectors && i > 0) root.Add(new SeparatorBlock());
                    root.Add(new RowBlock(t, lines[i], i, i >= sectors - 1));
                }
            }
            else
            {
                // the same table on its side: a column per sector, with the name, the time and the difference below each other
                var t = new Table { Cell = (p, col, item, x, y, w, h, me) => Draw(p, (string)item, lines[int.Parse(col.Key)], x, y, w, h) };
                for (int i = 0; i < lines.Count; i++)
                {
                    float time = i < sectors ? sectorEm : lapEm;
                    t.Columns.Add(new Column { Key = i.ToString(), Width = m => Math.Max(time * m.T + 1 + m.Of(Edge), DiffWidth(m, diff)) });
                }
                var parts = new[] { "name", "time", "diff" };
                for (int i = 0; i < parts.Length; i++) root.Add(new RowBlock(t, parts[i], i + 1, i == parts.Length - 1));
            }
            return new[] { root };
        }

        static float DiffWidth(Metrics m, string samples) { return Metrics.EmOf(samples) * m.Size(m.S.KeySize) + 1 + 2 * m.Of(Edge); }

        void Draw(Pen p, string part, Line l, float x, float y, float w, float h)
        {
            var st = p.S;
            var m = p.M;
            var t = l.Time;
            bool side = s.Arrangement == SectorArrangement.Columns, running = t.State == SectorState.Running, old = t.State == SectorState.Previous || t.State == SectorState.Empty;
            if (part == "name")
            {
                // where you are now is white and heavier
                bool here = running && l.Name != "Lap";
                p.Text(x, y, side ? w - m.Of(Edge) : w, h, l.Name, here ? st.Value : st.Label, side ? Align.Right : Align.Left, 1, here);
                return;
            }
            if (part == "time")
            {
                float room = side ? w - m.Of(Edge) : w;
                bool heavy = !st.KeyOnly || running;
                uint ink = old ? st.Quiet : heavy ? st.Value : st.Label;
                // running: whole seconds (a redraw a second instead of five), in the place the seconds get when it is done
                if (running) room -= Metrics.Em("." + new string('8', Decimals), heavy) * m.T;
                p.Text(x, y, room, h, TimeText(t), ink, Align.Right, 1, heavy);
                return;
            }
            double? raw = s.Reference == SectorReference.BestLap ? t.VsBestLap : t.VsBestSectors;
            string v = DiffText(raw);
            float right = w - m.Of(Edge);
            if (t.State == SectorState.Done && t.IsBest)
            {
                p.Block(x, y, w, h, st.Best);
                p.Text(x, y, right, h, v ?? "Best", st.OnBlock, Align.Right, st.KeySize);
                return;
            }
            if (v == null)
            {
                if (running) return;   // comes when the sector is done
                p.Text(x, y, right, h, "-", st.Quiet, Align.Right, st.KeySize);
                return;
            }
            uint color = old || !t.Counts ? st.Quiet : v[0] == '-' ? st.Good : v[0] == '+' ? st.Warn : st.Value;
            p.Text(x, y, right, h, v, color, Align.Right, st.KeySize);
        }

        string TimeText(SectorTime t)
        {
            if (t.State == SectorState.Empty) return "-";
            if (t.State != SectorState.Running) return Fmt.Lap(t.Seconds, Decimals);
            int sec = (int)t.Seconds;
            return sec < 60 ? sec.ToString() : sec / 60 + ":" + (sec % 60).ToString("00");
        }

        /// <summary>The time with its decimals and every digit an 8: digits are equally wide, so only their number matters.</summary>
        string Widest(SectorTime t)
        {
            if (t.State == SectorState.Empty) return "";
            return new string(Fmt.Lap(Math.Max(1, t.Seconds), Decimals).Select(c => char.IsDigit(c) ? '8' : c).ToArray());
        }

        /// <summary>+0.24 with the chosen decimals; one less from 10 s on, two less from 100 s. Null = nothing to compare with.</summary>
        string DiffText(double? d)
        {
            if (d == null) return null;
            double a = Math.Abs(d.Value);
            int dec = Decimals;
            for (double limit = 10; limit <= 100 && Math.Round(a, dec) >= limit; limit *= 10) if (dec > 0) dec--;
            if (Math.Round(a, 1) >= 100) dec = 0;
            string n = Fmt.Num(Math.Min(a, 999), dec == 0 ? "0" : "0." + new string('0', dec));
            if (n.Trim('0', '.').Length == 0) return n;   // no "-0.00"
            return (d.Value > 0 ? "+" : "-") + n;
        }
    }
}
