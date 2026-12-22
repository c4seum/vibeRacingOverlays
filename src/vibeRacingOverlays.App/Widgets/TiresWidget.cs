using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class TiresSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Tires"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public TiresSettings()
        {
            Title = "Tires";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class TiresWidget : Widget
    {
        readonly TiresSettings s;
        public TiresWidget(TiresSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Tires", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
