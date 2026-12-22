using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class WeatherSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Weather"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }   // rain on the way: trends to look at

        // temperatures and humidity: the items and formats of the header bar
        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            HeaderBar.Item("tracktemp", true),
            HeaderBar.Item("airtemp", true),
            new ColumnDef("wetness", "Track wetness", "", 0, true, Align.Left),
            new ColumnDef("rain", "Rain", "", 0, true, Align.Left),
            HeaderBar.Item("humidity", true, "0"),
            new ColumnDef("wind", "Wind on the car", "", 0, true, Align.Left).WithFormats("kmh", ("kmh", "15 km/h"), ("mph", "9 mph"), ("ms", "4 m/s")),
        };

        public List<ColumnConfig> Values { get; set; } = TableColumns.Merge(null, AvailableValues);

        public void Normalize() { Values = TableColumns.Merge(Values, AvailableValues); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[] { new ItemList("Content", "Order, on / off and format of the values. ▲ and ▼: the change over the last 10 minutes (rain and wetness: 5 minutes), = means about the same.",
                    AvailableValues, () => Values, v => Values = v) };
            }
        }

        public WeatherSettings()
        {
            Title = "Weather";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 2;   // only the wind arrow changes more than a few times a minute
        }
    }

    public sealed class WeatherWidget : Widget
    {
        readonly WeatherSettings s;
        public WeatherWidget(WeatherSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var items = s.Values.Where(v => v.Enabled).Select(v => Item(v, ctx.Snap.Weather, ctx.Style)).Where(i => i != null).ToList();
            if (items.Count == 0) items.Add(new WeatherItem { Label = "Weather", LabelSample = "Weather", Icon = Icons.Air, Value = "-", Sample = "-", Color = ctx.Style.Quiet });   // everything off: still something to grab
            // the column is for Fit to content; an own size takes the one with the biggest text: column, grid or one row
            var plans = new List<Stack> { WeatherList.Make(items), new Stack().Add(new WeatherGrid(items, items.Count)) };
            for (int columns = 2; columns <= 3 && columns < items.Count; columns++) plans.Add(new Stack().Add(new WeatherGrid(items, columns)));
            return plans;
        }

        // iRacing's seven levels (Dry, Mostly Dry, Very Lightly Wet, Lightly Wet, Moderately Wet, Very Wet, Extremely Wet) in short
        static readonly string[] Wetness = { "-", "Dry", "Mostly dry", "Damp", "Lightly wet", "Wet", "Very wet", "Soaked" };
        const int DampLevel = 3;
        static readonly string WetnessSample = string.Join("|", Wetness);

        static readonly string[] OnCar = { "Headwind", "Wind front right", "Wind from right", "Wind rear right", "Tailwind", "Wind rear left", "Wind from left", "Wind front left" };
        static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string WindSample = string.Join("|", OnCar) + "|" + string.Join("|", Compass.Select(c => "Wind from " + c));

        static WeatherItem Item(ColumnConfig c, WeatherInfo w, StyleTokens st)
        {
            WeatherItem i;
            switch (c.Key)
            {
                case "tracktemp": i = Temperature("Track", c, w.TrackTemp, w.TrackTempTrend); i.IsKey = true; break;
                case "airtemp": i = Temperature("Air", c, w.AirTemp, w.AirTempTrend); break;
                case "wetness":
                    int level = Math.Clamp((int)w.Wetness, 0, Wetness.Length - 1);
                    i = new WeatherItem { Label = "Surface", Icon = WeatherArt.Water, Value = level > 0 ? Wetness[level] : null, Sample = WetnessSample };
                    if (level >= DampLevel) { i.Color = st.Warn; i.State = Attention.Soft; }
                    SetTrend(i, w.WetnessTrend, "", "");
                    break;
                case "rain":
                    i = new WeatherItem { Label = "Rain", Icon = WeatherArt.Rain, Value = w.Precipitation != null ? Fmt.Humidity(w.Precipitation.Value, "0") : null, Sample = "100%" };
                    SetTrend(i, w.PrecipitationTrend, Points(w.PrecipitationTrend), "100");
                    break;
                case "humidity":
                    i = new WeatherItem { Label = "Humidity", Icon = HeaderBar.IconOf(c.Key), Value = w.Humidity != null ? Fmt.Humidity(w.Humidity.Value, c.Format) : null, Sample = c.Format == "0" ? "100%" : "100.0%" };
                    SetTrend(i, w.HumidityTrend, Points(w.HumidityTrend), "88");
                    break;
                case "wind": i = Wind(c, w); break;
                default: return null;
            }
            if (i.LabelSample == null) i.LabelSample = i.Label;
            if (i.Value == null) { i.Value = "-"; i.Color = st.Quiet; i.Trend = null; }
            return i;
        }

        static WeatherItem Temperature(string label, ColumnConfig c, float? celsius, WeatherTrend t)
        {
            string f = c.Format ?? "C1";
            var i = new WeatherItem
            {
                Label = label, Icon = HeaderBar.IconOf(c.Key), Value = celsius != null ? Fmt.Temperature(celsius.Value, f) : null,
                Sample = f == "C0" ? "88°C" : f == "F1" ? "188.8°F" : f == "F0" ? "188°F" : f == "CF" ? "88.8°C 188.8°F" : f == "FC" ? "188.8°F 88.8°C" : "88.8°C",
            };
            // the change in the unit of the value (the first one when both are shown)
            SetTrend(i, t, Fmt.Num(Math.Abs(t.Change) * (f[0] == 'F' ? 1.8 : 1), "0.0"), "88.8");
            return i;
        }

        static WeatherItem Wind(ColumnConfig c, WeatherInfo w)
        {
            double k = c.Format == "mph" ? 2.23694 : c.Format == "ms" ? 1 : 3.6;
            string unit = c.Format == "mph" ? " mph" : c.Format == "ms" ? " m/s" : " km/h";
            var i = new WeatherItem { Label = "Wind", LabelSample = WindSample, IsArrow = true, Sample = "188" + unit, Value = w.WindSpeed != null ? Fmt.Num(w.WindSpeed.Value * k, "0") + unit : null };
            if (w.WindOnCar >= 0)
            {
                i.Label = OnCar[w.WindOnCar];
                i.Icon = WeatherArt.Arrows[(w.WindOnCar + 4) % 8];   // it points where the air goes, up = the nose of the car: a headwind points down
            }
            else if (w.WindCompass >= 0) i.Label = "Wind from " + Compass[w.WindCompass];
            return i;
        }

        static string Points(WeatherTrend t) { return Fmt.Num(Math.Abs(t.Change) * 100, "0"); }

        static void SetTrend(WeatherItem i, WeatherTrend t, string change, string sample)
        {
            i.HasTrend = true;
            i.Trend = t.Known ? Math.Sign(t.Change) : null;
            i.Change = change;
            i.ChangeSample = sample;
        }
    }
}
