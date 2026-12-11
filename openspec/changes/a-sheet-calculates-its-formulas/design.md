# Design

## Context

Slice 5 (#987, pull request #2206, not on `main` when this was written) gave every cell a typed value
(`SheetValue`: a number, text, a boolean, a date serial or one of Excel's seven errors) and a seam where something
else computes the inputs it claims (`ISheetCalculator`, held by `SheetDocument.Calculator`). The seam has three
members: `Claims(input)`, `Evaluate(cell, input, document)` and `Dependents(cell)`. The document asks `Evaluate` when
a claimed input is written and walks `Dependents` after every write. Without a calculator, `=1+1` is the text typed.

That seam is enough for a calculator that multiplies, which is what #987 tested it with. It is not enough for
Excel's formulas, read in the code of #2206:

- **Nothing tells the calculator about an input it does not claim, or one it never evaluated.** A formula replaced
  by `7` keeps its old precedents in any graph the calculator built; an import that writes a workbook's cached
  values (`SetValue`) and an undo (`Restore`, which calls `SetValue`) write a formula the calculator never sees, so
  a later change to what it reads recomputes nothing.
- **`Evaluate` takes the input text**, so every recalculation parses every dependent again: a 100 000-cell chain
  is 100 000 parses per edit.
- **`Dependents` takes one cell**, and the controller writes cell by cell (`SetCell` in a loop for a paste, a fill,
  a clear, Ctrl+Enter), so a paste of a thousand cells walks the cone of each of them, a thousand times.
- **Nothing tells the calculator about an insert, a delete, a fill, a copy or a move.** `ShiftRows` and `ShiftCols`
  move inputs as text; `Fill` copies `GetCell(from)` as text; `Paste` writes the clipboard's text. References would
  point at the wrong cells after any of them.
- **The entry knows nothing of formulas.** `SheetEntryLanguage` tokenizes a line as one plain token, and its own
  summary says the formula package brings a language of its own.

Two facts of the delivery shape the package: the engine (`eQuantic.UI.Sheet`), the code engine, the components and
the spreadsheet family are RUNTIME-PROVIDED, their twins committed under `src/eQuantic.UI.Runtime/src/shared/components`
and shipped inside every app's `runtime.js` (426 283 bytes gzipped today,
`tests/eQuantic.UI.Server.Tests/Budgets/served-runtime.json`); and the plan's decision of 2026-10-18 makes the
formula engine OPT-IN, `eQuantic.UI.Sheet.Formulas`, so an app that does not calculate pays nothing for it.

## Goals / Non-Goals

**Goals:**

- An app opts in with one package reference and one argument where it builds its sheet, and every formula
  computes alike on the web (transpiled) and on Photon (.NET), pinned against Excel's own results.
- The general capability under it: a package of write-once C# that an app opts into reaches the browser, for any
  package author, not only for this one.
- The seam widened once, to what Excel's model needs: bind, evaluate, recalculate a step's set in one order,
  cycles, references that follow structure, fills, copies and moves, and the entry's assistance.
- The editing experience of Excel through the code engine the cell editor already runs on.

**Non-Goals:**

- Several sheets, cross-sheet references, named ranges, XLSX in and out: slice 10 (#992). An unknown name is `#NAME?`.
- Number formats and `TEXT(value, format)`: slice 6 (#988). A formula's value is written as General writes it.
- Dynamic arrays and spilling (`FILTER`, `SORT`, `UNIQUE`, `SEQUENCE`), `LAMBDA`, `LET`, financial and engineering
  functions, iterative calculation, R1C1 notation, the union operator `(A1,B2)`, dragging a coloured reference's
  rectangle on the grid to change it. Each is fenced, and a function the catalogue does not hold is `#NAME?`.
- Cut that marks and moves on paste, and dragging a selection's border: slice 4 (#986). This change gives the
  engine the move command those gestures will call.

## Which tree

Flutter has no formula engine, so the question is answered by the nearest row of `docs/FLUTTER-PARITY.md`, the
`TextEditingController` row: an editing model is a CONTROLLER the app creates and hands to its component, and the
behaviour it adds is an object handed to it (a `TextField`'s `inputFormatters`). None of Flutter's three trees owns
it: the calculator lives beside `SheetDocument`, in the controller's model, the way the code engine's language
does. The marks it adds (the coloured references) are drawn in the overlay layer of the third tree, from
rectangles the engine computes (`SPREADSHEET-PLAN.md` §3), never by restyling cells.

And Flutter answers the packaging question directly: a pub package is Dart source compiled WITH the app and
tree-shaken by the app's compiler (dart2js on the web, AOT natively). That is decision 1.

## Decisions

### 1. An opt-in package of write-once C# reaches the browser as a referenced project does

**Chosen: the package carries its source, and the app's build compiles what the browser reaches, as it already
compiles a referenced project (`openspec/specs/referenced-projects`).**

`eQuantic.UI.Sheet.Formulas` packs its `.cs` files under `tools/source`, as `Components`, `Charts` and
`Spreadsheets` already do, with a marker file, `EqSourceLibrary.marker`, at their root, the way an icon pack
declares itself with `EQuanticIconPack.marker`. The marker is the package's own statement that its C# crosses
(principle 10: discovered, never a list). Its content is what the package's compiler compiled, written at pack
time by the same question `EQuanticProjectSources.targets` asks a project today (its Compile items, relative to the
marker, and its DefineConstants), so the app's build reads the package as its own compiler did (#828, #1003).

- **`Sdk.targets`** finds the marker beside a referenced assembly exactly as it finds an icon pack's
  (`<pkg>/lib/<tfm>/X.dll` → `<pkg>/tools/source`), and hands each such package to eqc in the referenced-projects
  list with the assembly MSBuild resolved for it and the source list the marker holds. Beside the source tree, a
  `ProjectReference` to a project whose directory holds the marker is KEPT in that list, where today every project
  under `_EqSdkSourceRoot` is dropped as runtime-provided.
- **eqc** compiles a reached type of that package into a module of the app's bundle, by every rule of
  `referenced-projects` (only what is reached, each project's own scope, a reached type that cannot cross reported
  where it is declared). A type the package declares in `eQuantic.UI.Sheet.Formulas` is NOT runtime-provided,
  although its namespace starts with `eQuantic.UI.Sheet`: read in `RuntimeProvidedTypeScanner`, every
  `IsVocabularyNamespace`/`IsRuntimeProvidedNamespace` caller (a dozen sites across the emitter, the strategies and
  the scanner itself; only `DefaultInterfaceMembers` also asks the assembly) decides by namespace, and `IsVocabularyNamespace("eQuantic.UI.Sheet.Formulas")` is true. The fix is structural:
  the question becomes one extension on the symbol (`type.IsRuntimeProvided()`), which asks the ASSEMBLY first
  (`RuntimeAssemblies`, the list #418 added for the same reason) and the namespace second, and every caller asks it.
  The namespace-only methods go.
- **The browser** loads the package's modules with the page that reaches them; bun's `--splitting` makes the
  shared part a chunk. `runtime.js` is unchanged, and so is every app that does not reference the package.
- **Photon** references the assembly as any .NET reference; nothing is added to `Sdk.Native`.

What an app writes: `<PackageReference Include="eQuantic.UI.Sheet.Formulas" />` (the one `PackageReference` the
product principle allows, an opt-in), and the calculator where it builds its sheet:

```csharp
private readonly SheetController _sheet = new(calculator: new FormulaCalculator());
```

*Rejected: the package runtime-provided, inside `runtime.js`.* Every web app, calculating or not, would ship the
parser and the catalogue, which is what the opt-in decision exists to prevent, and the SDK would have to reference
the package for its twin to exist, so it would no longer be opt-in on any target.

*Rejected: a prebuilt module of its own, shipped in the package and named in the import map
(`@equantic/sheet-formulas`).* It costs an app's build nothing and its twin could be byte-pinned here as the
components' are, but it invents a second kind of runtime module (an import-map entry per package, a copy step, the
Server serving it, eqc routing by package) that serves only packages this repository builds, since only our build
writes the twin. The chosen path serves any package author, uses the mechanism the build already has, and is
Flutter's.

*Rejected: a registration in `Program.cs` (`builder.Services.AddTransient<ISheetCalculator, FormulaCalculator>()`)
that every sheet resolves.* `app-services` brings a service to a component that takes it through its constructor;
`Spreadsheet` and `SheetController` are runtime-provided and take none, and a headless `SheetDocument` (a server
filling a sheet) builds no component. A sheet that must not calculate (a grid of product codes beginning with `=`)
could not say so. The controller is where a sheet's other options already live.

**The cost this choice carries, NOT measured yet:** every build of an app that references the package transpiles
what its pages reach of it, the whole catalogue included (the registry reaches every built-in function). Task 1.5
measures a cold build and a hot-reload rebuild of the dashboard with and without the package, and records a
ceiling in a test that fails.

### 2. The seam, widened once

`ISheetCalculator` becomes (MODIFIED; preview, so the old members go):

| member | was | now |
|---|---|---|
| `bool Claims(string input)` | kept | kept |
| `void Bind(CellRef cell, string input)` | — | NEW: the input the document now holds at `cell`, claimed or not, `""` when it holds nothing. The calculator parses a claimed one once, records what it reads, and forgets what it held there before |
| `SheetValue Evaluate(CellRef cell, SheetDocument document)` | took the input | MODIFIED: evaluates the formula BOUND at `cell`, never parsing |
| `IReadOnlyList<CellRef> Dependents(IReadOnlyList<CellRef> changed)` | one cell | MODIFIED: every claimed cell whose value follows any of `changed`, once each, in one order; a cell on a cycle is left out and named by `Circular` |
| `IReadOnlyList<CellRef> Circular { get; }` | — | NEW: the cells on a cycle, sorted, kept until a change breaks the cycle (found iteratively, by Tarjan's walk), empty when none. The document holds them at 0 BEFORE it evaluates what follows, so a cell after a cycle computes from that 0 |
| `SheetEntryReading Store(string typed)` | — | NEW (found while building the parser): how an entry the person typed is stored, Excel's form, and the problem that refuses it, if any |
| `string Display(string input)` | — | NEW (moved here from `ISheetEntryAssist`, since `Assist` is null until 7d): the stored input as the culture shows it |
| `IReadOnlyList<SheetCellInput> Shift(SheetShift shift)` | — | NEW: the calculator moves its formulas with an insert or a delete and answers every formula whose TEXT changed, at its new place |
| `string Relocate(string input, CellRef from, CellRef to)` | — | NEW: `input` as it reads when copied from `from` to `to` (a fill, a copy, Ctrl+Enter): relative references shift, anchored ones hold |
| `IReadOnlyList<SheetCellInput> Move(SheetRange source, CellRef to)` | — | NEW: the formulas elsewhere that read into `source` follow it to `to`, answered as their new texts |
| `ISheetEntryAssist? Assist { get; }` | — | NEW: what the entry needs to edit a claimed input (decision 6), null for a calculator that offers none |
| `SheetDocument? Holder { get; set; }` | — | NEW (found while building the seam): the document that holds the calculator, set by the document when it takes it, so a second document refuses it. The design gave the document no way to know |

New value types in `eQuantic.UI.Sheet`: `SheetShift(SheetAxis Axis, int At, int Delta)`, `SheetCellInput(CellRef
Cell, string Input)`, and `ISheetEntryAssist` with `SheetReferenceMark` (decision 6).

`SheetDocument` (MODIFIED):

- every write (`SetCell`, `SetValue`, `Restore`, the shifts) calls `Bind` before anything else, so an import with
  cached values and an undo leave the calculator's graph whole; `SetValue` keeps the value it is given and does not
  evaluate the cell itself, as an import of a workbook's cached results means, but the cells that follow it are
  evaluated again;
- `Dependents(changed)` is the contract the formula engine follows: the claimed cells whose values follow any changed
  cell, once each and in the order to evaluate them, never the changed cells themselves unless a change reaches them
  again; a cell on a cycle is left out of the answer, named by `Circular`, and holds 0;
- setting `Calculator` binds every cell already held and computes every claimed one, so a sheet loaded before its
  calculator arrives calculates; a calculator refuses a second document (`InvalidOperationException`), because its
  graph is one sheet's;
- recalculation happens once per STEP: `SheetDocument.BeginStep()` answers a `SheetStep` (an `IDisposable`; `using`
  transpiles), writes inside it collect their cells, and its `Dispose` asks `Dependents` once for the union and
  evaluates in that order. A write outside a step is its own step, as today. The controller wraps each of its
  commands (paste, fill, clear, Ctrl+Enter, insert, delete, undo, redo) in one;
- `ShiftRows`/`ShiftCols` (internal) gain whether references follow: the user's insert and delete ask
  `calculator.Shift`, write what it answers, and the `SheetEdit` records those cells' `Before` and `After`
  snapshots beside the removed band; undo and redo shift WITHOUT following and restore the snapshots, so an undone
  delete gives back `=A5` exactly rather than re-deriving it from `=#REF!`.

`SheetController` (MODIFIED):

- `SheetController(int rows = 1000, int cols = 26, ISheetCalculator? calculator = null)`: the constructor widens,
  and sets the document's calculator and the entry's assistance;
- `Fill` (copy and the handle), `FillSelection` (Ctrl+Enter) and an internal paste write `Relocate(input, from, to)`
  for a claimed input; a line whose source holds a claimed input is copied, relocated, and never counted as a
  series, as Excel's fill handle does;
- a copy keeps the copied range; a paste whose text is the text that copy produced is an INTERNAL paste and writes
  the source's inputs relocated, and any other paste writes its text as typed. The text a copy puts on the
  clipboard is what the cells SHOW (Excel's and Sheets'), which for an input no calculator claims is the input, so a
  sheet without formulas copies exactly what it copies today;
- `MoveRange(SheetRange source, CellRef to)` (NEW): the engine command #986's cut-and-paste and border drag will
  call: the cells' inputs and values move unchanged, and `Move` rewrites what read them, as one undo step;
- `Circular` (NEW): the calculator's answer after the last step, which the status bar shows and the surface
  announces once.

*Rejected: the calculator walking the document's cells on every shift and rewriting texts itself (a stateless
`Adjust(input)` per cell).* It parses every formula of the sheet on every insert, and two writers would own the
inputs. The calculator answers texts; the document stays their one writer.

*Rejected: keeping `Dependents(cell)` and calling it per written cell.* A paste over the head of a long chain would
walk the chain once per pasted cell.

### 3. The formula is stored in Excel's own form, and shown in the culture's

**Decided with Edgar (2026-12-10).** A cell holds a formula as Excel stores it, the form OOXML
writes: English function names, `,` between arguments, `.` as the decimal separator, `TRUE`/`FALSE`, error codes in
English, references and names upper-cased (`=sum(a1:b2)` committed reads `=SUM(A1:B2)`). The entry and the formula
bar SHOW it in the culture's form, and a commit reads what was typed in the culture's form back into Excel's:

- the decimal separator is the culture's (`NumberFormatInfo.NumberDecimalSeparator`, read inline at each call);
- the argument separator is the culture's list separator, as Excel takes the system's. Measured in .NET 10
  (`dotnet fsi`): `TextInfo.ListSeparator` is `,` in en-US, ja-JP and en-IN, and `;` in pt-BR, pt-PT, es-ES,
  fr-FR, de-DE, it-IT, ru-RU and de-CH. The shortcut "`;` where the decimal separator is `,`" agrees with it in ten
  of those eleven and is wrong for de-CH (decimal `.`, list `;`), so the parser reads `ListSeparator` itself (it
  crosses since task 1.7). Where it IS the decimal separator, as .NET's en-PT writes a comma for both (found in the
  Studio's window), the argument separator is a semicolon, as Excel's is where the two would collide; whether `CultureInfo.CurrentCulture.TextInfo.ListSeparator` transpiles is NOT measured (task 1.7),
  and if it does not, the transpiler gains it (principle 14), never the shortcut;
- the booleans are the culture's words the component already hands the reader (`SdkStrings`, #987);
- function names stay English in 7b and are localised in their own sub-issue, 7g (decided with Edgar,
  2026-12-10): a resx per culture in the package (`SOMA`, `SE`, `PROCV` in pt-BR; `SUMME`, `WENN`, `SVERWEIS` in
  de-DE; `SOMME`, `SI`, `RECHERCHEV` in fr-FR; `SUMA`, `SI`, `BUSCARV` in es-ES), read through the typed accessor,
  reaching the browser as a referenced project's catalogue does (`referenced-projects`, "A string of a referenced
  project's catalogue reaches the browser"). Principle 3: localisation is .NET's, never a table of ours.

So `=SUM(1.5,2)` is stored once, and reads `=SUM(1,5;2)` in pt-BR (and `=SOMA(1,5;2)` once names are localised).
A sheet holds the same formulas in every culture, which is what Excel promises and what slice 10's XLSX needs.

*Rejected: storing what was typed, in the culture's form.* The value would change meaning when the page's culture
changes (`=SUM(1,5)` is one argument in pt-BR and two in en-US), which #987 already refused for values.

*Rejected: English everywhere, as Sheets offers.* In pt-BR `1,5` is a number (#987 reads it so), and `=SUM(1,5)`
typed by a Brazilian would mean two arguments: the separators at least must follow the culture.

### 4. The parser: Excel's grammar, a top-level enum per kind, no overloads

A hand-written recursive-descent parser over a tokenizer, each a class of the package, building an immutable tree
of formula nodes (number, text, boolean, error, reference, range, unary, binary, percent, call, missing argument).

- **References**: `A1`, `$A$1`, `A$1`, `$A1`; ranges `A1:B2` with each end anchored on its own; whole columns `A:C`
  and whole rows `1:3`; a column past `XFD` or a row past 1 048 576 is not a reference, so `=XFE1` is a name, and
  `#NAME?`. A range's ends are normalised (`B2:A1` is `A1:B2`, as Excel rewrites it).
- **Operators, by Excel's precedence, highest first**: `:` (range), ` ` (intersection; empty is `#NULL!`), unary
  `-` and `+`, `%` (postfix), `^`, `*` `/`, `+` `-`, `&`, then `=` `<>` `<` `>` `<=` `>=`; all left-associative.
  So `=-2^2` is 4 and `=2^3^2` is 64 (measured in .NET: `(-2)^2 = 4`, `(2^3)^2 = 64`, against `2^(3^2) = 512`).
- **Literals**: numbers in Excel's form (`1.5`, `.5`, `1E3`), text in double quotes with `""` for a quote, `TRUE`
  and `FALSE`, the seven error codes.
- **Calls**: a name, `(`, arguments separated by the separator, a missing argument allowed (`=IF(A1,,2)`), `)`.
- **An input that does not parse** is refused at the commit, as Excel refuses it: the entry stays open, marked
  invalid with the page's words for why (the code surface's `Invalid` and `Description`, #1078), and Escape cancels.
  Written by the loading path (`SetCell` from an app), it holds `#NAME?`.

The transpiled-code constraints measured in #987 decide the shapes: the token kinds and the operators are PUBLIC
top-level enums with precedence read through a `switch`, never an array of an enum, a private nested enum or a cast
from `int` (#2203); every member has one signature, optional parameters instead of overloads; only
`CultureInfo.CurrentCulture` and `InvariantCulture` are read, inline, and no `CultureInfo` is passed or stored.

### 5. Evaluation, the graph and recalculation

**Excel's semantics, pinned in .NET first.** Each was measured with `dotnet fsi` where .NET decides it:

- arithmetic on doubles; a result that is `NaN` or infinite is `#NUM!` (`Math.Pow(-2, 0.5)` is NaN,
  `Math.Pow(2, 1024)` is infinite); `/0` is `#DIV/0!`;
- coercion: text that the culture's reader reads as a number or a date is that number in arithmetic (`="1"+1` is 2,
  `="x"+1` is `#VALUE!`), `TRUE` is 1, an empty cell is 0 or `""`; text and booleans in a RANGE are skipped by the
  aggregates and counted only where Excel counts them (`COUNTA`);
- comparison: case-insensitive for text, and numbers < text < `FALSE` < `TRUE` across kinds;
- a function's arguments are read through `FormulaArguments`, and the FIRST error an argument holds is the result,
  as Excel propagates it, without an exception: 100 000 throws and catches cost 67 ms in .NET (measured), and a
  column of `#N/A` lookups must not pay that;
- `ROUND` rounds the number's 15-significant-digit text away from zero. Measured: `Math.Round(2.675, 2,
  AwayFromZero)` is 2.67 and `Math.Round((decimal)2.675, …)` is 2.67, since .NET's conversion is exact; rounding
  the `G15` text gives 2.68 and 1.01 for 1.005, which is Excel's documented answer (the fixture confirms it,
  decision 8). `MOD` is `n - d*floor(n/d)` (`MOD(-3,2)` is 1; C#'s `%` gives -1); `INT` is `Math.Floor`
  (`INT(-2.5)` is -3), `TRUNC` is `Math.Truncate`;
- dates are serials from 1899-12-30, .NET's OLE Automation dates (`DATE(2024,1,31)` is 45322, measured); `date ±
  number` is a date, `date - date` is a number; Excel's fictitious 29 February 1900 is not reproduced, so serials
  before 1 March 1900 differ by one, as #987 recorded.

**The graph holds node objects, and a cell's key is read once.** `CellRef.Key` is a `long`, a `BigInt` in the
browser. Measured on a 100 000-cell chain (`A(n) = A(n-1) + 1`), building the dependents, ordering the cone and
evaluating it:

| how the graph is held | .NET 10 | Bun (JavaScriptCore) | Node 24 (V8) |
|---|---|---|---|
| maps keyed by the cell's `long` (`BigInt` in JS), plain `Map` | 17–27 ms | 75–81 ms | 63–71 ms |
| the same keyed by a number | — | 26–33 ms | 25–29 ms |
| the runtime's own `Dictionary` (the class a C# `Dictionary` lowers to), `long` keys | — | 94–97 ms | — |
| the same, number keys | — | 40–42 ms | — |
| node objects holding their dependents, the key read once at bind | — | order and evaluate 9–15 ms (bind 27–46 ms, once) | — |

So the calculator keeps one `Dictionary<long, FormulaVertex>` it reads when a formula is bound and when a step names a
changed cell, and walks vertex objects (`FormulaVertex`, a pending counter; `FormulaNode` is the syntax tree's base) in
Kahn's order, iteratively, with
no recursion. Measured: a recursive function one frame per cell of a chain throws `RangeError` at a depth of 10 000
in Node 24 (V8, Chromium's engine) and at 50 000 in Bun, where it still passes 10 000; so evaluating a precedent
before its dependent by recursion would fail in a browser long before 100 000. A key computed as a
`double` (`row * 16384.0 + col`, exact below 2^53) would be a number in JS, and is rejected: it is a workaround of
the BigInt cost (principle 14) and a second spelling of `CellRef.Key`.

**Ranges listen as areas.** A reference to `A1:A100000` is not 100 000 edges: a range precedent registers its
rectangle in an area index (a list per column for ranges up to 64 columns wide, one list for wider ones, `int`
keys), and a changed cell's dependents are its direct edges plus the areas that contain it. A sheet of running
totals (`=SUM($A$1:A(n))` down 100 000 rows) is quadratic in Excel too; it is benched and recorded, not budgeted.

**Cycles are Excel's.** A cell on a cycle holds 0, the controller's `Circular` names a cell of it, the status bar
writes the page's words for "Circular reference: B1" (`SdkStrings`), and the surface announces it once. *Rejected:
Sheets' `#REF!` with "Circular dependency detected"*: where the two disagree Excel wins (`SPREADSHEET-PLAN.md` §6).

**Volatile functions** (`NOW`, `TODAY`, `RAND`, `RANDBETWEEN`, later `OFFSET`, `INDIRECT`) are declared by their
`FormulaFunction` and recalculated in every step.

**The budget fails.** A 100 000-cell chain whose head changes recalculates within 100 ms in .NET and 400 ms in the
runtime under Bun, measured in the spreadsheet bench and never in a browser pane; binding the chain (loading it) is
recorded at its first measurement in the same file. The budgets are held when the record is written, a deliberate
measurement a test refuses above them; on every run the alarm is an order of magnitude above the record, read on the
fastest run, the perf harness's rule for a time read on any machine: the first CI run measured the runtime's chain at
621 ms on a shared runner, against the 215 ms recorded.

### 6. The editing experience, through the code engine

`ISheetEntryAssist` (NEW, in `eQuantic.UI.Sheet`, the calculator's `Assist`):

- `ICodeLanguage Language`: tokens for a claimed input (functions, references, numbers, text, errors, operators),
  which `SheetEntryLanguage` uses for an entry the calculator claims and its plain token otherwise;
- `ICodeCompletionProvider Completion` and `ICodeSignatureProvider Signatures`: the catalogue's names as the entry's
  completion (`=SU` offers `SUM`, `SUMIF`, `SUMIFS`, `SUMPRODUCT`, `SUBSTITUTE`; Tab writes `SUM(`), and the
  argument hint (`SUM(number1, [number2], …)` with the current argument marked), through the code engine's existing
  `Completion` and `SignatureHelp` sessions;
- `IReadOnlyList<SheetReferenceMark> References(string text, CellRef cell)`: each reference of the text, its span in
  the text, the range it names, and a tint index, the same index for the same range, in order of first appearance;
- `CodeRange? ReferenceSlot(string text, int offset)`: where a pointed reference goes, or null when the caret is not
  where an operand may start (after `=`, an operator, `(` or a separator), which decides POINT mode;
- `(string Text, int Caret) CycleAnchor(string text, int offset)`: F4 on the reference at or before the caret,
  `A1` → `$A$1` → `A$1` → `$A1` → `A1`, a range's two ends together;
- (`Display` and `Store`, decision 3's two directions, are the calculator's own: see decision 2.)

The engine decides; the hosts report (`SPREADSHEET-PLAN.md` §1). `SheetEditMode` gains `Point` (appended, the enum is
ABI-pinned): in Enter mode with the caret at a reference slot, an arrow moves a point cursor and writes its
reference, Shift extends it to a range, a press on the grid writes the pressed cell's and a drag the dragged range's,
and the next character typed leaves Point mode. F2 toggles, as it toggles Enter and Edit today.

The colours come from the theme: `SheetTheme` gains `References`, a list of colours defaulting to the theme's
`DataPalette.Series`, so a reference is drawn in the colour a chart's first series would be. `EntryLines` (the
family's component that already draws the cell editor's and the formula bar's text) draws each reference's span in
its tint, and `Spreadsheet` draws each referenced range as an outlined rectangle in the overlay layer in the same
tint. No realizer changes: both are the family's write-once components.

*Rejected: a new `CodeDecorationKind` for coloured ink.* It would widen the code engine and both realizers' code
surface for what the family's own component already draws.

The completion list and the argument hint are drawn by the family's components from the entry's sessions; whether
the code editor's popup components can be reused under the grid's coordinates is read at implementation (the one
open question below).

### 7. The catalogue, in tiers, and an app's own functions

`FormulaCatalog` is an immutable registry of `FormulaFunction` records: `Name`, `Category` (a public enum: `Math`,
`Statistics`, `Logic`, `Text`, `Date`, `Lookup`, `Information`), `Parameters` (`FormulaParameter`: a name, optional,
repeating), `Volatile`, and `Evaluate`, a `Func<FormulaArguments, SheetValue>`. `FormulaCatalog.Standard` holds the
built-ins; `With(function)` answers a new catalog with one more, and REFUSES a name already there
(`ArgumentException` naming it), so an app never replaces `SUM` by accident; `Without(name)` exists for the one that
means to. `FormulaArguments` reads an argument as the function needs it (`Number(i)`, `Text(i)`, `Boolean(i)`,
`Value(i)`, `Numbers(i)` flattening a range, `Count`) and records the first error it meets.

An app's own function, in C# that transpiles (a lambda, one signature per member):

```csharp
var commission = new FormulaFunction("COMMISSION", [new FormulaParameter("amount")],
    args => SheetValue.FromNumber(args.Number(0) * 0.05));
var sheet = new SheetController(calculator: new FormulaCalculator(FormulaCatalog.Standard.With(commission)));
```

*Rejected: an abstract `FormulaFunction` class an app derives from.* It transpiles too, but a record of a delegate is
one expression where a class is a file, and the built-ins are a table of the same records.

*Rejected: typed delegates per arity (`Add("DOUBLE", (double x) => …)`).* One method per arity is an overload set,
refused by the transpiler, or a family of names (`Add1`, `Add2`).

**Tier 1, exact (42, as the list below counts them), in the engine's first pull request.** A function's
`FormulaCategory` is one of the seven above, or `Custom`, the default for an app's own:

- Math: `SUM`, `PRODUCT`, `ABS`, `ROUND`, `ROUNDUP`, `ROUNDDOWN`, `INT`, `TRUNC`, `MOD`, `POWER`, `SQRT`, `SIGN`, `PI`
- Statistics: `AVERAGE`, `COUNT`, `COUNTA`, `COUNTBLANK`, `MIN`, `MAX`
- Logic: `IF`, `AND`, `OR`, `NOT`, `IFERROR`, `IFNA`, `TRUE`, `FALSE`
- Text: `LEN`, `LEFT`, `RIGHT`, `MID`, `UPPER`, `LOWER`, `TRIM`, `CONCAT`, `CONCATENATE`
- Information: `ISBLANK`, `ISNUMBER`, `ISTEXT`, `ISERROR`, `ISNA`, `NA`

**Tier 2, statistics, logic and text:** `SUMIF`, `SUMIFS`, `COUNTIF`, `COUNTIFS`, `AVERAGEIF`, `AVERAGEIFS`, `MAXIFS`,
`MINIFS`, `MEDIAN`, `MODE.SNGL`, `STDEV.S`, `STDEV.P`, `VAR.S`, `VAR.P`, `LARGE`, `SMALL`, `RANK.EQ`, `SUMPRODUCT`,
`IFS`, `SWITCH`, `XOR`, `FIND`, `SEARCH`, `SUBSTITUTE`, `REPLACE`, `REPT`, `EXACT`, `VALUE`, `TEXTJOIN`, `PROPER`,
`CEILING.MATH`, `FLOOR.MATH`, `EXP`, `LN`, `LOG`, `LOG10`, `RAND`, `RANDBETWEEN`.

**Tier 3, dates:** `DATE`, `TIME`, `YEAR`, `MONTH`, `DAY`, `HOUR`, `MINUTE`, `SECOND`, `TODAY`, `NOW`, `WEEKDAY`,
`WEEKNUM`, `EDATE`, `EOMONTH`, `DATEDIF`, `DAYS`, `NETWORKDAYS`, `WORKDAY`, `DATEVALUE`, `TIMEVALUE`.

**Tier 4, lookup and reference:** `VLOOKUP`, `HLOOKUP`, `XLOOKUP`, `MATCH`, `XMATCH`, `INDEX`, `CHOOSE`, `ROW`,
`COLUMN`, `ROWS`, `COLUMNS`, `OFFSET`, `INDIRECT`.

`UPPER` and `LOWER` use the invariant casing; text comparison is `OrdinalIgnoreCase`, which `StartsWith`'s
culture-ignoring forms do not transpile anyway (#987). Excel's collation orders accented letters inside the
alphabet where ordinal does not (`"é" < "f"`); the fixture records each such row as a known difference until
culture-aware comparison crosses.

### 8. Proof

- **Pinned against Excel, without Excel in CI.** The fixture is a workbook, `tests/Fixtures/formulas.xlsx`, made
  ONCE in Excel from a source we generate (decided with Edgar, 2026-12-10): the engineer writes the list of formulas
  (`formulas.fixture.tsv`: a cell, its formula, the inputs it reads) and generates from it an unsaved workbook whose
  cells hold the formulas and no cached value; Edgar opens it in Excel for the web and saves it, and the saved file
  is committed as it came back. Saved by Excel, it stores each formula (`<f>`) beside the value Excel
  computed (`<v>`, its cached value). The test reads the two from the package's XML with `System.IO.Compression` and
  `System.Xml` (test code only; no package dependency), evaluates every `<f>` with the engine, and compares with
  `<v>`. A row where we differ on purpose sits in `formulas.differences.txt` with its reason, a list that may only
  shrink. The workbook is never regenerated by our code: a new row (the tiers of PR 4) is added by regenerating the
  source and handing it to Edgar for Excel for the web again.
- **Conformance on both sides.** The conformance suite transpiles the package as an app's build does (the
  referenced-projects path, through `AppBuild`, over a test app that references it) and runs the same fixture's
  formulas in the twin under Bun in `en-US`, `pt-BR`, `de-DE` and `fr-FR`, comparing every value with .NET's.
- **The budget** of decision 5, a test that fails.
- **Goldens** of a formula being edited with three references: the cell editor, the formula bar and the rectangles
  on the grid, on Photon's reference renderer and in Chromium.
- **The route** (decision 1) is proved through the REAL consumer path once: the package packed to a local feed and
  consumed by an app (the wiki's BuildFlow recipe), the app's bundle holding the engine's modules and `=1+1` showing
  2 in the browser.

### 9. Slicing, decided with Edgar (2026-12-10)

| sub-issue | what | points |
|---|---|---|
| 7a | The route: a package of write-once C# that an app opts into reaches the browser (the marker, `Sdk.targets`, eqc asking the assembly), proved by a test package through the local feed; the empty `eQuantic.UI.Sheet.Formulas` project and its packaging | 8 |
| 7b | The engine: the seam's calculation half (`Bind`, `Evaluate`, `Dependents` over a set, `Circular`, steps), the parser, the evaluator, the node graph and the area index, cycles, the catalogue registry with tier 1 and app functions, Excel's form stored and the culture's separators shown, the fixture workbook, conformance, the budget | 13 |
| 7c | References follow the grid: `Shift`, `Relocate`, `Move`; insert and delete with `#REF!` and their undo, fill and Ctrl+Enter, internal copy and paste, `MoveRange` | 8 |
| 7d | The editing experience: `ISheetEntryAssist`, the formula language, coloured references in the entry and on the grid, Point mode, F4, completion and argument hints, goldens | 13 |
| 7e | Tier 2 (statistics, logic, text) | 8 |
| 7f | Tiers 3 and 4 (dates, lookup), volatile functions | 8 |
| 7g | Function names in the culture (resx in the four languages beside English the wiki speaks) | 5 |

The seven sub-issues stand on the board with these points (63 in all), and are delivered in FOUR pull requests:

| pull request | closes | points |
|---|---|---|
| PR 1 | 7a and 7b: the route and the engine | 21 |
| PR 2 | 7c: references follow the grid, `MoveRange` with no gesture (#986 binds cut-and-paste and the border drag to it later) | 8 |
| PR 3 | 7d: the editing experience | 13 |
| PR 4 | 7e, 7f and 7g: tiers 2 to 4 and the names in the culture | 21 |

PR 1 first; PR 2 and PR 3 after it in either order; PR 4 after PR 1. Each pull request carries the OpenSpec change
of what it delivers and archives it before it merges, so `openspec/specs` on `main` always matches the code on `main`
(CLAUDE.md, Workflow > OpenSpec): PR 1 carries this change, `a-sheet-calculates-its-formulas`, whose requirements are
the route's and the engine's, and its archive keeps this design whole as the record of all of #989; PR 2 carries
`references-follow-the-grid`, PR 3 `a-formula-is-written-with-help`, and PR 4
`the-catalogue-grows-and-speaks-the-culture`, which modifies the catalogue's requirement and the shown form's that
this change archives. The three later changes have no design of their own: they point here, by this change's name and
its decisions' headings. Between PR 1 and PR 2, an insert or a delete moves a formula with its cell and leaves its
text as written, and a fill or Ctrl+Enter writes a formula's text unchanged; `FormulaCalculator`'s `Shift`,
`Relocate` and `Move` are declared with the seam and answered by PR 2.

## Risks / Trade-offs

- [Every build of a calculating app transpiles the package] → measured and ceiled in task 1.5; decision 1's second
  alternative is the fallback if the ceiling cannot be met.
- [An area index scanned per change grows with the number of range formulas in a column] → benched with 100 000
  `=SUM(A(n):A(n+9))` formulas; an interval tree replaces the list if the bench says so.
- [Excel's own results for a fixture row may depend on the Excel version] → the fixture records the version that
  saved it (`docProps/app.xml`).
- [Text comparison differs from Excel's collation for accented letters] → recorded per row in the differences list.
- [`ListSeparator`, `ToString("G15")` and `Math.Round` with `MidpointRounding` may not all transpile] → measured in
  task 1.7; a gap is fixed in the transpiler (principle 14), never worked around in the package.

## Migration Plan

An app that implemented `ISheetCalculator` (none in this repository outside tests) moves `Evaluate(cell, input,
document)` to `Bind(cell, input)` plus `Evaluate(cell, document)`, and `Dependents(cell)` to
`Dependents([cell])`, and adds the new members. An app that wants formulas adds the package and passes
`new FormulaCalculator()` to its `SheetController`. Copying a cell an app's calculator claims now puts what the cell
SHOWS on the clipboard.

## Decided with Edgar (2026-12-10)

1. Formulas are stored in Excel's form and shown in the culture's; the culture's punctuation (decimal and list
   separators, boolean words) is shown from 7b, and function names are localised in 7g through resx.
2. Seven sub-issues on the board with the points of decision 9, delivered in four pull requests.
3. The engineer generates `formulas.xlsx`'s source; Edgar opens it in Excel for the web and saves it; the saved file
   is committed.
4. `MoveRange` lands in 7c with no gesture; #986 binds cut-and-paste and the border drag to it later.

## Open Questions

1. (engineer, PR 3) Can the code editor's completion popup and argument hint components be placed in the grid's
   overlay coordinates, or does the family draw its own from the same sessions?
