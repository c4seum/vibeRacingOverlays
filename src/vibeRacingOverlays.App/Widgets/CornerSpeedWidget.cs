using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class CornerSpeedSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Corner speed"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public CornerSpeedSettings()
        {
            Title = "Corner speed";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class CornerSpeedWidget : Widget
    {
        readonly CornerSpeedSettings s;
        public CornerSpeedWidget(CornerSpeedSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Corner speed", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
