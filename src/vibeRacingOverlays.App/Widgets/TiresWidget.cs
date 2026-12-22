using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class TiresSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Tires"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        [Setting("Inner, middle and outer", Group = "Content", Order = 1, Tooltip = "Temperature and tread at three places across each tire, as they are on the car (the outer edge is on the outside). Off: the average temperature and the lowest tread of the three")]
        public bool Zones { get; set; } = false;

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            new ColumnDef("temp", "Temperature", "", 0, true, Align.Left).WithFormats("C", ("C", "94 °C"), ("F", "201 °F")),
            new ColumnDef("tread", "Tread left (wear)", "", 0, true, Align.Left),
            new ColumnDef("laps", "Laps on the tire", "", 0, true, Align.Left),
        };

        public List<ColumnConfig> Values { get; set; } = TableColumns.Merge(null, AvailableValues);

        public void Normalize() { Values = TableColumns.Merge(Values, AvailableValues); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[] { new ItemList("Content", "Order, on / off and format of the values. iRacing measures the tires when a pit stop starts or you go back to the pits, not while you drive.",
                    AvailableValues, () => Values, v => Values = v) };
            }
        }

        // what is hot, cold or worn differs per car
        [Setting("Hot above (°C)", Group = "Colors", Min = 0, Max = 160, Step = 5, Order = 10, Tooltip = "A higher temperature is red with ▲. 0 = off")]
        public double HotAbove { get; set; } = 110;
        [Setting("Cold below (°C)", Group = "Colors", Min = 0, Max = 160, Step = 5, Order = 11, Tooltip = "A lower temperature is amber with ▼. 0 = off")]
        public double ColdBelow { get; set; } = 50;
        [Setting("Low tread below (%)", Group = "Colors", Min = 0, Max = 100, Step = 5, Order = 12, Tooltip = "Less tread left is red with an exclamation mark. 0 = off")]
        public double LowTread { get; set; } = 50;

        public TiresSettings()
        {
            Title = "Tires";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 2;   // it changes at a stop and once a lap
        }
    }

    public sealed class TiresWidget : Widget
    {
        /// <summary>On a tire that was fitted after the measurement: the values next to it are of the one before.</summary>
        const string PreviousTire = "PREV";

        readonly TiresSettings s;
        public TiresWidget(TiresSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var info = ctx.Snap.Tires;
            var st = ctx.Style;
            var header = new HeaderBlock(new[]
            {
                new HeaderItem { Value = "Tires" },
                new HeaderItem { Label = "Measured", Value = info.MeasuredLap >= 0 ? "Lap " + info.MeasuredLap : "-", Em = Metrics.Em("Lap 888"), Right = true },
            });
            var stack = new Stack().Add(header);
            var rows = s.Values.Where(v => v.Enabled).Select(v => Row(v, info, st)).Where(r => r != null).ToList();
            if (rows.Count > 0) stack.Add(new TiresBlock(rows, info.Tires.Select(t => Picture(t, st)).ToArray(), s.Zones ? 3 : 1, PreviousTire));
            return new[] { stack };
        }

        TireRow Row(ColumnConfig c, TiresInfo info, StyleTokens st)
        {
            var r = new TireRow();
            switch (c.Key)
            {
                case "temp":
                    bool f = c.Format == "F";
                    r.Label = f ? "Temp °F" : "Temp °C";
                    r.Sample = "188";
                    for (int i = 0; i < 4; i++)
                        Fill(r, i, info.Tires[i], Shown(info.Tires[i].Temp, false), st, v => Fmt.Num(f ? v * 1.8 + 32 : v, "0"),
                            v => s.HotAbove > 0 && v > s.HotAbove ? "▲" : s.ColdBelow > 0 && v < s.ColdBelow ? "▼" : null);
                    return r;
                case "tread":
                    r.Label = "Tread %";
                    r.Sample = "188";
                    r.IsKey = true;
                    for (int i = 0; i < 4; i++) Fill(r, i, info.Tires[i], Shown(info.Tires[i].Wear, true), st, v => Fmt.Num(v * 100, "0"), v => Low(v) ? "!" : null);
                    return r;
                case "laps":
                    r.Label = "Laps";
                    r.Sample = "188";
                    for (int i = 0; i < 4; i++)
                    {
                        int laps = info.Tires[i].Laps;
                        r.Values[i] = new[] { new TireValue { Text = laps >= 0 ? laps.ToString() : "-", Color = laps >= 0 ? 0 : st.Quiet } };
                    }
                    return r;
                default: return null;
            }
        }

        bool Low(float tread) { return s.LowTread > 0 && tread * 100 < s.LowTread; }

        /// <summary>The three places across the tread, or one value for all: the lowest tread decides how long a tire lasts, for the temperature it is the average.</summary>
        float[] Shown(float[] zones, bool lowest)
        {
            if (zones == null || s.Zones) return zones;
            return new[] { lowest ? zones.Min() : zones.Average() };
        }

        void Fill(TireRow r, int i, TireInfo tire, float[] values, StyleTokens st, Func<float, string> text, Func<float, string> mark)
        {
            if (values == null) { r.Values[i] = Enumerable.Repeat(new TireValue { Text = "-", Color = st.Quiet }, s.Zones ? 3 : 1).ToArray(); return; }
            var marks = values.Select(mark).ToArray();
            // one sign per tire: hot goes before cold
            r.Marks[i] = marks.Contains("▲") ? "▲" : marks.FirstOrDefault(k => k != null);
            r.Values[i] = values.Select((v, k) =>
            {
                bool marked = marks[k] != null && marks[k] == r.Marks[i];
                return new TireValue { Text = text(v), Marked = marked, Color = marked ? marks[k] == "▼" ? st.Warn : st.Bad : tire.Previous ? st.Label : 0 };
            }).ToArray();
        }

        TirePicture Picture(TireInfo t, StyleTokens st)
        {
            if (t.Wear == null) return new TirePicture();
            if (t.Previous) return new TirePicture { Word = PreviousTire };
            var tread = Shown(t.Wear, true);
            return new TirePicture { Tread = tread, Colors = tread.Select(v => Low(v) ? st.Bad : Argb.WithAlpha(st.Label, 0.45)).ToArray() };
        }
    }
}
