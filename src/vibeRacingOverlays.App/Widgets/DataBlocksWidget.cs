using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class DataBlocksSettings : WidgetSettings
    {
        [JsonIgnore] public override string TypeName { get { return "Data blocks"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }

        public DataBlocksSettings()
        {
            Title = "Data blocks";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
        }
    }

    public sealed class DataBlocksWidget : Widget
    {
        readonly DataBlocksSettings s;
        public DataBlocksWidget(DataBlocksSettings s) : base(s) { this.s = s; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            // placeholder until the widget is built
            return new[] { new Stack().Add(new HeroBlock(new List<HeroCell> { new HeroCell { Label = "Data blocks", Value = "-", Sample = "-" } }, 1)) };
        }
    }
}
