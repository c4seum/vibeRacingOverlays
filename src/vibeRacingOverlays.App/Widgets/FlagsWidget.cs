using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class FlagsSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Flags"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public FlagsSettings()
        {
            Title = "Flags";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class FlagsWidget : Widget
    {
        readonly FlagsSettings s;
        public FlagsWidget(FlagsSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Flags", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
