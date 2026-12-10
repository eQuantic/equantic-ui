# Tasks

The groups follow the slicing of design decision 9: one group per sub-issue, in the order they land. Each
sub-issue's pull request also does the documentation tasks of group 8 for what it delivers.

## 1. The route: a package of write-once C# reaches the browser (7a)

- [ ] 1.1 eqc asks the type: one extension, `IsRuntimeProvided()` on the symbol, answering from the type's assembly
      (`RuntimeAssemblies`) before its namespace; every caller of `IsVocabularyNamespace` and
      `IsRuntimeProvidedNamespace` moves to it and the namespace-only methods go; prove it with a compiler test where a
      referenced assembly declares a type in `eQuantic.UI.Sheet.Formulas`, failing before the change (the type is
      imported from `@equantic/runtime`) and passing after
- [ ] 1.2 `EqSourceLibrary.marker`: the pack writes it at `tools/source`'s root with the project's Compile items and
      DefineConstants, from the same question `EQuanticProjectSources.targets` asks; a test reads a packed package and
      compares the marker with what its compiler compiled
- [ ] 1.3 `Sdk.targets` hands a marked package to eqc in the referenced-projects list (package mode, from
      `ReferencePathWithRefAssemblies` as the icon packs are found) and keeps a marked `ProjectReference` under the SDK's
      source root (source-tree mode); eqc reads the package's sources from the marker's list; verify with the
      referenced-projects test harness (`tests/eQuantic.UI.Compiler.Tests/ReferencedProjects`) over a solution with a
      third-party package, the spec's "A package written by someone else"
- [ ] 1.4 The project `eQuantic.UI.Sheet.Formulas` (surface class `contract`, `PublicAPI.Shipped.txt` empty and
      `Unshipped.txt`), referencing `eQuantic.UI.Sheet`, packed with its marker, listed where the release's packages are
      listed (`scripts/check-package-surface.cs` reads it)
- [ ] 1.5 Measure a cold build and a hot-reload rebuild of the dashboard sample with and without the package, record
      the numbers in the bench's file and a ceiling at twice them in a test that fails
