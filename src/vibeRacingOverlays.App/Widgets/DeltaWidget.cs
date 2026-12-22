using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class DeltaSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Delta"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public DeltaSettings()
        {
            Title = "Delta";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class DeltaWidget : Widget
    {
        readonly DeltaSettings s;
        public DeltaWidget(DeltaSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Delta", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
