using System.ComponentModel;
using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    /// <summary>Saved by name.</summary>
    public enum FlagDisplay { Block, Bar, [Description("Edge")] Edge, [Description("Side edge")] SideEdge }

    public sealed class FlagsSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Flags"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        public FlagsSettings()
        {
            Title = "Flags";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            TextSize = 20;
            RefreshHz = 5;
            Show = ShowWhen.InCar;
        }

        [Setting("Show as", Group = "Content", Order = 0, Tooltip = "Block: a big flag with its word. Bar: a small flag and the word on one line. Edge: a strip in the colours of the flag for the top or bottom of the screen. Side edge: the same upright, for the left or right. Make a strip as long as the screen with Size: Own size")]
        public FlagDisplay Display { get; set; } = FlagDisplay.Block;

        [Setting("Minimum time (s)", Group = "Content", Min = 0, Max = 10, Step = 0.5, Order = 1, Tooltip = "A flag stays on screen at least this long, so it doesn't flicker when iRacing shows it only for a moment. A more important flag takes its place right away")]
        public double MinimumTime { get; set; } = 3;

        /// <summary>The flags to show, on / off; always in the order of their priority.</summary>
        public List<ColumnConfig> Flags { get; set; } = ItemList.Complete(null, AvailableFlags);

        // the same order as FlagKind: that is the priority
        public static readonly IReadOnlyList<ColumnDef> AvailableFlags = new[]
        {
            Def(FlagKind.Disqualified, "Disqualified"),
            Def(FlagKind.Black, "Black (penalty)"),
            Def(FlagKind.Repair, "Repair (meatball)"),
            Def(FlagKind.FurledBlack, "Furled black (warning)"),
            Def(FlagKind.Red, "Red"),
            Def(FlagKind.YellowWaving, "Yellow, waving"),
            Def(FlagKind.Yellow, "Yellow"),
            Def(FlagKind.Debris, "Debris"),
            Def(FlagKind.Blue, "Blue"),
            Def(FlagKind.Checkered, "Checkered"),
            Def(FlagKind.White, "White (last lap)"),
            Def(FlagKind.Green, "Green (for a moment)"),
        };

        static ColumnDef Def(FlagKind k, string label) { return new ColumnDef(k.ToString(), label, "", 0, true, Align.Left); }

        public void Normalize()
        {
            var saved = ItemList.Complete(Flags, AvailableFlags);
            Flags = AvailableFlags.Select(d => saved.First(c => c.Key == d.Key)).ToList();
        }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[] { new ItemList("Content", "The flags you want to see. The order is fixed: when several count, the highest one in this list is shown.",
                    AvailableFlags, () => Flags, v => Flags = v) { FixedOrder = true } };
            }
        }
    }

    public sealed class FlagsWidget : Widget
    {
        readonly FlagsSettings s;
        readonly FlagPicker picker = new FlagPicker();
        public FlagsWidget(FlagsSettings s) : base(s) { this.s = s; }

        IEnumerable<FlagKind> Wanted { get { return s.Flags.Where(c => c.Enabled).Select(c => Enum.TryParse(c.Key, out FlagKind k) ? k : FlagKind.None); } }

        FlagKind Now(RaceSnapshot snap)
        {
            uint wanted = 0;
            foreach (var k in Wanted) wanted |= FlagsInfo.Bit(k);
            return picker.Pick(snap.Flag, wanted, s.MinimumTime, snap.SessionTime);
        }

        public override bool ShouldShow(RaceSnapshot snap) { return base.ShouldShow(snap) && Now(snap) != FlagKind.None; }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var flag = Now(ctx.Snap);   // None only shows in Edit layout and the preview: an empty flag
            // room for the longest word you can get, so the widget has the same size with every flag
            var words = Wanted.Append(FlagKind.None).Select(k => FlagArt.Of(k, ctx.Style).Word).Distinct().ToList();
            switch (s.Display)
            {
                case FlagDisplay.Bar:
                    return new[] { new Stack().Add(new FlagBlock(flag, words, FlagShape.Bar)) };
                case FlagDisplay.Edge:
                case FlagDisplay.SideEdge:
                    bool upright = s.Display == FlagDisplay.SideEdge;
                    // Fit to content has a length that looks like a strip; an own size can be as short as the word
                    return new[] { new Stack().Add(new FlagStripBlock(flag, words, upright, true)), new Stack().Add(new FlagStripBlock(flag, words, upright, false)) };
                default:
                    return new[] { new Stack().Add(new FlagBlock(flag, words, FlagShape.Above)), new Stack().Add(new FlagBlock(flag, words, FlagShape.Beside)) };
            }
        }
    }
}