- [ ] 1.6 Check against the real thing: pack the SDK and the package to a local feed (the wiki's BuildFlow recipe), build
      an app that references the package from it, and see its bundle hold the package's modules and its served
      `runtime.js` equal to an app's without it; the spec's "The consumer's path" and "An app that does not calculate"

## 2. The engine computes (7b)

- [ ] 2.1 Measure before writing: in .NET (`dotnet fsi`) and through the transpiler, whether
      `CultureInfo.CurrentCulture.TextInfo.ListSeparator`, `double.ToString("G15", CultureInfo.InvariantCulture)`,
      `Math.Round(x, n, MidpointRounding.AwayFromZero)` and `string.Compare(a, b, StringComparison.OrdinalIgnoreCase)`
      cross and answer as .NET does; a gap is filed and fixed in the transpiler first (principle 14)
- [ ] 2.2 The seam (`eQuantic.UI.Sheet`): `ISheetCalculator` as design decision 2 states it, `SheetCellInput`,
      `SheetShift`, `ISheetEntryAssist` declared; `SheetDocument` binds every write, binds and computes what it holds
      when a calculator is set, refuses a calculator a second document holds, and recalculates once per `SheetStep`;
      `SheetController(rows, cols, calculator)`; every controller command in one step; the `PublicAPI` lines and the
      `*REMOVED*` lines of the two members that change; the transpiled twins regenerated; verify engine tests for "Only
      what follows", "One step, one recalculation" and "A loaded value is followed" with a test calculator, each failing
      against #2206's seam
- [ ] 2.3 The parser: tokenizer and recursive descent, the formula nodes, normalisation on commit, the invalid entry
      refused with the code surface's `Invalid` and `Description` and the page's words (`SdkStrings`); verify the
      grammar requirement's scenarios, and a table of every operator pair pinned for precedence and associativity
- [ ] 2.4 The evaluator and `FormulaArguments`: coercion, comparison across kinds, error propagation without
      exceptions, dates; verify the "Values are computed as Excel computes them" scenarios
- [ ] 2.5 The graph: `Dictionary<long, FormulaNode>` read at bind and per changed cell, node objects walked in Kahn's
      order with no recursion, the area index for ranges, volatile cells, cycles holding 0 with `Circular`; the status
      bar's words and the surface's announcement; verify "A chain of 100 000 cells", "Two cells that read each other"
      and "The cycle broken"; the most plausible wrong fix (a recursive evaluation) fails the chain in the runtime
- [ ] 2.6 The catalogue: `FormulaCatalog`, `FormulaFunction`, `FormulaParameter`, `FormulaCategory`, tier 1 exactly as
      the spec lists it, `With` refusing a taken name, `Without`; verify the catalogue requirement's scenarios on both
      targets, the app's own function included
- [ ] 2.7 Excel's form stored, the culture's shown: `Display` and `Store` with the culture's decimal and list
      separators and boolean words; verify "Typed in Portuguese" and "The same sheet in two cultures"
- [ ] 2.8 The fixture: `formulas.fixture.tsv` written with every tier-1 function, operator and coercion case and each
      scenario's formula; the workbook saved once in Excel (design question 3); the test reading `<f>` and `<v>`; the
      known differences list, which may only shrink
- [ ] 2.9 Conformance: the twin of the package built through `AppBuild` over a test app that references it, the
      fixture's formulas run under Bun in `en-US`, `pt-BR`, `de-DE` and `fr-FR` against .NET; verify "The same on both
      targets"
- [ ] 2.10 The budget in the spreadsheet bench: the 100 000-cell chain's recalculation (100 ms .NET, 400 ms runtime)
      and its binding (twice its first measurement), the running-total sheet recorded; a test fails above each
- [ ] 2.11 Check against the real thing: the dashboard's `/sheet` in Chromium and PhotonDesktop's Spreadsheet section,
      with the package: formulas typed in `en-US` and `pt-BR`, an error, a cycle in the status bar and read aloud, a
      chain recalculated

## 3. References follow the grid (7c)

- [ ] 3.1 `Shift`: references moved by inserts and deletes, ranges widened and shrunk, `#REF!` written into the text;
      `ShiftRows`/`ShiftCols` follow only for the user's step, and the `SheetEdit` records the rewritten formulas'
      snapshots, which undo and redo restore after a shift that does not follow; verify every scenario of "References
      follow inserted and deleted rows and columns", the undo ones failing when undo re-derives from `#REF!`
- [ ] 3.2 `Relocate`: the fill (copy, handle and the chords), Ctrl+Enter and off-the-grid `#REF!`; a claimed line never a
      series; verify "Filled down and across", "Ctrl+Enter" and "Off the grid"
- [ ] 3.3 The copy remembered and the internal paste relocating; the clipboard carrying what cells show; verify "Copied
      and pasted inside the sheet, and from elsewhere", and that a sheet with no calculator copies what it copied before
- [ ] 3.4 `Move` and `SheetController.MoveRange`, one undo step; verify "A moved range takes its references along"
- [ ] 3.5 The fixture gains the structure cases, run in .NET and in the twin
- [ ] 3.6 Check against the real thing: in the dashboard and PhotonDesktop, rows and columns inserted and deleted under
      formulas from the context menu, a fill, a copy and paste, each undone

## 4. The editing experience (7d)

- [ ] 4.1 `ISheetEntryAssist` implemented by the package: the formula language's tokens, `References`, `ReferenceSlot`,
      `CycleAnchor`, the completion and signature providers over the catalogue; `SheetEntryLanguage` taking the
      assist's language for a claimed entry; engine tests for each
- [ ] 4.2 `SheetTheme.References` (default `DataPalette.Series`) in the vocabulary and its TypeScript twin; `EntryLines`
      drawing each reference's span in its tint; `Spreadsheet` outlining each range in the overlay layer; verify "Three
      references" and "A theme's colours" on both targets
- [ ] 4.3 `SheetEditMode.Point` (appended; `EnumValueAbiTests`), arrows, Shift, a press and a drag writing references,
      F2 switching; verify "Arrows and Shift" and "A press after an operator" through the web's door and Photon's host
- [ ] 4.4 F4 (⌘T on a Mac) through the keymap as a command; verify "The cycle"
- [ ] 4.5 The completion list and the argument hint drawn over the grid and under the formula bar from the entry's
      sessions (design question 4 settled first); verify "Completion" and "The argument hint"
- [ ] 4.6 Goldens: a formula with three references being edited, the cell editor, the formula bar and the grid's
      outlines, on Photon's reference renderer and in Chromium; a golden changes only with a reviewed picture
- [ ] 4.7 Check against the real thing: in Chromium and a PhotonDesktop window, a formula built by Point mode with the
      arrows and the mouse, F4, a completion accepted with Tab, the hint following the caret, an input method's
      composition inside a formula

## 5. Tier 2: statistics, logic and text (7e)

- [ ] 5.1 The tier's functions, each measured in .NET where .NET decides it, with their fixture rows saved in Excel;
      conformance on both sides; the known differences recorded per row (collation)
- [ ] 5.2 Check against the real thing: a sheet using `SUMIFS`, `COUNTIF` and `TEXTJOIN` in the dashboard and Photon

## 6. Tiers 3 and 4: dates, lookup and reference (7f)

- [ ] 6.1 The date functions over Excel's serials (`EDATE` to the month's last day, `WEEKDAY`'s types); `TODAY` and
      `NOW` volatile through the controller's clock (`SheetController.Now`), so tests pin them
- [ ] 6.2 The lookup functions; `OFFSET` and `INDIRECT` volatile, `INDIRECT` reading its text with the parser
- [ ] 6.3 Fixture rows saved in Excel; conformance on both sides; the budget unchanged with a volatile cell in the chain
- [ ] 6.4 Check against the real thing: a `VLOOKUP` table and a date column in the dashboard and Photon

## 7. Function names in the culture (7g, if design question 2 says so)

- [ ] 7.1 A resx of the catalogue's names per culture the wiki speaks (pt-BR, es, fr, de), read through the typed
      accessor and reaching the browser as a referenced project's catalogue does; `Display` and `Store` translate
      names; completion offers the culture's names
- [ ] 7.2 Conformance per culture: a formula typed `=SOMA(1,5;2)` in pt-BR stored as `=SUM(1.5,2)` on both sides

## 8. Documentation and integration (in each sub-issue's pull request)

- [ ] 8.1 The wiki: a new page, Formulas (opting in, the grammar, the catalogue by tier, an app's own function,
      editing, the stored and shown forms), in English, Portuguese, Spanish, French and German; the Components page
      (the spreadsheet) and PackageArchitecture (a source library) in each language they are written in; Upgrading
      (the seam's break and its migration line), each under the version mark of the release it ships in; on a wiki
      branch named like the pull request's
- [ ] 8.2 `docs/SPREADSHEET-PLAN.md`: slice 7 split into its sub-issues, each marked delivered with what was measured;
      one ledger entry per pull request under `docs/ledger/`, citing its issue and #989
- [ ] 8.3 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer surface
      unchanged (`DeveloperSurfaceContractTests` green with no regeneration)
- [ ] 8.4 The full local suites, one at a time under the locks: the runtime, every test project and Conformance; the
      four samples build; OpenSpec validates strictly
- [ ] 8.5 Archive before the last sub-issue's pull request merges (`openspec archive a-sheet-calculates-its-formulas
      --yes`), and verify `openspec/specs/spreadsheet-formulas` reads the requirements; if the change is split per
      sub-issue instead, each archives its own
