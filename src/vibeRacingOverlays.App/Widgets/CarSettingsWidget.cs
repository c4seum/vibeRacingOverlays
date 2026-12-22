using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class CarSettingsSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Car settings"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public CarSettingsSettings()
        {
            Title = "Car settings";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class CarSettingsWidget : Widget
    {
        readonly CarSettingsSettings s;
        public CarSettingsWidget(CarSettingsSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Car settings", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
