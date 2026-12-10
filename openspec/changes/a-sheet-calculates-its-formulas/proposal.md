# Proposal

Closes #989, slice 7 of the spreadsheet plan (`docs/SPREADSHEET-PLAN.md` §7), a sub-issue of the epic #981 (a grid
that stands beside Microsoft Excel and Google Sheets). Builds on the value model and the calculator seam of #987
(pull request #2206), and widens that seam.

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
- **Recalculation is incremental.** A step (a commit, a paste, a fill, an undo) recalculates once, in dependency
  order, only the cells that follow what it changed; a 100 000-cell chain recalculates within a budget that fails.
- **References follow the grid.** An inserted row or column moves every reference past it, anchored or not; a
  deleted one turns a reference into it into `#REF!` and shrinks a range across it; a fill, a copy and Ctrl+Enter
  shift relative references and hold anchored ones; a moved range takes the references to it along; undo gives back
  the exact formulas.
- **The function catalogue is a registry, in tiers**, and an app adds its own function in C#:
  `FormulaCatalog.Standard.With(new FormulaFunction("COMMISSION", …, args => …))`.
- **The culture shows, Excel's form is stored.** A formula is stored in Excel's own form (English names, `,` between
  arguments, `.` for decimals) and shown and typed in the culture's (`=SUM(1,5;2)` in pt-BR), as decided with
  Edgar: the culture's punctuation from 7b, function names in the culture (`=SOMA(1,5;2)`) in 7g.
- **Editing a formula is Excel's.** Each reference in the cell editor and the formula bar is coloured, and the range
  it names is outlined on the grid in the same colour; Point mode writes a reference with an arrow, a press or a
  drag; F4 cycles the anchors; the catalogue's names complete and an argument hint follows the caret.
- **BREAKING, `ISheetCalculator`**: `Evaluate(cell, input, document)` becomes `Bind(cell, input)` and
  `Evaluate(cell, document)`; `Dependents(cell)` becomes `Dependents(cells)`; new members `Circular`, `Shift`,
  `Relocate`, `Move` and `Assist`. Migration line: *a calculator binds an input when it is written and evaluates what
  it bound; implement the new members, or use `FormulaCalculator`.*
- **Copying a claimed cell copies what it shows**, as Excel and Sheets do; an internal paste of what the sheet copied
  relocates its formulas. A sheet without a calculator copies exactly what it copies today.

## Capabilities

### New Capabilities

- `spreadsheet-formulas`: the opt-in formula engine: how an app opts in, the grammar, evaluation and Excel's
  errors, incremental recalculation and cycles, references that follow the grid, the catalogue and an app's own
  functions, the stored and the shown form, and the formula editing experience.

### Modified Capabilities

None in `openspec/specs`: the spreadsheet capability's calculator requirement is #2206's and is not on `main` yet,
so this change keeps its requirements in the new capability and states the seam's change in the design. The
referenced-projects capability's route widens to packages; that requirement is stated here too, as the opt-in's
route, so the two changes cannot conflict.

## Impact

- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `ISheetCalculator` widened, `ISheetEntryAssist`,
  `SheetShift`, `SheetCellInput`, `SheetReferenceMark`, `SheetStep`; `SheetDocument` binds every write, recalculates
  once per step, follows structure with undo by snapshots; `SheetController` takes a calculator, relocates on fill,
  copy and Ctrl+Enter, gains `MoveRange`, `Circular` and `SheetEditMode.Point` (appended). Its `PublicAPI.Unshipped.txt`
  declares each, with `*REMOVED*` lines for the two members that change shape.
- **New package** `eQuantic.UI.Sheet.Formulas` (surface class `contract`): parser, evaluator, graph, catalogue,
  formula language, assistance; its own `PublicAPI.Shipped.txt`/`Unshipped.txt`; packs its sources with the marker.
- **Family** (`eQuantic.UI.Spreadsheets`): `EntryLines` colours references, `Spreadsheet` outlines them on the grid,
  the status bar names a circular reference, the surface announces it, the completion list and argument hint are
  drawn over the grid. Its `PublicAPI` moves only if a constructor widens.
- **Vocabulary** (`eQuantic.UI.Primitives`): `SheetTheme.References` (and its hand-written TypeScript twin);
  `SdkStrings` gains the circular reference and the invalid formula's words in each culture.
- **eqc** (`eQuantic.UI.Compiler`, a tool: its surface is not promised): runtime-provided decided by the type's
  assembly; a source-library package compiled as a referenced project.
- **SDKs**: `eQuantic.UI.Sdk`'s `Sdk.targets` finds a source library by its marker in package and source-tree modes.
  `eQuantic.UI.Sdk.Native`: unchanged. Templates: unchanged.
- **Realizers and shells**: unchanged; the marks are the family's write-once components.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged; no MSBuild property, configuration section
  or template parameter is added.
- **Documentation**: a new wiki page, Formulas, in the five languages; the Components page (the spreadsheet) and
  PackageArchitecture (a source library) in each language they are written in; Upgrading (the seam's break);
  `docs/SPREADSHEET-PLAN.md`; a ledger entry under `docs/ledger/`.

## Principles

Follows: 1 (an app writes a package reference and C#, nothing else), 2 (the request becomes the general capability:
any package of write-once C# reaches the browser), 3 (localisation through resx and `CultureInfo`), 4 (one engine,
transpiled for the web), 5 (`Formula`, `Calculator`, `Catalog`: words that exist without the web), 6 (Flutter's
packages are source compiled with the app; the calculator is a controller's model as `TextEditingController`'s
formatters are), 9 (the referenced-projects path rather than a new runtime module; budgets and fixtures that fail),
10 (a marker the package declares, eqc asking the assembly), 13 (the seam breaks with no shim), 14 (a transpiler gap
met on the way is fixed in the transpiler), 15 (the editing marks are the family's components, coloured from the
theme slot).

Bends: none. Principle 3 is met in two steps, decided with Edgar: English function names ship with the engine
(7b) and their localisation through resx follows in 7g, inside the same series of pull requests (PR 4).

## Delivery

Seven sub-issues of #989 on the board (7a 8, 7b 13, 7c 8, 7d 13, 7e 8, 7f 8, 7g 5 points), delivered in four pull
requests: PR 1 closes 7a and 7b, PR 2 closes 7c, PR 3 closes 7d, PR 4 closes 7e, 7f and 7g (design decision 9).
