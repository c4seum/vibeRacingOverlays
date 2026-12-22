using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public enum RadarDisplay { [Description("Side bars")] Bars, Radar }

    public enum RadarSide { Both, Left, Right }

    public sealed class RadarSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Radar"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        [Setting("Display", Group = "Content", Order = 1, Tooltip = "Side bars: a bar for each car next to you, it moves along with the overlap. Radar: the same around your own car, plus the cars ahead and behind. iRacing only says left or right, never how far to the side")]
        public RadarDisplay Display { get; set; } = RadarDisplay.Bars;

        [Setting("Side", Group = "Content", Order = 2, Tooltip = "Side bars only. Which side this widget shows. For a bar at each edge of your screen: add the widget twice, one with Left and one with Right")]
        public RadarSide Side { get; set; } = RadarSide.Both;

        [Setting("Distance ahead (m)", Group = "Content", Min = 8, Max = 50, Step = 1, Order = 3, Tooltip = "How far the widget looks ahead, in metres between the middle of both cars. Smaller = the bars move more")]
        public int Ahead { get; set; } = 15;

        [Setting("Distance behind (m)", Group = "Content", Min = 8, Max = 50, Step = 1, Order = 4, Tooltip = "How far the widget looks back, in metres between the middle of both cars. Smaller = the bars move more")]
        public int Behind { get; set; } = 15;

        public RadarSettings()
        {
            Title = "Radar";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            Show = ShowWhen.InCar;
            RefreshHz = 30;   // the data comes 20 times a second; looking a bit more often shows a new car sooner and costs no redraws
        }
    }

    public sealed class RadarWidget : Widget
    {
        /// <summary>Stays this long after the last car: a spotter that hesitates doesn't make the window blink.</summary>
        const int HoldMs = 500;

        readonly RadarSettings s;
        long lastBusy = long.MinValue / 2;
        public RadarWidget(RadarSettings s) : base(s) { this.s = s; }

        bool Radar { get { return s.Display == RadarDisplay.Radar; } }
        bool Left { get { return Radar || s.Side != RadarSide.Right; } }
        bool Right { get { return Radar || s.Side != RadarSide.Left; } }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            return new[] { new Stack().Add(new RadarBlock(ctx.Snap.Radar, s.Ahead, s.Behind, Left, Right, Radar)) };
        }

        bool Busy(RaceSnapshot snap)
        {
            var r = snap.Radar;
            if (Left && r.Left > 0 || Right && r.Right > 0) return true;
            if (Radar)
                foreach (var c in r.Cars) if (c.Metres <= s.Ahead && c.Metres >= -s.Behind) return true;
            return false;
        }

        public override bool ShouldShow(RaceSnapshot snap)
        {
            if (!base.ShouldShow(snap)) return false;
            long now = Environment.TickCount64;
            if (Busy(snap)) lastBusy = now;
            return now - lastBusy < HoldMs;
        }
    }
}
