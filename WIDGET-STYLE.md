# Widget style: lookup tables

For anyone (Claude included) who makes or changes a widget. Read this before drawing anything; follow it and a new widget is in the right style, in both looks and at every size.

**The source of truth is [`Panels/StyleTokens.cs`](src/vibeRacingOverlays.App/Panels/StyleTokens.cs)**. The tables here explain it: change both together. A widget never contains a colour, a font size or a distance of its own; it asks for a role.

## The rules

1. **The content decides the smallest size.** The user switches rows, columns, header items and values on or off. Whatever is on is always shown. Nothing disappears, shortens or moves to another place because of the size.
2. **Bigger is filled out neatly.** *Fit to content*: the user picks a text size and the widget is as big as that needs. *Own size*: the biggest text that fits, and what is left over is shared between columns and rows. `PanelLayout` does this; a widget has no code for it, and no settings for row height, column spacing or scale.
3. **One key figure per widget** (`IsKey`): what the driver looks for first (Relative: the gap; Fuel: the refuel amount). Never two.
4. **Never colour alone.** Each colour comes with a sign, word, shape or underline (see the table), so it reads for colour-blind users too.
5. **Nothing jumps.** Widths come from the widest possible content (`Sample`, `Width`), not from the value now. Texts of which the widest isn't known (names, clocks) go through `ctx.Memory.Keep`, which only grows. Digits are equally wide.
6. **Every value lines up**: numbers right, names left, single letters and badges centred.
7. **Quiet by default.** White is for values, grey for what explains them, a colour only means something. No decoration, gradients, shadows or logos.
8. **Text** is Lexend semibold by default (the user can choose another font: never assume a width, measure). Soft rendering comes from `SoftText`; never set text options yourself.

## The two styles

A widget is written once; the flags in the tokens make the difference. Never write `if (style == Focus)`: use a flag, or add one to both styles.

| | Klasse | Focus | Token |
|---|---|---|---|
| Idea | Colour blocks show class, position and state | One key figure stands out, the rest is quiet | |
| Position | Dark number on a block in the class colour | Number only | `PositionBlock` |
| Class name | On a block in the class colour | Mark in the class colour + coloured name | `ClassChip` |
| License | Letter on a block in the license colour | White letter, grey number | `LicenseBlock` |
| State (pit, stops) | Filled block (soft: a tint) | Coloured value, no block | `StateBlock` |
| Rows apart | Thin line | Every second row lighter | `RowLines` / `Zebra` |
| Key figure | Semibold like the rest | Semibold, 1.15×, on a light track | `KeyOnly`, `KeySize`, `KeyBg` |
| Other values | Semibold, `Value` | Regular, `Label` (names and last lap: `Value`) | `KeyOnly` |
| Your own row | Blue surface + bar on the left | White frame | `MeBg`, `MeBar`, `MeFrame` |

## Colours by role

