using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class TrackRejoinSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Track rejoin"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public TrackRejoinSettings()
        {
            Title = "Track rejoin";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class TrackRejoinWidget : Widget
    {
        readonly TrackRejoinSettings s;
        public TrackRejoinWidget(TrackRejoinSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Track rejoin", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
