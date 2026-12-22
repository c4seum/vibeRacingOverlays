using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class DuelSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Duel"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public DuelSettings()
        {
            Title = "Duel";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class DuelWidget : Widget
    {
        readonly DuelSettings s;
        public DuelWidget(DuelSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Duel", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
