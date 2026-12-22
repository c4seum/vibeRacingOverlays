using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class TrackMapSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Track map"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public TrackMapSettings()
        {
            Title = "Track map";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class TrackMapWidget : Widget
    {
        readonly TrackMapSettings s;
        public TrackMapWidget(TrackMapSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Track map", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
