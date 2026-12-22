using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class ColumnDef
    {
        public string Key;
        public string Label;     // shown in the editor
        public string Header;    // shown in the overlay's column header row
        public float Width;
        public bool DefaultOn;
        public Align Align;
        /// <summary>Display formats the user can pick (key + example label, e.g. ("k1", "4.5k")); null = none.</summary>
        public (string Key, string Label)[] Formats;
        public string DefaultFormat;
        public ColumnDef(string key, string label, string header, float width, bool on, Align align)
        {
            Key = key; Label = label; Header = header; Width = width; DefaultOn = on; Align = align;
        }

        public ColumnDef WithFormats(string defaultFormat, params (string Key, string Label)[] formats)
        {
            Formats = formats;
            DefaultFormat = defaultFormat;
            return this;
        }

        public bool HasFormat(string key) { return Formats != null && Formats.Any(f => f.Key == key); }

        /// <summary>Only these columns have a width the user sets (the driver name); all others get a fixed width.</summary>
        public bool Resizable;
        /// <summary>Widest content per format ("|" separates alternatives, digits are equal-width); null = <see cref="Width"/> scaled with the font.</summary>
        public Func<string, string> Sample;
        /// <summary>Font size of the content relative to the widget's font size (badges and brands are smaller).</summary>
        public float SampleSize = 1f;
        /// <summary>Space inside the column around the text (badge padding).</summary>
        public float Extra;

        public ColumnDef UserWidth() { Resizable = true; return this; }

        public ColumnDef Fit(string sample, float size = 1f, float extra = 0) { return Fit(f => sample, size, extra); }

        public ColumnDef Fit(Func<string, string> sample, float size = 1f, float extra = 0)
        {
            Sample = sample; SampleSize = size; Extra = extra;
            return this;
        }

        /// <summary>
        /// Width of the column: the user's width for the name, otherwise the widest content of the chosen format
        /// at this font size (and the column title when the titles row is shown), so values always fit and line up.
        /// </summary>
        public float WidthFor(ColumnConfig c, float fontSize, bool titles)
        {
            if (Resizable) return c.Width > 0 ? c.Width : Width;
            float w;
            if (Sample != null)
            {
                w = 0;
                foreach (var s in Sample(c.Format ?? DefaultFormat).Split('|'))
                    w = Math.Max(w, Rendering.TextMeasure.Measure(s, fontSize * SampleSize, true));
                w += Extra;
            }
            else w = Width * fontSize / 14f;
            if (titles && !string.IsNullOrEmpty(Header)) w = Math.Max(w, Rendering.TextMeasure.Measure(Header, fontSize * 0.75f, true));
            return (float)Math.Ceiling(w);
        }
    }

    /// <summary>Settings of which some only apply in one case (e.g. one session kind): the editor leaves the others out.</summary>
    public interface ISettingFilter
    {
        bool Shows(string property);
    }

    /// <summary>Settings that need fixing up after loading (migration of older files, new defaults).</summary>
    public interface INormalizable
    {
        void Normalize();
    }

    /// <summary>Practice / qualifying and race are configured separately (e.g. the standings).</summary>
    public enum SessionKind { PracticeQualify, Race }

    /// <summary>Widgets with a settings profile per session kind; the editor shows a P&amp;Q / Race switch.</summary>
    public interface ISessionProfiles
    {
        object Profile(SessionKind kind);
    }

    /// <summary>Settings with a list of header items (on/off, order, format), edited like the column list.</summary>
    public interface IHeaderItems
    {
        List<ColumnConfig> Header { get; set; }
        IReadOnlyList<ColumnDef> AvailableHeader { get; }
    }

    /// <summary>A list of items the user orders and switches on and off, shown in the settings card of its group.</summary>
    public sealed class ItemList
    {
        public readonly string Group, Hint;
        public readonly IReadOnlyList<ColumnDef> Defs;
        public readonly Func<List<ColumnConfig>> Get;
        public readonly Action<List<ColumnConfig>> Set;
        /// <summary>The order has a meaning of its own (the priority of the flags): only on / off, no move buttons.</summary>
        public bool FixedOrder;

        public ItemList(string group, string hint, IReadOnlyList<ColumnDef> defs, Func<List<ColumnConfig>> get, Action<List<ColumnConfig>> set)
        {
            Group = group; Hint = hint; Defs = defs; Get = get; Set = set;
        }

        /// <summary>Every item once, in the user's order; items of a newer version go at the end.</summary>
        public static List<ColumnConfig> Complete(List<ColumnConfig> saved, IReadOnlyList<ColumnDef> defs)
        {
            var list = (saved ?? new List<ColumnConfig>()).Where(r => r != null && defs.Any(d => d.Key == r.Key)).GroupBy(r => r.Key).Select(g => g.First()).ToList();
            foreach (var d in defs) if (!list.Any(r => r.Key == d.Key)) list.Add(new ColumnConfig { Key = d.Key, Enabled = d.DefaultOn });
            return list;
        }
    }

    /// <summary>Widgets with lists of their own next to the columns and header items (the Fuel calculator).</summary>
    public interface IItemLists
    {
        IReadOnlyList<ItemList> ItemLists { get; }
    }

    public interface ITableSettings
    {
        List<ColumnConfig> Columns { get; set; }
        IReadOnlyList<ColumnDef> AvailableColumns { get; }
        void MergeColumns();
    }

    public static class TableColumns
    {
        /// <summary>The visible columns with their drawn width (fixed from the content, or the user's width for the name).</summary>
        public static List<ColumnConfig> Resolve(IEnumerable<ColumnConfig> visible, IReadOnlyList<ColumnDef> defs, float fontSize, bool titles)
        {
            var res = new List<ColumnConfig>();
            foreach (var c in visible)
            {
                var def = defs.FirstOrDefault(d => d.Key == c.Key);
                if (def == null) continue;
                res.Add(new ColumnConfig { Key = c.Key, Enabled = true, Format = c.Format, Width = def.WidthFor(c, fontSize, titles) });
            }
            return res;
        }

        /// <summary>Keeps the user's order/visibility and adds columns introduced in newer versions.</summary>
        public static List<ColumnConfig> Merge(List<ColumnConfig> saved, IReadOnlyList<ColumnDef> defs)
        {
            var res = new List<ColumnConfig>();
            if (saved != null)
                foreach (var c in saved)
                {
                    var def = defs.FirstOrDefault(d => d.Key == c.Key);
                    if (def == null || res.Any(r => r.Key == c.Key)) continue;
                    if (c.Width <= 0 || !def.Resizable) c.Width = def.Width;   // only resizable columns keep a width of their own
                    if (!def.HasFormat(c.Format)) c.Format = def.DefaultFormat;
                    res.Add(c);
                }
            foreach (var d in defs)
                if (!res.Any(r => r.Key == d.Key)) res.Add(new ColumnConfig { Key = d.Key, Enabled = d.DefaultOn, Width = d.Width, Format = d.DefaultFormat });
            return res;
        }
    }

    public abstract class Widget
    {
        public WidgetSettings Settings { get; private set; }
        protected Widget(WidgetSettings s) { Settings = s; }

        /// <summary>The Classic look, at scale 1. Sets list.Width/Height. Types without one (HasClassic) only have Plans.</summary>
        public virtual void Draw(DisplayList list, RaceSnapshot snap) { }

        /// <summary>
        /// The widget in the styles of Panels\ (Klasse, Focus): what it shows, as blocks below each other. More than one
        /// arrangement of the same content is allowed: the first is for Fit to content, an own size takes the one that
        /// gets the biggest text. See WIDGET-STYLE.md.
        /// </summary>
        protected abstract IReadOnlyList<Panels.Stack> Plans(Panels.PanelContext ctx);

        /// <summary>
        /// The refresh rate is reached as well as the timer allows. Without it a widget stays below it (the timer ticks every 15 to 30 ms
        /// and a tick just too early is skipped: 30 Hz gives about 20), which only shows in something that moves all the time.
        /// </summary>
        public virtual bool ExactRefresh { get { return false; } }

        /// <summary>Windows scale of the screen the widget is on (1 = 100 %).</summary>
        public float Px = 1;
        /// <summary>The size of the last drawing in screen pixels; null for Classic.</summary>
        public Panels.PanelSize Size { get; private set; }
        readonly Panels.WidthMemory memory = new Panels.WidthMemory();

        /// <summary>Draws in the widget's own font: column widths are measured and the text is drawn in it.</summary>
        public void Paint(DisplayList list, RaceSnapshot snap) { Paint(list, snap, FontCatalog.Key(Settings.Font, Settings.TextWeight)); }

        /// <summary>The same in any font, also one that isn't in the list (font samples).</summary>
        public void Paint(DisplayList list, RaceSnapshot snap, string font)
        {
            using (TextMeasure.Use(font))
            {
                if (Settings.IsClassic) { Size = null; Draw(list, snap); }
                else
                {
                    memory.Begin(string.Join("|", snap.TrackName, snap.SessionName, snap.Classes.Count, font, Settings.Style));
                    var ctx = new Panels.PanelContext { Style = Panels.StyleTokens.For(Settings.Style), Snap = snap, Memory = memory };
                    var plans = Plans(ctx);
                    Size = Panels.PanelLayout.Draw(list, Settings, ctx, plans, Px);
                }
            }
            list.Font = font;
        }

        public virtual bool ShouldShow(RaceSnapshot snap)
        {
            if (snap == null || !snap.Connected) return false;
            switch (Settings.Show)
            {
                // not the car's track surface: after getting out in the pits it stays "in pit stall"
                case ShowWhen.InCar: return snap.InCar && snap.Player != null;
                // out of the car while iRacing runs: a second widget with other settings can take over
                case ShowWhen.InPits: return !(snap.InCar && snap.Player != null);
                case ShowWhen.InRace: return snap.IsRace;
                default: return true;
            }
        }

        protected uint Bg(uint color) { return Argb.WithAlpha(color, Settings.BackgroundOpacity); }

        /// <summary>
        /// Pit status column. What matters differs per session:
        /// race: TOW (iRacing's tow timeout after a reset), PIT (a pit stop: pit lane or pit box) and the number of stops;
        /// practice / qualifying: a reset is instant and sitting in the pits between runs is normal, so the pit box is
        /// only a grey "PIT" (not on track), the orange badge is for driving in the pit lane, and stops aren't counted.
        /// Always: DQ, the flag iRacing shows the driver (black flag = penalty to serve, furled black flag = warning /
        /// slow down, meatball = repair) and OUT for the whole first lap after the pit lane.
        /// </summary>
        protected static void DrawPitStatus(DisplayList dl, CarInfo c, float x, float y, float w, float h, float small, bool stops, bool race)
        {
            const uint Red = 0xFFE8433A, Orange = 0xFFF08C1E, Yellow = 0xFFF2C318, Dim = 0xFF9A9A9A;
            var f = c.DriverFlags;
            float by = y + 3, bh = h - 6;
            if ((f & Data.Telemetry.SessionFlags.Disqualify) != 0) FlagBadge(dl, x, by, w, bh, "DQ", small, 0xFF000000, 0xFFFFFFFF);
            else if (c.Towing) dl.Badge(x, by, w, bh, "TOW", small, Red, 0xFFFFFFFF);
            else if (race && (c.OnPitRoad || c.InPitStall)) dl.Badge(x, by, w, bh, "PIT", small, Orange, 0xFF000000);
            else if (c.InPitStall) dl.Text(x, y, w, h, "PIT", small, Dim, Align.Center);
            else if (c.OnPitRoad) dl.Badge(x, by, w, bh, "PIT", small, Orange, 0xFF000000);
            // the flags as drawn icons (the ⚑ and ● characters were small and depended on the font)
            else if ((f & Data.Telemetry.SessionFlags.Black) != 0) IconBadge(dl, x, by, w, bh, Icons.Flag, 0xFF000000, 0xFFFFFFFF, true);
            else if ((f & Data.Telemetry.SessionFlags.Furled) != 0) IconBadge(dl, x, by, w, bh, Icons.Flag, Yellow, 0xFF000000, false);
            else if ((f & Data.Telemetry.SessionFlags.Repair) != 0) IconBadge(dl, x, by, w, bh, Icons.Ball, 0xFF000000, Orange, true);
            else if (c.OutLap) dl.Text(x, y, w, h, "OUT", small, Orange, Align.Center);
            else if (stops && race && c.PitCount > 0) dl.Text(x, y, w, h, "P" + c.PitCount, small, Dim, Align.Center);
        }
        /// <summary>A badge with an icon as big as the badge allows; black badges get a thin white edge (visible on dark rows).</summary>
        static void IconBadge(DisplayList dl, float x, float y, float w, float h, string icon, uint bg, uint fg, bool edge)
        {
            if (edge)
            {
                dl.Rect(x, y, w, h, 0xFFFFFFFF, 3);
                dl.Rect(x + 1, y + 1, w - 2, h - 2, bg, 2);
            }
            else dl.Rect(x, y, w, h, bg, 3);
            float s = Math.Max(4, h - 3);
            dl.Icon(x + (w - s) / 2, y + (h - s) / 2, s, icon, fg);
        }

        /// <summary>Black flag badge with a thin white edge, so it stays visible on dark rows.</summary>
        static void FlagBadge(DisplayList dl, float x, float y, float w, float h, string text, float size, uint bg, uint fg)
        {
            dl.Rect(x, y, w, h, 0xFFFFFFFF, 3);
            dl.Rect(x + 1, y + 1, w - 2, h - 2, bg, 2);
            dl.Text(x, y, w, h, text, size, fg, Align.Center);
        }

        public static Widget Create(WidgetSettings s)
        {
            if (s is StandingsSettings) return new StandingsWidget((StandingsSettings)s);
            if (s is RelativeSettings) return new RelativeWidget((RelativeSettings)s);
            if (s is FuelSettings) return new FuelWidget((FuelSettings)s);
            if (s is InputsSettings) return new InputsWidget((InputsSettings)s);
            if (s is DeltaSettings) return new DeltaWidget((DeltaSettings)s);
            if (s is RadarSettings) return new RadarWidget((RadarSettings)s);
            if (s is FasterClassSettings) return new FasterClassWidget((FasterClassSettings)s);
            if (s is FlagsSettings) return new FlagsWidget((FlagsSettings)s);
            if (s is PitRejoinSettings) return new PitRejoinWidget((PitRejoinSettings)s);
            if (s is PitAssistSettings) return new PitAssistWidget((PitAssistSettings)s);
            if (s is TrackRejoinSettings) return new TrackRejoinWidget((TrackRejoinSettings)s);
            if (s is WeatherSettings) return new WeatherWidget((WeatherSettings)s);
            if (s is FuelDeltaSettings) return new FuelDeltaWidget((FuelDeltaSettings)s);
            if (s is TrackMapSettings) return new TrackMapWidget((TrackMapSettings)s);
            if (s is SectorsSettings) return new SectorsWidget((SectorsSettings)s);
            if (s is DuelSettings) return new DuelWidget((DuelSettings)s);
            if (s is CornerSpeedSettings) return new CornerSpeedWidget((CornerSpeedSettings)s);
            if (s is CarSettingsSettings) return new CarSettingsWidget((CarSettingsSettings)s);
            if (s is TiresSettings) return new TiresWidget((TiresSettings)s);
            if (s is DataBlocksSettings) return new DataBlocksWidget((DataBlocksSettings)s);
            throw new NotSupportedException(s.GetType().Name);
        }

        /// <summary>Widget types offered in the "+ Add" menu.</summary>
        public static readonly (string Name, Func<WidgetSettings> Make)[] Catalog =
        {
            ("Standings", () => new StandingsSettings()),
            ("Relative", () => new RelativeSettings()),
            ("Fuel calculator", () => new FuelSettings()),
            ("Inputs", () => new InputsSettings()),
            ("Delta", () => new DeltaSettings()),
            ("Radar", () => new RadarSettings()),
            ("Faster class", () => new FasterClassSettings()),
            ("Flags", () => new FlagsSettings()),
            ("Pit rejoin", () => new PitRejoinSettings()),
            ("Pit assist", () => new PitAssistSettings()),
            ("Track rejoin", () => new TrackRejoinSettings()),
            ("Weather", () => new WeatherSettings()),
            ("Fuel delta", () => new FuelDeltaSettings()),
            ("Track map", () => new TrackMapSettings()),
            ("Sectors", () => new SectorsSettings()),
            ("Duel", () => new DuelSettings()),
            ("Corner speed", () => new CornerSpeedSettings()),
            ("Car settings", () => new CarSettingsSettings()),
            ("Tires", () => new TiresSettings()),
            ("Data blocks", () => new DataBlocksSettings()),
        };
    }
}