| Role | Klasse | Focus | Use for | Second sign next to the colour |
|---|---|---|---|---|
| `Bg` | `#111316` | `#0C0D0E` | Panel (with the user's Background opacity) | |
| `Value` | `#F3F5F7` | same | Numbers and names | |
| `Label` | `#9BA5B0` | `#A3ABB3` | What explains a value: labels, titles, car number | |
| `Quiet` | `#838D98` | `#8B949D` | Unimportant now: "-", a car in the pits, no change | |
| `Good` | `#58D08F` | same | Gain, enough fuel, personal best | ▲, "OK", underline |
| `Warn` | `#F4B942` | same | Pit, refuel, out lap | "PIT", "OUT", the number |
| `Bad` | `#FF7A6E` | same | Loss, short of fuel, tow | ▼, "NOW", "TOW" |
| `Best` | `#C79BFF` | same | Fastest lap of the class | Filled block |
| `LapAhead` | `#FFA37D` | same | A lap ahead of you | "+1L" |
| `LapBehind` | `#8DBBFF` | same | A lap behind you | "-1L" |
| `OnBlock` | `#0B0C0E` | same | Text on a filled `Good` / `Warn` / `Bad` / `Best` block | |
| `Line` | 10 % white | same | Between header, classes and blocks | |
| `Soft` | 8 % white | same | Between rows, empty part of a bar | |

- On the player's own row use `ValueOf(me)`, `LabelOf(me)`, `QuietOf(me)`, `GoodOf(me)`, `BadOf(me)`: lighter on the blue surface.
- Class colours come from iRacing (`ClassInfo`), always with `Pen.ClassMark` (1 to 4 pieces: 1 = fastest class). License colours are in `CarCells`.
- A new role: needs a meaning that isn't in this table, a contrast of at least 4.5 : 1 on `Bg`, and a second sign.

## Sizes, as a ratio of the text size

| What | Ratio | Token |
|---|---|---|
| Value, name | 1 | |
| Key figure | 1 (Klasse), 1.15 (Focus) | `KeySize` |
| Header label | 0.82 | `LabelSize` |
| Text in a badge, tags | 0.8 | `SmallSize` |
| Column title | 0.74 | `TitleSize` |
| Row / header / titles / class header height | 1.62 / 1.78 / 1.35 / 1.52 | `RowHeight`, `HeaderHeight`, `TitlesHeight`, `ClassHeadHeight` |
| Gap between leaders and the cars around you | 0.3 | `Separator` |
| Between columns / header items | 0.62 / 1.1 | `ColumnGap`, `ItemGap` |
| Left and right edge | 0.6 | `Pad` |
| Block or badge height in a row | 1.5 (always 3 px less than the row) | `BlockHeight` |

| Fixed, px at 100 % Windows scale | | Token |
|---|---|---|
| Corners of the panel / of a block | 6 / 3 | `Radius`, `BlockRadius` |
| Smallest text / smallest label | 11 / 9 | `MinText`, `MinLabel` |
| Biggest text | 60 | `MaxText` |

At the smallest text the distances get tighter first (`Metrics` `kx`, `ky`), then the widget refuses to get smaller. Everything is in whole **screen pixels**: use `m.Of(ratio)` for a distance, `m.Width(text, ratio, bold)` for a text.

## Which block for what

| To show | Use | Notes |
|---|---|---|
| Bar at the top with session, laps, clock, weather | `HeaderBlock` + `HeaderRow.From(...)` | Header items are a user list (`IHeaderItems`) |
| 1 to 6 big values with a label | `HeroBlock` of `HeroCell`s | `Sample` = the widest value; `State` = attention |
| A list of cars | `Table` + `RowBlock`, cells from `CarCells` | All car columns exist there; a new one goes there, for every widget |
| Any other list | `Table` + `RowBlock` with your own `Cell` | One column with `IsName`: it takes the biggest share of extra width |
| Column titles | `TitlesBlock` | |
| A class above its cars | `ClassHeadBlock` | |
| A part of a whole (fuel, time) | `BarBlock` | |
| A jump in a list | `SeparatorBlock` | |
| Two parts side by side | `Side` | Only as an extra arrangement in `Plans` |
| A word or icon as a state | `Pen.Badge`, `Pen.IconBadge` | PIT, TOW, flags |
| Something new (a trace, a map) | A new `Block` | `NeedWidth`, `NeedHeight`, `Draw`: draw inside the given box, from edge to edge. Lines: `p.List.Polyline` |

A place without content (no car in that row) keeps its row: pass `null` as the item. A part that isn't there at all now (fewer cars than rows) keeps its room with `Absent`.

## A new widget, step by step

1. **Settings** (`Widgets/XxxWidget.cs`): `XxxSettings : WidgetSettings` with `HasClassic => false` and `Style = Klasse`, Lexend in the constructor. Content settings only, in the existing groups. Lists the user orders and switches: `ITableSettings`, `IHeaderItems` or `IItemLists`.
2. **Widget**: `XxxWidget : Widget` with only `Plans(ctx)`.
3. **Register** in `Widget.Create`, `Widget.Catalog` and with `[JsonDerivedType]` on `WidgetSettings`.
4. **Default preset** `defaults/presets/<type name>.vropreset.json`.
5. **Check** (below), then CHANGELOG, README and `DEVELOPMENT.md` where needed.

```csharp
public sealed class SessionInfoSettings : WidgetSettings, IItemLists, INormalizable
{
    public override string TypeName { get { return "Session info"; } }
    [JsonIgnore] public override bool HasClassic { get { return false; } }

    public SessionInfoSettings()
    {
        Style = WidgetStyle.Klasse;
        Font = WidgetFont.Lexend;
        RefreshHz = 4;
    }

    public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
    {
        new ColumnDef("time", "Time left", "", 0, true, Align.Left),
        new ColumnDef("sof", "Strength of field", "", 0, true, Align.Left),
        new ColumnDef("cars", "Cars", "", 0, true, Align.Left),
    };

    public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);

    // after loading: values of a newer version are added, unknown ones go out
    public void Normalize() { Values = ItemList.Complete(Values, AvailableValues); }

    [JsonIgnore]
    public IReadOnlyList<ItemList> ItemLists
    {
        get { return new[] { new ItemList("Content", "Order and on / off of the values.", AvailableValues, () => Values, v => Values = v) }; }
    }
}

public sealed class SessionInfoWidget : Widget
{
    readonly SessionInfoSettings s;
    public SessionInfoWidget(SessionInfoSettings s) : base(s) { this.s = s; }

    protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
    {
        var cells = s.Values.Where(v => v.Enabled).Select(v => Cell(v.Key, ctx.Snap, ctx.Style)).ToList();
        // the first arrangement is for Fit to content; an own size takes the one with the biggest text
        return new[]
        {
            new Stack().Add(new HeroBlock(cells, Math.Max(1, cells.Count))),
            new Stack().Add(new HeroBlock(cells, 1)),
        };
    }

    static HeroCell Cell(string key, RaceSnapshot snap, StyleTokens st)
    {
        switch (key)
        {
            case "time":
                bool last = snap.TimeRemain < 300;   // colour and a filled block: never colour alone
                return new HeroCell
                {
                    Label = "Left", Value = TimeSpan.FromSeconds(Math.Max(0, snap.TimeRemain)).ToString(@"h\:mm\:ss"), Sample = "8:88:88",
                    IsKey = true, Color = last ? st.Warn : 0, State = last ? Attention.Soft : Attention.None,
                };
            case "sof": return new HeroCell { Label = "SOF", Value = snap.Classes.Count > 0 ? snap.Classes[0].Sof.ToString() : "-", Sample = "8888" };
            default: return new HeroCell { Label = "Cars", Value = snap.Cars.Count.ToString(), Sample = "88" };
        }
    }
}
```

## Checklist

- [ ] `--layout-check <file>` says 0 errors (every widget in `Widget.Catalog`, both styles, fonts, Windows scales and about 30 sizes: overlap, cut off or too small text, content that changes with the size).
- [ ] `--snapshot <folder>`: look at both styles, single and multiclass, race and practice. Can you find the key figure in a glance?
- [ ] No hex colour, font size or pixel distance in the widget (`grep "0x" `).
- [ ] Every colour has a second sign; it still reads in greyscale.
- [ ] Widest content used for every width; nothing moves while the numbers change.
- [ ] The widest format of every column, no data ("-"), one car, 60 cars, a very long name.
- [ ] The display list stays the same when nothing visible changes (no milliseconds that nobody sees): a redraw costs FPS.

## Classic

Standings, Relative and Fuel calculator also have the style `Classic`: the look up to 1.5 (`Draw` in `Widgets/`), for widgets made before the styles. Existing files have no `Style`, so they load as Classic and look the same. Don't develop it further: a new column gets a simple Classic cell and stays off by default. Its defaults are in `defaults/classic`. Settings marked `ClassicOnly` or `PanelOnly` only show for that kind of style.

## Calculations, demo data and quick checks for a widget

- **Raw telemetry** of the player's car and the weather is in `snap.Car` (`PlayerCarState`: pedals, steering, spotter, warnings, wind, dc... values, tires). Null values = this car doesn't have them. All cars are in `snap.Cars` / `snap.Relative`.
- **Calculations** don't belong in the widget: they go in the widget's module, `Data/Engine/Modules/XxxModule.cs` (`EngineModule`): `Track` runs 60 times a second (cheap, no allocations), `Build` 20 times a second and puts a **new** `XxxInfo` in the snapshot (widgets read it on another thread). `Reset` = another session.
- **Kept between sessions** (a track shape, the pit loss): `Store` in the module, one JSON file per track (and car). It is null in the demo and in tests: then nothing is kept.
- **Demo**: override `Demo` in the module to change the demo's telemetry, so the preview has something to show. What other widgets react to too (flags, a spin, a pit stop) only when `events` is true; the widget's settings then return true for `DemoEvents`. Moments in the demo with events, by `SessionTime % 120`: flags and GTP traffic all the time, a spin 60-75, driving to the pit box 90-115.
- **Quick checks**: `--only "Track map"` (comma separated type names) after `--layout-check <file>` or `--snapshot <folder>` does only those widgets. Always with `--settings-dir <scratch folder>`.
- A warning widget overrides `ShouldShow` to stay off the screen while there is nothing to say (`base.ShouldShow(snap) && ...`); in Edit layout it always shows.
