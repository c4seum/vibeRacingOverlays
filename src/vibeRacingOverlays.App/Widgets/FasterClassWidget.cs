using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class FasterClassSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Faster class"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public FasterClassSettings()
        {
            Title = "Faster class";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class FasterClassWidget : Widget
    {
        readonly FasterClassSettings s;
        public FasterClassWidget(FasterClassSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Faster class", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
