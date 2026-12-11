# Proposal

Closes #2207 (7a) and #2208 (7b), the first of four pull requests of #989, slice 7 of the spreadsheet plan
(`docs/SPREADSHEET-PLAN.md` §7), itself a sub-issue of the epic #981 (a grid that stands beside Microsoft Excel and
Google Sheets). Builds on the value model and the calculator seam of #987 (pull request #2206), and widens that seam.
The design (`design.md`) is the design of all of #989; this change delivers its route and its engine, and the three
changes named under Delivery deliver the rest.

## Why

Since #987 a cell holds the value it means, and nothing computes one value from others: `=A1+A2` is the text that
was typed. A grid that stands beside Excel calculates: references and ranges with their `$` anchors, Excel's
operators and errors, a catalogue of functions, recalculation that touches only what changed, references that
follow every insert, delete, fill, copy and move, and an editor that colours each reference to match the range drawn
on the grid. The plan decided (2026-10-18) that all of it is an opt-in package, `eQuantic.UI.Sheet.Formulas`, so an
app that does not calculate pays nothing for it, in its bundle or in its build.

## What Changes

- **An app opts in with a package and one argument.** It adds `<PackageReference Include="eQuantic.UI.Sheet.Formulas" />`
  and builds its sheet with `new SheetController(calculator: new FormulaCalculator())`. On Photon the package is an
  ordinary .NET reference; on the web the app's build compiles what its pages reach of the package, as it compiles a
  referenced project, and `runtime.js` does not change. Without the package, `=1+1` stays text.
- **Any package can carry write-once C# to the browser.** A package that packs its sources with an
  `EqSourceLibrary.marker` is compiled per app by the same path as a referenced project; eqc decides what the runtime
  provides by a type's assembly, not by its namespace's prefix.
- **Formulas compute as Excel computes them.** A1 references, ranges, whole rows and columns, `$` anchors, Excel's
  precedence (`=-2^2` is 4, `=2^3^2` is 64), `%`, `&`, comparisons, text, booleans and the seven errors; a cell on a
  circular reference holds 0 and the status bar names it, as in Excel.
- **Recalculation is incremental.** A step (a commit, a paste, a fill, an insert, a delete, an undo) recalculates once,
  in dependency order, only the cells that follow what it changed, and a cell that calls a volatile function in every
  step; a 100 000-cell chain recalculates within a budget that fails.
- **The function catalogue is a registry**, holding tier 1 (42 functions), and an app adds its own function in C#:
  `FormulaCatalog.Standard.With(new FormulaFunction("COMMISSION", …, args => …))`.
- **The culture shows, Excel's form is stored.** A formula is stored in Excel's own form (English names, `,` between
  arguments, `.` for decimals) and shown and typed in the culture's punctuation (`=SUM(1,5;2)` in pt-BR), as decided
  with Edgar; function names stay English here and are shown in the culture by
  `the-catalogue-grows-and-speaks-the-culture` (7g).
- **BREAKING, `ISheetCalculator`**: `Evaluate(cell, input, document)` becomes `Bind(cell, input)` and
  `Evaluate(cell, document)`; `Dependents(cell)` becomes `Dependents(cells)`; new members `Holder`, `Circular`, `Store`,
  `Display`, `Shift`, `Relocate`, `Move` and `Assist`. The last four are declared once here, with the seam, and
  `FormulaCalculator` answers them in the later changes (`Shift`, `Relocate` and `Move` in
  `references-follow-the-grid`, `Assist` in `a-formula-is-written-with-help`). Migration line: *a calculator binds an
  input when it is written and evaluates what it bound; implement the new members, or use `FormulaCalculator`.*
- **Not in this change.** Until `references-follow-the-grid` lands, an insert or a delete moves a formula with its cell
  and leaves its text as it was written, a fill and Ctrl+Enter write a formula's text unchanged, and a copy puts the
  cells' inputs on the clipboard as it does today. The editing assistance (coloured references, Point mode, F4,
  completion) is `a-formula-is-written-with-help`'s, and tiers 2 to 4 are `the-catalogue-grows-and-speaks-the-culture`'s.

## Capabilities

### New Capabilities

- `spreadsheet-formulas`: the opt-in formula engine as PR 1 delivers it: how an app opts in, the route a package of
  write-once C# takes to the browser, the grammar, evaluation and Excel's errors, incremental recalculation and
  cycles, the catalogue of tier 1 and an app's own functions, the stored and the shown form, and the agreement with
  Excel's own results. `references-follow-the-grid` and `a-formula-is-written-with-help` add requirements to it, and
  `the-catalogue-grows-and-speaks-the-culture` modifies its catalogue and its shown form.

