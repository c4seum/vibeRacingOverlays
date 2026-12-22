using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class PitAssistSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Pit assist"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public PitAssistSettings()
        {
            Title = "Pit assist";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class PitAssistWidget : Widget
    {
        readonly PitAssistSettings s;
        public PitAssistWidget(PitAssistSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Pit assist", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
