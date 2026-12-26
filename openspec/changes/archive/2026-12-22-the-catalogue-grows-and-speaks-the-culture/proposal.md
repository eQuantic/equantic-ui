# Proposal

Closes #2211 (7e), #2212 (7f) and #2213 (7g), the fourth of four pull requests of #989, slice 7 of the spreadsheet
plan (`docs/SPREADSHEET-PLAN.md` §7), itself a sub-issue of the epic #981. Builds on `a-sheet-calculates-its-formulas`
(PR 1, 7a and 7b), whose design is the design of all of #989 and is this change's: its decisions "3. The formula is
stored in Excel's own form, and shown in the culture's" (the names in the culture), "5. Evaluation, the graph and
recalculation" (dates, volatile functions), "7. The catalogue, in tiers, and an app's own functions" (the tiers'
lists, collation), "8. Proof" (the fixture saved in Excel) and "9. Slicing, decided with Edgar (2026-12-10)". That
change is archived by PR 1, so its design is read under `openspec/changes/archive/` by its name.

## Why

PR 1 ships tier 1, 42 functions, and shows a formula in the culture's punctuation with English function names. An
app beside Excel needs the conditional statistics, the text functions, the dates and the lookups people reach for
first, and a Brazilian types `=SOMA(1,5;2)` where an American types `=SUM(1.5,2)`. Principle 3 (localisation is
.NET's) is met in two steps, decided with Edgar; this is the second.

## What Changes

- **Tier 2, statistics, logic and text** (7e): `SUMIF`, `SUMIFS`, `COUNTIF`, `TEXTJOIN`, `SUBSTITUTE` and the rest of the
  tier's 38 functions, `RAND` and `RANDBETWEEN` volatile.
- **Tiers 3 and 4, dates, lookup and reference** (7f): `DATE`, `EDATE`, `WEEKDAY` and the rest of the 20 date functions
  over Excel's serials; `VLOOKUP`, `XLOOKUP`, `INDEX`, `MATCH` and the rest of the 13 lookup functions. `TODAY` and
  `NOW` read the document's clock, `SheetDocument.Now`, which a test sets; `OFFSET` and `INDIRECT` are volatile, and
  `INDIRECT` reads its text with the formula grammar.
- **Function names in the culture** (7g): the entry and the formula bar show each built-in's name in the culture's
  language (`=SOMA(1,5;2)` in pt-BR, `=WENN(WAHR;1,5;0)` in de-DE), read from a resx per language the wiki speaks
  beside English, and a formula typed with them is stored in Excel's form (`=SUM(1.5,2)`). An app's own function
  keeps its name.
- **What a function may answer and read** (design, decisions 1 to 4): a reference as well as a value, an argument read as
  one value, as many or as where its cells are, arrays where a function reads many values, and each argument evaluated
  only when it is read. `C1:INDEX(C1:F1,3)` is a range.
- **Breaks (preview).** `ISheetCalculator.Dependents` and `Evaluate` go, and `Recalculate(SheetRecalculation)` replaces
  them: a calculator of an app's own loops over what it owes and calls `step.Hold(cell, value)`. `SheetController.Now`
  goes: write `controller.Document.Now = …`. `FormulaFunction.Evaluate` answers a `FormulaOperand`: a lambda that answers
  a `SheetValue` does not change, and a method named in its place changes its return type. A date before 1 March 1900
  holds Excel's serial, one less than before, and one before 1900 is text. A date or a time is typed in the shapes Excel
  reads: `1/31/30` is in 1930, `25:00` is a time, and `1:30PM` and `January 31 2024` are text. A formula that names its own
  cell in a branch it does not take is no longer circular. Each has its line on the wiki's Upgrading page.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet-formulas`: MODIFIED "The function catalogue is a registry an app adds to in C#" (four tiers instead of
  one, the volatile built-ins) and "A formula is stored in Excel's form and shown in the culture's" (function names in
  the culture), "A formula is read by Excel's grammar" (a range whose end is computed) and "A step recalculates what
  follows it, once, in order" (a cell that computes its reference waits), "Values are computed as Excel computes them" (a
  text past a cell's limit) and "A circular reference is reported as Excel reports it" (only what is read makes one); ADDED "Volatile built-ins read the sheet's clock
  and are recalculated in every step" and "An argument that reads many values is computed cell by cell". The first two MODIFIED
  requirements are PR 1's, in `openspec/specs` once `a-sheet-calculates-its-formulas` is archived. The completion of
  `a-formula-is-written-with-help` lists the names `Display` writes, so this change modifies none of its requirements
  and the two pull requests land in either order.
- `spreadsheet`: MODIFIED "A typed input is read as the value it means" (dates and times in Excel's shapes); ADDED "A
  date's serial is Excel's" (its 1900 calendar, and the clock on the document) and "A date or a time is typed in the shapes
  Excel reads".
- `transpiler-bcl`: ADDED "The shared random source crosses" (`Random.Shared`).

## Impact

- **Package** `eQuantic.UI.Sheet.Formulas`: the functions of tiers 2 to 4; a resx of the built-ins' names in
  Brazilian Portuguese, Spanish, French and German (`pt-PT` shows English names until a `pt` resource is written), read
  through the typed accessor and reaching the browser as a referenced project's string catalogue does (`referenced-projects`); `Display` and `Store` translate names. Its
  `PublicAPI.Unshipped.txt` moves only if a public member is added.
- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `SheetDocument.Now`, `SheetRecalculation` and
  `ISheetCalculator.Recalculate`; the package gains `FormulaOperand` and `FormulaReading`, and `FormulaParameter` and
  `FormulaArguments` widen. Each per-branch API file declares them, and the transpiled twins are regenerated.
- **eqc**: `Random.Shared` crosses. Any other gap a function meets is fixed in the transpiler first (principle 14).
- **The pack**: a source package's `.resx` files are packed beside its sources. **Family, vocabulary, realizers, Photon
  shells, SDKs and templates**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged.
- **Documentation**: the wiki's Formulas page (the catalogue by tier and the names in each culture) in the five
  languages; `docs/SPREADSHEET-PLAN.md`; a ledger entry under `docs/ledger/`.

## Principles

Follows: 6 (ClosedXML's engine read for the order of a computed reference; Flutter, Blazor and MAUI have none), 13 (what
is replaced goes), 3 (the names localised through resx and .NET's resource lookup, never a table of ours, completing the step
PR 1 left open), 9 (each function measured in .NET where .NET decides it, and pinned against the workbook Excel saved,
with a list of known differences that may only shrink), 14 (a transpiler gap met on the way is fixed in the
transpiler). Bends: none; text comparison stays ordinal and each row where Excel's collation differs is recorded as a
known difference, as the design decided.

## Delivery

This pull request carries this change and archives it before it merges (`openspec archive
the-catalogue-grows-and-speaks-the-culture --yes`), so `openspec/specs` on `main` matches the code on `main`. It lands
after PR 1, in any order with PR 2 and PR 3.
