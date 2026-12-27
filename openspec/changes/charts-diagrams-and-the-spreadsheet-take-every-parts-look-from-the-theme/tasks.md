# Tasks

The five groups after the first are the five slices of `design.md`. Each is taken over by the change of its own
slice. A group's C# lands with its TypeScript twin in the same commits.

## 1. Measure what the design rests on

- [ ] 1.1 Compile a record that holds a `PartStyle`, read with `Values.Get<T>()` in a page and handed to
      `ThemeValues.Of` in an app: the diagnostics eqc and the analyzer give, written into `design.md` beside "The
      start, measured".
- [ ] 1.2 Write that record with the Server Action's serializer and revive it in the browser: which member of a
      part look comes back as itself and which does not, one by one.
- [ ] 1.3 Pin, before any edit: the goldens and the transpiled pins of `BarChart`, `Mermaid` and `Spreadsheet`;
      `mermaid-layout.txt`; what each says on the web and in Photon's semantics; `ThemeBridgeTests`; the census as
      cut.
- [ ] 1.4 Check: the pins of 1.3 are green on the branch as cut, on both targets.

## 2. A part's look in a theme's values (V1) (#3147)

- [ ] 2.1 `ThemeRecordShape` accepts an abstract type of the vocabulary the wire writes by its kind; a test holds
      its list to `EqJson`'s. EQ3108 and EQ2020 still refuse a delegate, a node and an interface.
- [ ] 2.2 Hydration specs for `PartStyle`, `PartDiff`, `ThemeBrush` and `ThemeBorder`, and for whatever 1.2 found
      does not come back.
- [ ] 2.3 `IMergedValue`; `ThemeValues.With` and its twin lay such a record over the one of its type.
- [ ] 2.4 The census: `ThemeSlot.IsRecord` takes a record of the slot's own assembly; the catalog's census lists
      every `IMergedValue` with a `Default` of the assemblies it derives, and the probe theme carries each.
- [ ] 2.5 Proof: `ThemeValuesCrossingTests` with a record whose part look states every member `PartStyle` has,
      derived by reflection, equal on the server and in the browser; a subtree that restates one member keeps the
      rest, on both targets; a record that does not implement the interface replaces, as before; `PhotonTheme`'s
      JSON byte for byte.

## 3. A chart's chrome (V2) (#3154)

- [ ] 3.1 `ChartTheme`, `ChartAxisTheme`, `ChartLegendTheme`, `ChartTooltipTheme` with `Merge` and `Default`;
      `BarChart(style:)` and its factory; the three public constants go.
- [ ] 3.2 `BarChart`: the title, the legend, the labels, the band widths from the label's type, the tooltip, the
      footer's button and the table view from the record; the gridlines, the ticks and the baseline from its lines.
- [ ] 3.3 The census reads a canvas through a recording painter; `charts.baseline.txt` regenerated, each
      remaining line `kept:` or V3's; the `kept:` line for a chart's style leaves the customization baseline.
- [ ] 3.4 Proof: the chart's goldens unchanged on both targets under `PhotonTheme`; a theme that carries a
      `ChartTheme` with no axis line and a grid at 0.2 draws it on both; a page with no chart imports no module
      of the record.

## 4. A chart's marks, and a dashed line on a canvas (V3) (#3155)

- [ ] 4.1 `ICanvasPainter.Line` takes a `BorderLine`; the web's canvas, Photon's painter and the reference
      backend draw it with a border side's lengths; the twin in `nodes.ts`.
- [ ] 4.2 `ChartBarTheme`; `BarChartLayout`'s three constants go; `docs/CHARTS-PLAN.md` section 3 says what
      changed and why.
- [ ] 4.3 Proof: a dashed grid's dashes at the same rectangles on both targets and the reference backend; a bar
      with a square end and one 16 thick drawn from a record; the remaining lines of `charts.baseline.txt` are
      `kept:`.

## 5. A diagram (G1) (#3151)

- [ ] 5.1 `DiagramTheme` and `DiagramParts` with `Merge` and `Default`; `IAppTheme.Diagram`, `OverriddenTheme`,
      `With(diagram:)`; the mirrors and the bridge's pin; `MarkdownTheme.Diagram` where #2576's M1 is on `main`.
- [ ] 5.2 `Mermaid(style:)`: each part from the slot; `MermaidLayout.Solve` takes the distances, resolved and
      rounded to whole dp; a size that is no whole number is refused by name.
- [ ] 5.3 `ComponentCatalog.Overrides`: a flowchart with a decision, a labelled edge and each node shape, and a
      sequence diagram. The lines the census then finds are moved, or `kept:`; `Mermaid`'s `kept:` line leaves the
      customization baseline; a source test.
- [ ] 5.4 Proof: `mermaid-layout.txt` unchanged under `Default`; the diagram's goldens unchanged on both targets;
      a theme whose `Sequence` states another line draws it in a sequence diagram alone.

## 6. The spreadsheet's parts (S1) (#3156)

- [ ] 6.1 `SheetTheme` as `design.md` states it, `SheetParts`, `SheetBarTheme`, with `Merge` and `Default`; the 17
      colours and `Spreadsheet`'s public constants go. The mirror, the bridge's pin, `SheetPalette`.
- [ ] 6.2 `Spreadsheet`, `FormulaBar`, `NameBox`, `StatusBar` and `EntryDecorator`: each part from the slot;
      `Unfocused` laid over; the header's sizes and the cell's padding resolved once and handed to the model.
- [ ] 6.3 The census draws a sheet with a range, a whole column, an editor with a refused entry, a pointed range
      and a fill preview, focused and not; its 42 lines regenerated, each remaining one `kept:`; the four lines of
      the customization baseline read again.
- [ ] 6.4 Proof: the sheet's goldens unchanged under `PhotonTheme`; a caret and a range's outline stand on their
      cell under a slot whose cell states another padding, on both targets; the references' tones derived as
      before where the slot states none; the grid's keys and announcements unchanged.
- [ ] 6.5 The feature's last check: every file under `Coverage/catalog-look/` read, each line `kept:` with its
      reason or carrying the issue that owns it, and #938's and #2452's done-when read against them, the result
      written on both issues.

## 7. The documents, in each slice

- [ ] 7.1 The wiki's Charts, Components and Lists and Data pages in five languages, each section under the mark of
      the release it ships in; the Upgrading entry for the lines of `design.md`.
- [ ] 7.2 The ledger entry under `docs/ledger/`, citing the slice's issue; `docs/design/tokens.json`; the served
      runtime's delta; the company site's `src/` searched for `SheetTheme` and `BarChart`.
- [ ] 7.3 The plan (`docs/design-systems/2452-…`): slice 15's row and paragraph; the frame's sentence on what a
      language's package references, as the owner settles it.
- [ ] 7.4 Check: `./scripts/check-openspec.sh`.