### Modified Capabilities

- `transpiler-bcl`: `TextInfo.ListSeparator` joins the members the browser carries, read as .NET reads it.

None other in `openspec/specs`: the spreadsheet capability's calculator requirement is #2206's and is not on `main`
yet, so this change keeps its requirements in the new capability and states the seam's change in the design. The
referenced-projects capability's route widens to packages; that requirement is stated here too, as the opt-in's
route, so the two changes cannot conflict.

## Impact

- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `ISheetCalculator` widened, `ISheetEntryAssist`,
  `SheetShift`, `SheetCellInput`, `SheetReferenceMark`, `SheetEntryReading`, `SheetEntryProblem`, `SheetStep`;
  `SheetDocument` binds every write, recalculates once per step and shows a claimed input in the culture's form
  (`Entered`); `SheetController` takes a calculator, refuses an entry the calculator cannot read, never continues a line
  of formulas as a series, and gains `Circular`. Its `PublicAPI.Unshipped.txt` declares each, with `*REMOVED*` lines
  for the two members that change shape.
- **New package** `eQuantic.UI.Sheet.Formulas` (surface class `contract`): parser, evaluator, graph, catalogue of tier
  1; its own `PublicAPI.Shipped.txt`/`Unshipped.txt`; packs its sources with the marker.
- **Family** (`eQuantic.UI.Spreadsheets`): `FormulaBar` shows the culture's form and an entry refused, the status bar
  names a circular reference and `Spreadsheet` announces it. Its `PublicAPI` does not move.
- **Components** (`eQuantic.UI.Components`): `SdkStrings` gains the circular reference's and the invalid formula's
  words in each culture.
- **eqc** (`eQuantic.UI.Compiler`, a tool: its surface is not promised): runtime-provided decided by the type's
  assembly; a source-library package compiled as a referenced project; `TextInfo.ListSeparator` crosses.
- **Web realizer** (`eQuantic.UI.Web`): `CultureFormatBridge` carries the culture's list separator.
- **SDKs**: `eQuantic.UI.Sdk`'s `Sdk.targets` finds a source library by its marker in package and source-tree modes.
  `eQuantic.UI.Sdk.Native`: unchanged. Templates: unchanged.
- **Photon shells**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged; no MSBuild property, configuration section
  or template parameter is added.
- **Documentation**: a new wiki page, Formulas, in the five languages; PackageArchitecture (a source library) and
  Upgrading (the seam's break) in each language they are written in; `docs/SPREADSHEET-PLAN.md`; a ledger entry under
  `docs/ledger/`.

## Principles

Follows: 1 (an app writes a package reference and C#, nothing else), 2 (the request becomes the general capability:
any package of write-once C# reaches the browser), 3 (localisation through resx and `CultureInfo`), 4 (one engine,
transpiled for the web), 5 (`Formula`, `Calculator`, `Catalog`: words that exist without the web), 6 (Flutter's
packages are source compiled with the app; the calculator is a controller's model as `TextEditingController`'s
formatters are), 9 (the referenced-projects path rather than a new runtime module; budgets and fixtures that fail),
10 (a marker the package declares, eqc asking the assembly), 13 (the seam breaks with no shim), 14 (a transpiler gap
met on the way is fixed in the transpiler: `TextInfo.ListSeparator`, #2222 and #2223). Principle 15 (the editing
marks are the family's components, coloured from the theme slot) is `a-formula-is-written-with-help`'s.

Bends: none. Principle 3 is met in two steps, decided with Edgar: English function names ship with the engine
(7b), and their localisation through resx follows in 7g, in `the-catalogue-grows-and-speaks-the-culture` (PR 4).

## Delivery

Seven sub-issues of #989 on the board (7a 8, 7b 13, 7c 8, 7d 13, 7e 8, 7f 8, 7g 5 points), delivered in four
pull requests (design decision 9). Each pull request carries the change of what it delivers and archives it before it
merges, so `openspec/specs` on `main` always matches the code on `main`:

- PR 1, this change, `a-sheet-calculates-its-formulas`: 7a and 7b, the route and the engine. Its archive also keeps
  this design whole, as the record of all of #989.
- PR 2, `references-follow-the-grid`: 7c (#2209).
- PR 3, `a-formula-is-written-with-help`: 7d (#2210).
- PR 4, `the-catalogue-grows-and-speaks-the-culture`: 7e (#2211), 7f (#2212) and 7g (#2213).

PR 1 first; PR 2, PR 3 and PR 4 after it, in any order.
