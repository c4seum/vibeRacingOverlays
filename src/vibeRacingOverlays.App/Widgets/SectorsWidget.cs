using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class SectorsSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Sectors"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public SectorsSettings()
        {
            Title = "Sectors";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class SectorsWidget : Widget
    {
        readonly SectorsSettings s;
        public SectorsWidget(SectorsSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Sectors", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
