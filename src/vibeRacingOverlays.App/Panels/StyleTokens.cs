using System.ComponentModel;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The look of a widget. Classic: the drawing code of 1.5 and before (existing widgets keep it). Klasse and Focus:
    /// the panel layout in this folder, where the chosen content decides the size. Saved by name.
    /// </summary>
    public enum WidgetStyle { Classic, Klasse, Focus }

    /// <summary>Klasse and Focus only. Fit: the window is as big as the content needs at the chosen text size. Own: the content fills the chosen window.</summary>
    public enum SizeMode { [Description("Fit to content")] Fit, [Description("Own size")] Own }

    /// <summary>
    /// The style table of the widgets: every colour, distance and shape of Klasse and Focus. Widgets never hold a colour
    /// or a distance of their own, they ask for a role here. WIDGET-STYLE.md (repo folder app) explains the roles; keep
    /// its tables the same as this file. Distances are a ratio of the text size.
    /// </summary>
    public sealed class StyleTokens
    {
        public string Name;

        // ---- colour roles (ARGB). Bg is drawn with the widget's "Background opacity"
        public uint Bg = 0xFF111316;
        public uint Value = 0xFFF3F5F7;       // numbers and names
        public uint Label = 0xFF9BA5B0;       // what explains a value: header labels, column titles, car numbers
        public uint Quiet = 0xFF838D98;       // unimportant now: cars in the pits, "=" and the leader's "Gap"
        public uint Good = 0xFF58D08F;        // gain, faster, enough fuel, personal best
        public uint Warn = 0xFFF4B942;        // pit, refuel, out lap
        public uint Bad = 0xFFFF7A6E;         // loss, short of fuel, tow
        public uint Best = 0xFFC79BFF;        // fastest lap of the class
        public uint LapAhead = 0xFFFFA37D;    // a lap ahead of you
        public uint LapBehind = 0xFF8DBBFF;   // a lap behind you
        public uint OnBlock = 0xFF0B0C0E;     // text on a filled block of Good, Warn, Bad or Best
        public uint Line = 0x1AFFFFFF;        // between header, classes and blocks
        public uint Soft = 0x14FFFFFF;        // between rows, empty part of a bar

        // ---- your own row: a surface plus lighter text roles
        public uint MeBg, MeBar, MeFrame;
        public uint MeValue = 0xFFFFFFFF, MeLabel, MeQuiet, MeGood, MeBad;

        // ---- what makes the style: 0 / false = not used
        public uint Zebra;            // every second row
        public uint KeyBg;            // light track behind the key figure (Gap, Rel, Refuel)
        public uint ClassHeadBg;      // surface of a class header
        public bool RowLines;         // thin line under each row
        public bool PositionBlock;    // position in a block of the class colour
        public bool ClassChip;        // class name in a block of the class colour
        public bool LicenseBlock;     // license letter in a block of the license colour
        public bool StateBlock;       // states (pit, stops) as a filled block instead of coloured text
        public bool KeyOnly;          // only the key figure is semibold and larger; the rest regular and in Label

        // ---- type sizes, as a ratio of the text size T
        public float KeySize = 1f;        // key figure (Gap, Rel, Refuel)
        public float LabelSize = 0.82f;   // labels in the header
        public float SmallSize = 0.8f;    // text in a badge (PIT, +1L)
        public float TitleSize = 0.74f;   // column titles

        // ---- distances, as a ratio of the text size T
        public float RowHeight = 1.62f;
        public float HeaderHeight = 1.78f;
        public float TitlesHeight = 1.35f;
        public float ClassHeadHeight = 1.52f;
        public float Separator = 0.3f;    // between the leaders and the cars around you
        public float ColumnGap = 0.62f;
        public float Pad = 0.6f;          // left and right edge of the panel
        public float ItemGap = 1.1f;      // between the items of a header
        public float BlockHeight = 1.5f;  // filled blocks and badges in a row

        // ---- shape and limits, in pixels at 100 %
        public float Radius = 6;
        public float BlockRadius = 3;
        /// <summary>Text never gets smaller than this; labels and titles never smaller than <see cref="MinLabel"/>.</summary>
        public const float MinText = 11, MinLabel = 9, MaxText = 60;

        /// <summary>Filled blocks: the class, your row and what needs your attention are surfaces of colour.</summary>
        public static readonly StyleTokens Klasse = new StyleTokens
        {
            Name = "Klasse",
            MeBg = 0x753A86C4, MeBar = 0xFF8FD0F7, MeLabel = 0xFFDCE8F2, MeQuiet = 0xFFCFDDE8, MeGood = 0xFF8FF0B8, MeBad = 0xFFFFC0B8,
            ClassHeadBg = 0x0EFFFFFF,
            RowLines = true, PositionBlock = true, ClassChip = true, LicenseBlock = true, StateBlock = true,
        };

        /// <summary>One key figure stands out (bold, bigger, on a light track); everything else is quiet.</summary>
        public static readonly StyleTokens Focus = new StyleTokens
        {
            Name = "Focus",
            Bg = 0xFF0C0D0E, Label = 0xFFA3ABB3, Quiet = 0xFF8B949D,
            MeBg = 0x12FFFFFF, MeFrame = 0xFFF3F5F7, MeLabel = 0xFFD0D6DC, MeQuiet = 0xFFC2C9D0, MeGood = 0xFF58D08F, MeBad = 0xFFFF7A6E,
            Zebra = 0x09FFFFFF, KeyBg = 0x1AFFFFFF,
            KeyOnly = true, KeySize = 1.15f,
        };

        public static StyleTokens For(WidgetStyle s) { return s == WidgetStyle.Focus ? Focus : Klasse; }

        // ---- the text roles of a row: your own row is lighter
        public uint ValueOf(bool me) { return me ? MeValue : Value; }
        public uint LabelOf(bool me) { return me ? MeLabel : Label; }
        public uint QuietOf(bool me) { return me ? MeQuiet : Quiet; }
        public uint GoodOf(bool me) { return me ? MeGood : Good; }
        public uint BadOf(bool me) { return me ? MeBad : Bad; }
    }
}
