# A chart, a diagram and the spreadsheet take every part's look from the theme

Designs #2577 (slice 15 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue
of feature #2452 of epic #1035, and that feature's last. It is the whole family's design: measured against what
fidelity to the authors needs and against what `ThemeValues` does today, it is 29 points and not the plan's 5, so it
is delivered in five slices (`design.md`, "The slices"), each with a change of its own that takes over its task
group and its requirements.

## Why

A chart has the data palette and nothing else. `BarChart` writes 27 looks of its chrome that no theme moves
(`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/charts.baseline.txt`), and its gridlines, its baseline
and its bars are drawn by a callback the census cannot read. `Mermaid` writes every look it draws, and the census
has never drawn one. The spreadsheet's slot is 17 colours and a list of tones: every width, height, padding and type
of the grid and its three bars is written in `eQuantic.UI.Spreadsheets`.

Read in their own files on 2026-12-27: Fluent's charts draw tick and grid lines in the foreground colour at 0.2 and
no axis line, with labels in Caption 2 strong; Ant Design's draw a grid half a pixel wide, dashed, and labels of 12
at 45%. Neither can be written here.

The route the issue names for a package's look, a record in the theme's `Values`, does not carry one today. A
record that holds a `PartStyle` is refused when the app builds (its fill's shape is an abstract type, which the
analyzer refuses although the wire writes it), four of the types a look is made of have no way back from the
wire's JSON in the browser, and a record laid over a theme's for a subtree replaces it whole where a slot merges.

## What Changes

- **A part's look is carried in a theme's values**: the analyzer accepts what the wire already writes, and the
  browser revives `PartStyle`, `PartDiff`, `ThemeBrush` and `ThemeBorder` as it does a colour.
- **A record says how it is laid over another** (`IMergedValue`), and `With(values:)` merges such a record with
  the theme's, member by member, as it merges a slot.
- **`eQuantic.UI.Charts` declares `ChartTheme`**: a title, a legend, two axes (their line, grid, ticks, labels and
  title), the baseline, a tooltip, and the marks. `BarChart` reads it from the theme's values, then its own
  `style:`, over the record's `Default`, which is written in the theme's roles.
- **The census moves a package's record as it moves a slot, and reads what a canvas draws**, so a chart's marks
  are held like every other look.
- **A line on a canvas states its dash**, the vocabulary's `BorderLine`, drawn by every realizer.
- **The diagram's look is a slot of the theme**, `IAppTheme.Diagram`, not a package's record: `Mermaid` is a
  component of the catalog, and a rendered document lays its own diagram look over the theme's.
- **The spreadsheet's slot gains its parts**: a header and a cell at rest and under the selection, the gridline,
  a range, the active cell, the fill handle, the editor, the three bars, and a whole slot laid over while the grid
  does not hold the keyboard. Its 17 colours fold into them.

## For an app

An app that states none of the three writes nothing, and is drawn as it was. One that states a sheet's colour
writes the part: `new SheetTheme { HeaderBackground = c }` is `new SheetTheme { Rest = new() { Header = new() {
Background = c } } }`. A chart's look is stated once for the app,
`theme.With(values: [new ChartTheme { ValueAxis = new() { Grid = new ThemeBorderSide(1, ColorRole.Border,
BorderLine.Dashed) } } ])`, or on one chart with `style:`. None of the five apps measured states a member of
`SheetTheme` or builds a chart (searched on 2026-12-27).

## Capabilities

### New Capabilities

- `charts`: a chart's look is its package's record, and a line on a canvas states its dash.

### Modified Capabilities

- `theme-values`: a part's look crosses in a theme's values; a record that says how is laid over member by member.
- `theme-slots`: the diagram's slot; the spreadsheet's parts.
- `catalog-look`: the census moves a package's record and reads a canvas; the three families write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `IMergedValue`; `ThemeValues.With`; `ICanvasPainter.Line`;
  `DiagramTheme`, `DiagramParts`, `IAppTheme.Diagram`, `With(diagram:)`; `SheetTheme`, `SheetParts`,
  `SheetBarTheme`. `PhotonTheme`.
- **Charts** (`eQuantic.UI.Charts`): `ChartTheme` and its four records; `BarChart`, `BarChartLayout`.
- **Components and Spreadsheets**: `Mermaid`, `MermaidLayout`; `Spreadsheet`, `FormulaBar`, `NameBox`,
  `StatusBar`, `SheetPalette`, `EntryDecorator`. The roles, the keys and what a screen reader hears do not change.
- **eqc and the analyzer**: `ThemeRecordShape` (EQ2020, EQ3108) accepts the closed hierarchies the wire writes.
- **Runtime**: hydration specs for four types in `theme-slots.ts`; `ThemeValues.with`; the diagram's and the
  sheet's mirrors; the painter's dash.
- **Realizers**: the web's canvas, Photon's painter and the reference backend draw a dashed line. Nothing else
  changes in a realizer.
- **Tests**: the census gains a recording painter and the package's records; `ComponentCatalog.Overrides` gains a
  flowchart, a sequence diagram and a sheet with a selection.
- **Public surface**: moves in `eQuantic.UI.Primitives`, `eQuantic.UI.Charts`, `eQuantic.UI.Components` and
  `eQuantic.UI.Spreadsheets`. **Developer surface outside C#**: does not move.
- **Principles** (`docs/PRINCIPLES.md`): 2, 5 (`Baseline`, `Decision`, `Unfocused`, `MergedOver`), 6, 13 and 15.
  It reverses one decision of `docs/CHARTS-PLAN.md` (the marks are constants) and says so; that one is the
  owner's.
