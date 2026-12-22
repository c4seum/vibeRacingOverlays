using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public enum TrackMapView { Map, [Description("Straight line")] Line }
    public enum TrackMapOrientation { [Description("North up")] NorthUp, [Description("Best fit")] BestFit }
    public enum TrackMapNumbers { [Description("All cars")] All, [Description("My class")] MyClass, [Description("Only me")] OnlyMe }

    public sealed class TrackMapSettings : WidgetSettings, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Track map"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public TrackMapSettings()
        {
            Title = "Track map";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 16;
            RefreshHz = 4;   // a car goes a pixel or two in that time
        }

        [Setting("Display", Group = "Content", Order = 1, Tooltip = "Map: the shape of the track, made from your own first clean lap on it and kept for next time. Until then, and with Straight line, the lap is a straight line from start to finish")]
        public TrackMapView View { get; set; } = TrackMapView.Map;

        [Setting("Orientation", Group = "Content", Order = 2, Tooltip = "North up: like most maps. Best fit: turned so the track is as big as possible in the widget. Only for the map")]
        public TrackMapOrientation Orientation { get; set; } = TrackMapOrientation.NorthUp;

        [Setting("Rotation (°)", Group = "Content", Min = 0, Max = 355, Step = 5, Order = 3, Tooltip = "Turns the map further, clockwise. Only for the map, not for the straight line")]
        public int Rotation { get; set; }

        [Setting("Car numbers", Group = "Content", Order = 4, Tooltip = "Which cars show their number; the others are a dot. Where cars are close together, you, the cars around you and your class keep their number and the others become a dot")]
        public TrackMapNumbers Numbers { get; set; } = TrackMapNumbers.All;

        [Setting("Cars in the pits", Group = "Content", Order = 5, Tooltip = "Shows the cars in the pit lane and in their pit box as open rings next to the track")]
        public bool PitCars { get; set; } = true;

        [Setting("Sectors", Group = "Content", Order = 6, Tooltip = "Marks where the sectors begin. The start / finish line always shows")]
        public bool Sectors { get; set; } = true;

        public void Normalize() { Rotation = (Rotation % 360 + 360) % 360; }
    }

    /// <summary>Every car on the track. The shape comes from TrackMapModule.</summary>
    public sealed class TrackMapWidget : Widget
    {
        /// <summary>So many cars ahead of and behind you count as the cars around you.</summary>
        const int Around = 2;

        readonly TrackMapSettings s;
        readonly MapMemory memory = new MapMemory();
        public TrackMapWidget(TrackMapSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var snap = ctx.Snap;
            return new[]
            {
                new Stack().Add(new TrackMapBlock(memory, s.View == TrackMapView.Map, snap.TrackMap.Shape, s.Orientation == TrackMapOrientation.BestFit, s.Rotation,
                    "Drive one clean lap for the map", s.Sectors ? snap.SectorStarts : new double[0], Cars(snap))),
            };
        }

        List<MapCar> Cars(RaceSnapshot snap)
        {
            var me = snap.Player != null && snap.Player.InWorld ? snap.Player : null;
            bool multi = snap.Classes.Count > 1;
            var near = Near(snap, me);
            var cars = new List<MapCar>(snap.Cars.Count);
            foreach (var c in snap.Cars)
            {
                if (!c.InWorld) continue;
                bool own = c == me, pits = c.OnPitRoad || c.InPitStall, mine = snap.Player != null && c.ClassId == snap.Player.ClassId;
                if (pits && !own && !s.PitCars) continue;
                double away = me != null ? Math.Abs(c.LapDistPct - me.LapDistPct) : c.OverallPos > 0 ? c.OverallPos : 1000;
                cars.Add(new MapCar
                {
                    Id = c.CarIdx, Pct = c.LapDistPct, Number = c.Number, Me = own, Pits = pits,
                    Color = multi ? Argb.FromRgb(c.ClassColor) : 0,
                    Rank = multi ? Math.Max(1, snap.Classes.FindIndex(k => k.ClassId == c.ClassId) + 1) : 1,
                    Numbered = !string.IsNullOrEmpty(c.Number) && (own || s.Numbers == TrackMapNumbers.All || s.Numbers == TrackMapNumbers.MyClass && mine),
                    Tier = own ? 0 : near.Contains(c) ? 1 : mine ? 2 : 3,
                    Distance = me != null ? Math.Min(away, 1 - away) : away,
                });
            }
            // the ones that matter most last: drawn on top of the others
            cars.Sort((a, b) => a.Tier != b.Tier ? b.Tier.CompareTo(a.Tier) : a.Distance != b.Distance ? b.Distance.CompareTo(a.Distance) : a.Id.CompareTo(b.Id));
            return cars;
        }

        /// <summary>The first cars ahead of and behind you on the track; cars in the pits don't count.</summary>
        static List<CarInfo> Near(RaceSnapshot snap, CarInfo me)
        {
            var near = new List<CarInfo>(2 * Around);
            int at = me != null ? snap.Relative.IndexOf(me) : -1;
            if (at < 0) return near;
            foreach (int way in new[] { -1, 1 })
                for (int i = at + way, n = 0; i >= 0 && i < snap.Relative.Count && n < Around; i += way)
                    if (!snap.Relative[i].OnPitRoad && !snap.Relative[i].InPitStall) { near.Add(snap.Relative[i]); n++; }
            return near;
        }
    }
}
