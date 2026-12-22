using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class RadarSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Radar"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public RadarSettings()
        {
            Title = "Radar";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class RadarWidget : Widget
    {
        readonly RadarSettings s;
        public RadarWidget(RadarSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Radar", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
