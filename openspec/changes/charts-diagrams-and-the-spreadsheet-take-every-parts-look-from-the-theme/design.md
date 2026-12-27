# Design: a chart, a diagram and the spreadsheet take every part's look from the theme

Issue #2577, slice 15 of #2452's plan and the feature's last. Written on 2026-12-27 against the branch
`feat/code-surfaces-charts-and-diagrams-take-every-parts-look-from-the-theme` at `f7c81da17`, after #2576's design
(`code-surfaces-and-the-rendered-document-take-every-parts-look-from-the-theme`), which this one leans on for the
code slot. Nothing was built and no suite was run: every claim about the tree names its file, every claim about
another system names its page under "Sources", each read on 2026-12-27, and what nobody read or measured is marked
so.

## Prior art

### Flutter (read: `ThemeExtension`)

- **Flutter has no chart, no diagram and no spreadsheet in the framework.** What it has is the route a package
  takes to the theme: `ThemeExtension<T>`, "An interface that defines custom additions to a ThemeData object",
  "Typically used for custom colors", which a package subclasses with its fields and implements `copyWith` ("Creates
  a copy of this theme extension with the given fields replaced by the non-null parameter values") and `lerp`.
  #2464's `ThemeValues` is that idea in this SDK's terms, keyed by type.

What it costs: whoever builds the `ThemeData` adds the extension, so a design language's package states a chart's
look only by depending on the chart's package, and a subtree that restates one field copies the record by hand.
What this design does differently: a record that says how it is laid over another merges member by member, as a slot
does, and a census moves it.

### Jetpack Compose's Material 3, SwiftUI, .NET MAUI and Blazor

- **Material 3 states no chart, no diagram and no spreadsheet.** Compose's token folder, listed through GitHub's
  API and read to `MeasurementTokens.kt`, has no such file.
- **Apple states the parts and no number.** The HIG's charts page names them: "A *mark* is a visual representation
  of a data value", the *plot area*, an *axis* ("a frame of reference for the data"), *ticks*, *grid lines* ("Too
  many grid lines can be visually overwhelming, distracting people from the data; too few grid lines can make it
  difficult to estimate a mark's value"), *labels* and a *legend*; "Typically, you want the data itself to be most
  prominent". Swift Charts styles them in code: `AxisGridLine(stroke: StrokeStyle(lineWidth: 0.5))`, `AxisTick`,
  `AxisValueLabel`, and "apply the styling methods that AxisMark provides".
- **MAUI and Blazor** have no chart of their own. Not read further.

### The systems that state a chart

| System | Axis and grid | Labels | Legend, title, marks | Read in |
|---|---|---|---|---|
| Fluent 2 (Fluent UI React's charts) | tick and grid lines in `colorNeutralForeground1` at `opacity: 0.2`; the axis's own line not drawn (`& path { display: 'none' }`) | `typographyStyles.caption2Strong` in `colorNeutralForeground1` | the legend `spacingVerticalS` below the plot and `spacingHorizontalXL` in; the tooltip on `colorNeutralBackground1` | `useCartesianChartStyles.styles.ts` |
| Ant Design Charts (G2 v5's theme) | the axis's line off (`line: false`); a grid `0.5` wide, dashed `[3, 4]`, in black at the theme's 10% step; ticks `1` wide and `4` long | `12`, normal weight, black at the 45% step; an axis title `12` at the 90% step | a legend marker of `8` and a label of `12`; a title `16` bold over a subtitle of `12`; a bar at `fillOpacity: 0.95` | `src/theme/create.ts` |
| Primer | none: `data-vis.json5` is 17 hues, each an `emphasis` and a `muted` colour | none | series alone | the file |
| VS Code | `charts.lines` | `charts.foreground` | six hues | its theme colour reference |
| Carbon | its axes page states no token ("a work in progress"); an axis break is "a fixed distance of 16px" | none read | none read | the page |

What the table decides: a chart's chrome is parts (an axis's line, its grid, its ticks, a tick's label, an axis's
title, a legend, a title, a tooltip), each a line or a text, and **every author read states them in its own
roles with a few numbers**: a line's width and dash, a label's size. Three of four leave the axis's own line out
and keep the grid, and one grid is dashed.

### Mermaid, the diagram's author

`mermaid.js.org/config/theming.html` lists the themes (`default`, `dark`, `neutral`, `forest`, `base` and newer
ones), shows `themeVariables` overridden for the `base` theme, and advises "use hex colors like `#4f46e5` so derived
border/text contrast colors compute cleanly". The table of variables is no longer on that page, and the theme's
source answered 404 on three addresses, so no variable is quoted here. This component draws a diagram in the app's
theme, never in Mermaid's: what it takes from the author is the grammar.

## The start, measured

- **`BarChart` writes 27 looks no theme moves** (`catalog-look/charts.baseline.txt`), and those are the chrome
  alone: the legend's swatches, the title in `TypeRole.Title`, the tick labels in `TypeRole.Caption` on
  `theme.TextMuted`, three band widths. **The census cannot see the marks.** Bars, gridlines and the baseline are
  drawn by a callback (`BarChart.Draw(ICanvasPainter)`): `theme.Border` and `theme.BorderStrong` at 1dp, a bar's
  4dp data end and a hovered bar at 0.8 are in no tree the census walks.
- **`docs/CHARTS-PLAN.md` decided the marks are "fixed, not styled"** ("These are constants of the chart layer,
  not properties a consumer sets"), before the frame said a language is faithful to its author.
- **A record of a theme's values cannot hold a part's look today.** `ThemeRecordShape.Refusal` refuses any member
  that is abstract ("abstract, so which type it holds only the run knows"), and `PartStyle.Background` is a
  `ThemeBrush` whose `Shape` is the abstract `Brush`. So `context.Theme.Values.Get<ChartTheme>()` is EQ2020 where
  eqc lowers the read, and `With(values: [new ChartTheme { … }])` is EQ3108 in an app, as soon as the record holds
  one part look (read in `src/Shared/ThemeRecordShape.cs`; not compiled here). The wire itself knows better:
  `EqJson` writes "a closed hierarchy of the vocabulary (`Brush`, `OpacityGradient`)" by its kind. And the browser
  revives a record member by member through hydration specs, which `ThemeColor`, `ThemeShadow` and
  `ThemeBorderSide` carry in `theme-slots.ts` and `PartStyle`, `PartDiff`, `ThemeBrush` and `ThemeBorder` do not.
  No test puts a part look in a theme's values (`ThemeValuesCrossingTests` and its three pages hold none).
- **A slot crosses in one form and a value in another.** A slot of `IAppTheme` is written by
  `ThemeBridge.SlotJson`, which has a form for every kind of member a look is made of and reads a nested record
  only when it is the vocabulary's (`type.Assembly == typeof(IAppTheme).Assembly`); its mirror is a class written
  by hand in `theme-slots.ts`, in the runtime's core. A record of `Values` is written by the Server Action's
  serializer and revived on the twin eqc wrote, which only a page that reaches it imports.
- **`With(values:)` replaces a record whole** (`ThemeValues.With`: "a record replaces the one of its type"), where
  `With(button:)` merges member by member. A subtree that restates a chart's grid would drop every other member a
  theme stated.
- **The census already moves a record carried in values** (`ThemeSlot.CarriedIn`, `MovedTheme.Values`), used by
  its own two tests alone. It walks a nested record only when it is the vocabulary's (`ThemeSlot.IsRecord`), and
  the catalog's census is built from `ThemeSlot.OfTheTheme()`, which lists properties of `IAppTheme`.
- **`Mermaid` is not in a package beside the catalog.** It is `src/eQuantic.UI.Components/Mermaid.cs`, and both
  baselines file it under `code-and-documents`, with `Markdown`, which builds one for a fence. The issue's reason
  for a package's record ("a slot on `IAppTheme` would make the vocabulary know them") does not reach it. The
  census has no line for it: the catalog's plausible string is no graph, so `Mermaid` answers a `CodeBlock`.
- **`Mermaid` writes every look it draws**: an edge in `theme.BorderStrong` 2 wide, a node on `theme.Surface`
  under a 1dp `BorderStrong` with a corner of 6, a label's chip on `theme.Background` with a corner of 6 and a
  padding of 6 and 1, three type roles, an arrowhead of 9; and `MermaidLayout` seven distances (a node 36 tall,
  ranks 48 apart, siblings 32, a margin of 16; a lifeline from 52, messages 44 apart, participants 56).
- **The spreadsheet's package IS beside the catalog, and its slot is the vocabulary's**: `eQuantic.UI.Spreadsheets`
  reads `IAppTheme.Sheet`, 17 colours and a list of tones (`SheetTheme.cs`). The census lists 32 looks of
  `Spreadsheet`, `FormulaBar`, `NameBox` and `StatusBar` no theme moves (a 1dp border on each, three heights, two
  paddings, a type role) and ten colours it cannot see move anything, since it draws a sheet with no selection.
  What `Spreadsheet.cs` writes beyond the colours: `HeaderWidth` 44, `HeaderHeight` 26, `NumberPadding` 8,
  `CellPadding` 6 and 4, a cell in `TypeRole.BodyM` and a header in `TypeRole.Caption`, gridlines 0.5 and 1 wide,
  a range's outline 1.5, the active cell's 2, a fill handle of 7, an entry in error bordered in
  `Colors(Variant.Destructive).Base`, a dimmed outline at 0.45.
- **`DashedOutline.cs` draws a pointed range's dashes as small boxes** because "the vocabulary has no dashed
  border". It has one since #712 (`BorderLine.Dashed`).
- **`ICanvasPainter.Line` draws a solid line**: `Line(Point from, Point to, ColorToken color, float strokeWidth)`.
- **The apps.** eQuantic.Auth's site draws its documentation's diagrams with `new Mermaid(…)` and forwards
  `Sheet` in a theme of its own; none of the five states a member of `SheetTheme` or builds a `BarChart` (searched
  on 2026-12-27).

## Decisions

### D1. A package's record: a part's look crosses in a theme's values, and a record says how it is laid over

`eQuantic.UI.Charts` declares its look in a record of its own, carried in `IAppTheme.Values`, as the issue and the
plan's C9 say. For that to hold, #2464's mechanism changes in three places.

```csharp
namespace eQuantic.UI.Primitives;

/// A record of a theme's values that is laid over the one beneath it member by member, as a slot of the theme is.
public interface IMergedValue
{
    /// This record's members laid over <paramref name="under"/>'s, a record of its own type.
    object MergedOver(object under);
}
```

1. **A part's look has a form on a value's wire.** `ThemeRecordShape` accepts an abstract type of the vocabulary
   that the wire writes by its kind, by the definition `EqJson` already has, and a test holds the analyzer's list
   to the wire's. `PartStyle`, `PartDiff`, `ThemeBrush` and `ThemeBorder` gain hydration specs beside the three
   that have one. `ThemeValuesCrossingTests` gains a record with a part look whose every member is stated, derived
   from `PartStyle`'s members by reflection, so a member a later slice adds fails there until it crosses.
2. **A record that implements `IMergedValue` is laid over the theme's, not put in its place.** `ThemeValues.With`
   asks the record given (`laid[at] = record is IMergedValue merged ? merged.MergedOver(laid[at]) : record`): an
   interface call, so a Photon app compiled ahead of time loses nothing, and the browser's twin answers the same
   member. A record that does not implement it replaces, as #2464 specified.
3. **The census moves it** (D3).

How a component reads it, the slot order of `docs/ELEMENT-TREE-PLAN.md` 3.10 unchanged:

```csharp
var look = ChartTheme.Merge(ChartTheme.Merge(ChartTheme.Default, context.Theme.Values.Get<ChartTheme>()), style);
```

- **The defaults when the theme says nothing** are the record's own `Default`, written in roles, so a chart under
  any theme is drawn in that theme's colours and type.
- **How it crosses.** A theme that carries the record writes it in its JSON's `values`, under
  `eQuantic.UI.Charts.ChartTheme`, by the Server Action's serializer; the browser revives it on the record's twin
  at its first read. The twin is a module of the runtime's set, as `BarChart`'s is (`eQuantic.UI.Charts` is
  provided by the runtime), which a page with no chart never imports. A theme that carries none sends the JSON it
  sent, byte for byte, and the browser reads the twin's `Default`. On Photon the record is read as it is.
- **Why not the slot's form.** `SlotJson` could write the record, and its mirror would be a class written by hand
  in the core, served to every page. The value's form costs the four hydration specs once, and they serve every
  package after this one: a language's own component in #2454 states its look the same way.

### D2. The chart's record

```csharp
namespace eQuantic.UI.Charts;

public sealed record ChartTheme : IMergedValue
{
    public PartStyle? Title { get; init; }
    public PartStyle? Subtitle { get; init; }
    public ChartLegendTheme? Legend { get; init; }
    public ChartAxisTheme? ValueAxis { get; init; }
    public ChartAxisTheme? CategoryAxis { get; init; }
    public ThemeBorderSide? Baseline { get; init; }   // the line the bars stand on
    public ChartBarTheme? Bar { get; init; }
    public ChartTooltipTheme? Tooltip { get; init; }
    public ButtonTheme? Toggle { get; init; }         // "show as a table", its `style:`
    public TableTheme? Table { get; init; }           // the table view's `style:`
    public Space? Gap { get; init; }                  // between the title, the legend, the plot and the footer
    public float? PlotHeight { get; init; }           // 240
    public static ChartTheme Default { get; }
    public static ChartTheme? Merge(ChartTheme? under, ChartTheme? over);
}
public sealed record ChartAxisTheme
{
    public ThemeBorderSide? Line { get; init; }       // the axis's own line; none where its width is 0
    public ThemeBorderSide? Grid { get; init; }       // a line from each tick across the plot
    public ThemeBorderSide? Tick { get; init; }
    public float? TickLength { get; init; }
    public PartStyle? Label { get; init; }            // a tick's label: type, ink
    public PartStyle? Title { get; init; }
    public Space? LabelGap { get; init; }
    public float? MinBand { get; init; }              // 48 for values; 96, fixed, for categories
}
public sealed record ChartLegendTheme
{
    public PartStyle? Swatch, Label;                  // at rest
    public PartStyle? HiddenSwatch, HiddenLabel;      // laid over a series the legend hides
    public Space? Gap, RunGap, SwatchGap;
}
public sealed record ChartBarTheme
{
    public float? MaxThickness, EndRadius;            // 24, 4
    public Space? Gap;                                // 2: the surface between two touching fills
    public float? HoverOpacity;                       // 0.8
}
public sealed record ChartTooltipTheme { PartStyle? Container, Category, Value, Series, Swatch; Space? Gap; }
```

- **A line a theme states is a `ThemeBorderSide`**: a width, a colour by role and a `BorderLine`, the value #712
  gave a border's side. A grid, a tick, an axis's line and the baseline are that, and "none" is a width of zero,
  which is how Fluent and G2 leave the axis's line out.
- **`ValueAxis` and `CategoryAxis`** are one record twice, since an author states them alike and the chart draws
  them apart; G2 states an axis by its side, and the chart lays its orientation over these two.
- **A series' colour stays the data palette's** (`IAppTheme.Data`), and text never wears it
  (`docs/CHARTS-PLAN.md`, "Text never wears the data colour"). `Swatch` states a swatch's size and corners, never
  its fill.
- **The marks join the record**, against `docs/CHARTS-PLAN.md`'s "fixed, not styled": a bar's end and thickness
  are an author's as much as its axis (G2's bar is square at 0.95; this layer's is round-ended at 24), and
  `Default` states today's four numbers, so nothing moves. It is a slice of its own (V3) because it only adds, and
  an owner's question because it reverses a decision.
- **A label's width is still arithmetic over its text** (`CaptionCharWidth = 7`, "the widest a 12sp digit or
  separator gets on either target"), so the band is the same on the server, in the browser and on Photon. The
  constant is the width of a digit in the label's type, and it becomes `Label`'s size times the same ratio
  (7 over 12), so a theme that states a larger label gets a wider band.
- `BarChart(…, style: ChartTheme?)`, and `ChartsUI.BarChart` mirrors it. `BarChart.MinValueAxisWidth`,
  `.CategoryAxisWidth` and `.DefaultPlotHeight` go into the record.

### D3. The census moves a package's record, and reads what a canvas draws

- **Which records.** Every exported record of the assemblies the catalog is derived from
  (`ComponentCatalog.Derive`) that implements `IMergedValue` and states a static `Default` of its own type is a
  slot carried in values (`ThemeSlot.CarriedIn`), and the probe theme carries each `Default`
  (`new ProbeTheme(values)`, which exists). `TheCensus_ReachesEveryComponentAndEverySlot` asserts the list is not
  empty and names `ChartTheme`.
- **Which members.** `ThemeSlot.IsRecord` takes a record of the slot's own assembly as it takes the vocabulary's,
  so `ChartAxisTheme`'s members are leaves, each moved to a second value.
- **A canvas.** `LookWalk` runs a `Canvas`'s draw against a painter that records, at one fixed size, and reads
  each call's looks as it reads a box's: a fill's colour and corner, a line's colour, width and dash. Where a
  call's rectangle stands is layout and no look, as a bar's height already is (`README.md`, "What changes when only
  the data does"). So the gridlines, the baseline and a bar's end are lines of the chart's baseline until the
  record moves them.
- A second value for a `ThemeBorderSide` and for a `Space` is one more candidate of `SlotLeaf`, as each slice
  before this one added its own.

### D4. A canvas line states its dash (R30)

`ICanvasPainter.Line` takes the line's `BorderLine`, the vocabulary's word since #712, drawn as a border's side is
(the lengths `BorderLine`'s summary states) by the web's canvas, by Photon's painter and by the reference backend:

```csharp
void Line(Point from, Point to, ColorToken color, float strokeWidth, BorderLine line = BorderLine.Solid);
```

It is what a dashed grid needs (G2's `gridLineDash: [3, 4]`), and `ChartAxisTheme.Grid.Line` is not drawn until it
lands. G2 states its own dash lengths, and a `BorderLine` states none: whether a line carries its run and gap is
under "Open". Proposed under #2451, since it is a paint primitive; it only adds.

### D5. The diagram's slot is the theme's

```csharp
public interface IAppTheme { DiagramTheme? Diagram => null; }
public sealed record DiagramTheme
{
    public DiagramParts? Rest { get; init; }
    public DiagramParts? Sequence { get; init; }     // laid over for a sequence diagram
    public Space? RankGap, SiblingGap, Margin;       // a flowchart: 48, 32, 16
    public Space? MessageGap, ParticipantGap;        // a sequence diagram: 44, 56
    public float? NodeHeight, LifelineTop;           // 36, 52
    public CodeTheme? Fallback { get; init; }        // the source shown as code when it is no diagram this draws
    public static DiagramTheme Default { get; }
    public static DiagramTheme? Merge(DiagramTheme? under, DiagramTheme? over);
}
public sealed record DiagramParts
{
    public PartStyle? Node { get; init; }            // a box: fill, border, corners, inset, its label's type and ink
    public PartStyle? Decision { get; init; }        // the rhombus: its fill, its outline, its label
    public ThemeBorderSide? Line { get; init; }      // an edge, a lifeline, a message
    public PartStyle? Arrowhead { get; init; }       // its size and its ink
    public PartStyle? Label { get; init; }           // the chip on an edge or over a message
}
```

- **A slot of `IAppTheme`, where the issue says "`Mermaid`'s likewise"**, for three facts of the tree. `Mermaid`
  is a component of the catalog's own assembly, whose every other family has its slot there. Its family in both
  baselines is the document's. And `Markdown` builds a diagram for a fence, so `MarkdownTheme.Diagram` lays a
  document's own look over the theme's (#2576's D6), which a record declared in `eQuantic.UI.Components` could not
  be: the vocabulary cannot name a type of a package above it. `Mermaid(source, style: DiagramTheme?)` and
  `With(diagram:)`.
- **A rounded node and a circle keep their shape**: a corner of half the height is what `(text)` and `((text))`
  mean in the grammar, so it is laid after the look. A rhombus is drawn as two shapes, one inside the other by the
  outline's width, so `Decision.Border`'s width is that inset (3 today).
- **`Line`'s width is read twice today**, `MermaidLayout.LineThickness` and `Mermaid.EdgeWidth`, both 2. It is one
  member.
- **The layout works in whole dp.** "The layout keeps to integers and exact halves so both compilations place
  every box on identical numbers" (`Mermaid.cs`), so `MermaidLayout.Solve` takes the distances resolved against the
  theme's scale and rounded to whole dp, and a `NodeHeight` or a line's width that is no whole number is refused
  where the slot is read, naming the member.
- **`Fallback`** is the code slot laid over for the fence shown as code, handed as that block's `style:`.
- The census builds a flowchart with a decision, a labelled edge and each node shape, and a sequence diagram, by
  an override in `ComponentCatalog.Overrides`; `Mermaid`'s `kept:` line leaves the customization baseline.

### D6. What the spreadsheet's slot lacks

A colour per thing, and nothing else of any thing. Restated as parts, with the 17 colours folded in:

```csharp
public sealed record SheetTheme
{
    public SheetParts? Rest { get; init; }
    public SheetParts? InSelection { get; init; }      // laid over a header the selection's band crosses
    public SheetParts? WholeSelected { get; init; }    // laid over a header whose whole column or row is selected
    public SheetTheme? Unfocused { get; init; }        // laid over while the grid does not hold the keyboard
    public PartStyle? Range { get; init; }             // a range of more than one cell: its fill and its outline
    public PartStyle? ActiveCell { get; init; }        // its outline
    public PartStyle? FillHandle { get; init; }        // its size, its fill, the line around it
    public PartStyle? FillPreview { get; init; }
    public PartStyle? PointedRange { get; init; }      // the range a formula points at: its outline's width and line
    public PartStyle? Editor { get; init; }            // the cell's editor
    public PartStyle? InvalidEditor { get; init; }     // laid over while what it holds is refused
    public PartStyle? ProblemNote { get; init; }
    public ThemeColor? EntrySelection { get; init; }
    public IReadOnlyList<ColorToken>? References { get; init; }   // unchanged
    public SheetBarTheme? FormulaBar, NameBox, StatusBar;
    public CodeListTheme? Completion { get; init; }    // a formula's completion list (#2576's)
    public CodeNoteTheme? Note { get; init; }          // a function's signature
    public float? HeaderWidth, HeaderHeight;           // 44 at least, 26
    public static SheetTheme Default { get; }
    public static SheetTheme? Merge(SheetTheme? under, SheetTheme? over);
}
public sealed record SheetParts { PartStyle? Header, Cell; ThemeBorderSide? Gridline; }
public sealed record SheetBarTheme { PartStyle? Container, Text, Item; Space? Gap; float? Width; }
```

| The colour today | Its place |
|---|---|
| `Gridline` | `Rest.Gridline`, with the width the grid writes (0.5 a side) |
| `HeaderBackground`, `HeaderText` | `Rest.Header` |
| `HeaderSelectedBackground`, `HeaderSelectedText` | `InSelection.Header` |
| `HeaderWholeBackground`, `HeaderWholeText` | `WholeSelected.Header` |
| `CellBackground`, `CellText` | `Rest.Cell`, with its type (`BodyM`) and its padding (6 and 4) |
| `RangeFill`, `RangeOutline` | `Range` |
| `ActiveOutline` | `ActiveCell.Border` and `Editor.Border` |
| `FillPreview`, `FillHandle` | `FillPreview.Border`, `FillHandle.Background` |
| `EntrySelection` | `EntrySelection` |
| `DimmedRangeFill`, `DimmedOutline` | `Unfocused.Range`, `Unfocused.ActiveCell` |

- **`Unfocused` is the whole slot laid over**, as `CodeTheme.Inverse` is: what a grid without the keyboard dims
  is the theme's to say, and today it is two colours.
- **A header's and a cell's sizes are the engine's geometry too.** The grid's window, a caret's rectangle and a
  resize are computed from `HeaderWidth`, `HeaderHeight` and the cell's padding, so the sheet resolves them once
  per build and hands the same numbers to the model, as the code surface does its inset. A row's height and a
  column's width are the document's, never a look.
- **`PointedRange`** states the outline's width and its `BorderLine`. `Default` keeps `DashedOutline`'s marching
  dashes of 4 and 3, which are Excel's and no `BorderLine`'s lengths; a theme that states `BorderLine.Dashed` gets
  the border #712 draws. Its colour is the reference's tone, which is data.
- **The formula bar's completion list and notes are the code slot's records**, since they are built by the code
  editor's own builder (`CodeOffers.Build`, with `CodeBlock.MetricsFor`).
- `IAppTheme.Sheet` stays where it is. The slot's JSON gains its parts as every slot's did, and the browser still
  derives the references' tones when the slot states none.
- The census draws a sheet with a range, a whole column selected, a cell being edited with a refused entry, a
  pointed range and a fill preview, focused and not, so no member moves nothing.

### D7. Right to left, long content, the first paint, what is heard

| Question | Answer |
|---|---|
| Right to left | a chart's value axis and its legend follow the page, as today; a diagram reads left to right in every language (#1568); a sheet's columns follow the page, as today |
| Content too long | a tick's label and a category's name are one line, cut; a legend wraps (`RunGap`); a node's label is two lines; a cell's text is cut by its neighbour, as today |
| Many items | a ninth series is refused by name; a sheet builds the cells in view and resolves its slot once per build |
| An empty state | a chart with no series draws its axes; a source that is no diagram is `Fallback`; an empty sheet is its grid |
| The server's first paint | the chrome is nodes, drawn whole; a canvas is drawn in the browser and on Photon, as today |
| What a screen reader hears, and the keys | unchanged: a chart's table view, a legend's buttons, a sheet's grid and its announcements. No role, name or key moves |

### D8. What each language states

**`PhotonTheme`** carries no `ChartTheme` and answers `DiagramTheme.Default` and `SheetTheme.Default`: what the
components draw today, in roles, so no pin and no golden moves.

**`MaterialTheme`** states none of the three: Material 3 specifies no chart, no diagram and no spreadsheet, so
each is its `Default`'s anatomy in Material's roles and type, said beside it.

**A language that states a chart** (Fluent 2 from `useCartesianChartStyles`, Ant Design from G2's theme, in #2454)
fills a `ChartTheme`. Its package references the vocabulary only, and the record is `eQuantic.UI.Charts`': who
writes it is the first question under "Open".

Not stated, because not read: Fluent's axis title and tooltip (`getAxisTitleStyle` and `getTooltipStyle` were not
found in the two files read); G2's tooltip; Carbon's chart styles (404); Mermaid's variables; any spreadsheet's
published tokens.

### D9. Where this meets spacing as a theme token (#2448)

#2448's design says `BarChartLayout.Gap` "stays a `const float` (chart geometry, not a step)" and that the
spreadsheet's paddings "keep `EdgeInsets`". Whichever lands second writes these:

| A spacing: `Space?` once #2448 is on `main` | A size: `float?` either way |
|---|---|
| `ChartTheme.Gap`; `ChartAxisTheme.LabelGap`; `ChartLegendTheme.Gap`, `.RunGap`, `.SwatchGap`; `ChartTooltipTheme.Gap` | `ChartTheme.PlotHeight`; `ChartAxisTheme.TickLength`, `.MinBand`; `ChartBarTheme.MaxThickness`, `.EndRadius`, `.HoverOpacity` |
| `ChartBarTheme.Gap`, which #2448 keeps a constant: a record's member, 2dp by default, a literal off the scale's steps | every `ThemeBorderSide.Width` |
| `DiagramTheme.RankGap`, `.SiblingGap`, `.Margin`, `.MessageGap`, `.ParticipantGap`, each rounded to whole dp where the layout reads it | `DiagramTheme.NodeHeight`, `.LifelineTop` |
| `SheetBarTheme.Gap`; every `PartStyle.Padding` (a cell's, a header's, a bar's, a node's, a label's) | `SheetTheme.HeaderWidth`, `.HeaderHeight`; `SheetBarTheme.Width`; every `PartStyle.Width` and `.Height` |

Each `Default` states a spacing as the step the component writes today where it writes a step, and as its literal
where it writes a number (a cell's 6 and 4, a label's 6 and 1). `Spreadsheet.CellPadding`, a public static, goes
into `Rest.Cell.Padding`.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A part's look in a theme's values | the Server Action's JSON, revived by hydration specs on the record's twin | read as it is | a chart is refused in an email, as a canvas is | `ThemeValuesCrossingTests` with a part look whose every member is stated; the analyzer's list held to the wire's; EQ3108 and EQ2020 still refuse a delegate |
| A record laid over the theme's | the twin's `mergedOver` | the interface's | none | `ThemeValuesTests`: a subtree that restates one member keeps every other, on both |
| The chart's record | nodes and a canvas, as today | the same | none | the census, with its recording painter: `charts.baseline.txt` holds only `kept:`; no member of `ChartTheme` moves nothing; a golden of the default chart unchanged on both targets |
| A dashed line on a canvas | `setLineDash` with the lengths a border's side has | the dashed stroke #712 draws | none | a cross-pin of the dashes' rectangles on both targets and the reference backend |
| The diagram's slot | a part look becomes a `BoxStyle`; the slot crosses as every slot does | read directly | a diagram is drawn | `ThemeSlotsTests`; the census with a flowchart and a sequence diagram; the layout's pinned fixture (`mermaid-layout.txt`) unchanged under `Default` |
| The sheet's parts | the same | the same | none | the census with a selection, an editor and a pointed range; a caret's rectangle on both targets under a slot whose cell states another padding |

**What a target itself cannot do.** Nothing new. An email draws no chart and no sheet, which it never drew.

## The slices

The plan gave the family 5 points. It is 29, in five slices.

| # | What holds | Type | Points | Breaks or adds | Issue | Depends on |
|---|---|---|---|---|---|---|
| V1 | A part's look is carried in a theme's values, and a record laid over a theme merges with it | User Story | 8 | adds | new, under #2450 (beside #2464) | none |
| V2 | A chart's title, legend, axes and tooltip take their look from a record of its package | User Story | 5 | breaks | new, under #2577 | V1 |
| V3 | A chart's marks take their look from its record, and a line on a canvas states its dash | User Story | 3 | adds | new, under #2451 | V2 |
| G1 | A diagram's nodes, lines and labels take their look from the theme | User Story | 5 | breaks | new, under #2577 | #2576's E1 (`Fallback`) |
| S1 | A spreadsheet's headers, cells, selection, editor and bars take their look from its slot | User Story | 8 | breaks | new, under #2577 | #2576's E3 (the list's and the note's records) |

**Breaks, so before the tag: 18** (V2: three public constants of `BarChart` go; G1: `With` gains a parameter; S1:
the 17 colours of `SheetTheme` and `Spreadsheet`'s public constants go). **Adds: 11** (V1, which V2 waits for, so
it is before the tag in fact; V3, which can follow).

#2577 stays as the parent and closes with the last of V2, G1 and S1. That slice's last task is the feature's: every
family's census file is read, each remaining line is a `kept:` one or carries the issue that owns it, and #938's
and #2452's done-when are read against them.

## The surface that moves

Arrive: `IMergedValue`; `ChartTheme`, `ChartAxisTheme`, `ChartLegendTheme`, `ChartBarTheme`, `ChartTooltipTheme`;
`style:` on `BarChart` and `Mermaid`; `ICanvasPainter.Line`'s fifth parameter; `DiagramTheme`, `DiagramParts`,
`IAppTheme.Diagram`, `With(diagram:)`; `SheetParts`, `SheetBarTheme` and `SheetTheme`'s members of D6.

Go: `BarChart.MinValueAxisWidth`, `.CategoryAxisWidth`, `.DefaultPlotHeight`; with V3,
`BarChartLayout.MaxThickness`, `.Gap`, `.DataEndRadius`; the 17 colours of `SheetTheme`;
`Spreadsheet.HeaderWidth`, `.HeaderHeight`, `.NumberPadding`, `.CellPadding`, `.FillHandle`. The lines an app meets:

- `new SheetTheme { Gridline = c }` is `new SheetTheme { Rest = new() { Gridline = new ThemeBorderSide(0.5f, c) } }`.
- `HeaderBackground = c` is `Rest = new() { Header = new() { Background = c } }`.
- `ActiveOutline = c` is `ActiveCell = new() { Border = new ThemeBorder(2, c) }`.
- `BarChart(series, categories, plotHeight: BarChart.DefaultPlotHeight)` drops the argument.
- A theme written by hand that forwards `Sheet` (eQuantic.Auth's does) writes nothing.

Beside the C#: `shared/theme-slots.ts` (the diagram's and the sheet's mirrors, the four hydration specs),
`shared/value-types.ts`, `shared/nodes.ts` (`ICanvasPainter`), the bridge's pinned JSON,
`docs/design/tokens.json`, `docs/CHARTS-PLAN.md` (section 3), the served runtime's delta, the wiki's Charts,
Components and Lists and Data pages in five languages under each release's mark, and the Upgrading entry. The
company site's `src/` is searched for `SheetTheme` and `BarChart` in each slice.

## Open, the owner's

Each recommendation first.

1. **Who states a chart's look for a design language.** A language's package references the vocabulary only, and
   `ChartTheme` is `eQuantic.UI.Charts`'. Recommended: a language's package that states a chart references
   `eQuantic.UI.Charts`, which the SDK already gives every app (`Sdk.props`), and the frame's sentence is amended to
   say "the vocabulary, and the SDK's packages whose looks it states". The other answer is the record in the
   vocabulary, a slot `IAppTheme.Charts` beside `Data`, which the vocabulary already has for a chart's colours: any
   language states it with no reference, `With(charts:)` merges as every slot does and V1 is not needed for it, at
   the price of the vocabulary naming an axis and of a mirror in the core for every page. It must be settled before
   V2, since the record's assembly is its contract.
2. **One rule for the SDK's own packages.** The spreadsheet is beside the catalog and its slot is the
   vocabulary's; the chart is beside it and its record is its own; the diagram is in the catalog and its slot is
   the vocabulary's. Recommended: leave `Sheet` where #938 put it, and write the rule down in the frame: a slot of
   `IAppTheme` for what the vocabulary or the catalog draws and for what a slot already names; a record of its
   package for everything else.
3. **The diagram as a slot** (D5), against the issue's words. Recommended: yes, for the three facts there.
4. **The marks in the record** (V3), against `docs/CHARTS-PLAN.md`. Recommended: yes, with today's numbers as the
   default; the eight-hue ceiling and "text never wears the data colour" stay rules of the layer.
5. **A dashed line's lengths.** G2's grid is `[3, 4]`; a `BorderLine` is the browser's own lengths. Recommended:
   `BorderLine` now, and a run and a gap on the line with the language that states them (#2454).
6. **The split and its 29 points.** Recommended: as tabled; V3 after the tag if the tag is near.
7. **`PointedRange`'s dashes.** Recommended: keep `DashedOutline`'s 4 and 3 as the default, and correct its
   summary, which says the vocabulary has no dashed border.
8. **The names**: `IMergedValue` and `MergedOver`, `ChartTheme`, `Baseline`, `MinBand`, `DiagramTheme`, `Rest` and
   `Sequence`, `Decision`, `Fallback`, `SheetParts`, `InSelection`, `WholeSelected`, `Unfocused`, `PointedRange`.

## Sources, each read on 2026-12-27

- Flutter: <https://api.flutter.dev/flutter/material/ThemeExtension-class.html>
- Fluent UI React's charts at `master`:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/charts/react-charts/library/src/components/CommonComponents/useCartesianChartStyles.styles.ts>
  (and `utilities/utilities.ts` and `utilities/index.ts`, which hold neither of the two helpers it names)
- G2 at `v5`: <https://raw.githubusercontent.com/antvis/G2/v5/src/theme/create.ts>
- Primer's tokens at `main`:
  <https://raw.githubusercontent.com/primer/primitives/main/src/tokens/functional/color/data-vis.json5>
- VS Code, the theme colour reference: <https://code.visualstudio.com/api/references/theme-color>
- Apple, from each page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/charts.json>,
  <https://developer.apple.com/tutorials/data/documentation/charts/axismarks.json>,
  <https://developer.apple.com/tutorials/data/documentation/charts/customizing-axes-in-swift-charts.json>
- Carbon, axes and labels: <https://carbondesignsystem.com/data-visualization/axes-and-labels/>
- Mermaid, theming: <https://mermaid.js.org/config/theming.html>
- Compose Material 3's token folder at `androidx-main`, through GitHub's API (read to `MeasurementTokens.kt`)

Not reached: Mermaid's `theme-base.js` and its `docs/config/theming.md` on GitHub (404 on three addresses);
`carbon-charts`' `_axis.scss` and `_grid.scss` (404); AG Grid's parameters, whose page names four and points to a
reference that was not read. Not read: <https://m3.material.io>; Fluent's legend and tooltip styles; G2's dark
theme and its token values (`create.ts` takes them as arguments); Polaris's and the Atlassian Design System's data
visualization; Fluent UI Blazor; any spreadsheet's published tokens; a device or a simulator. Not measured:
anything, EQ2020 on a record that holds a part look included. Group 1 of the tasks is what this rests on.
