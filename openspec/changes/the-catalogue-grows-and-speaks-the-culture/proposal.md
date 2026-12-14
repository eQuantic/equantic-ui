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
  `NOW` read the controller's clock, `SheetController.Now`, which a test sets; `OFFSET` and `INDIRECT` are volatile, and
  `INDIRECT` reads its text with the formula grammar.
- **Function names in the culture** (7g): the entry and the formula bar show each built-in's name in the culture's
  language (`=SOMA(1,5;2)` in pt-BR, `=WENN(WAHR;1,5;0)` in de-DE), read from a resx per language the wiki speaks
  beside English, and a formula typed with them is stored in Excel's form (`=SUM(1.5,2)`). An app's own function
  keeps its name.
- **No break.** `FormulaCatalog.Standard` grows; a formula that held `#NAME?` for a function of these tiers now
  computes. `SheetController.Now` is new. No migration line is needed.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet-formulas`: MODIFIED "The function catalogue is a registry an app adds to in C#" (four tiers instead of
  one, the volatile built-ins) and "A formula is stored in Excel's form and shown in the culture's" (function names in
  the culture); ADDED "Volatile built-ins read the sheet's clock and are recalculated in every step". The two MODIFIED
  requirements are PR 1's, in `openspec/specs` once `a-sheet-calculates-its-formulas` is archived. The completion of
  `a-formula-is-written-with-help` lists the names `Display` writes, so this change modifies none of its requirements
  and the two pull requests land in either order.

## Impact

- **Package** `eQuantic.UI.Sheet.Formulas`: the functions of tiers 2 to 4; a resx of the built-ins' names in
  Portuguese, Spanish, French and German, read through the typed accessor and reaching the browser as a referenced
  project's string catalogue does (`referenced-projects`); `Display` and `Store` translate names. Its
  `PublicAPI.Unshipped.txt` moves only if a public member is added.
- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `SheetController.Now`, the clock the date functions read; its
  `PublicAPI.Unshipped.txt` declares it, and the transpiled twins are regenerated.
- **eqc**: unchanged unless a function of these tiers meets a transpiler gap, which is fixed in the transpiler first
  (principle 14). **Family, vocabulary, realizers, Photon shells, SDKs and templates**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged.
- **Documentation**: the wiki's Formulas page (the catalogue by tier and the names in each culture) in the five
  languages; `docs/SPREADSHEET-PLAN.md`; a ledger entry under `docs/ledger/`.

## Principles

Follows: 3 (the names localised through resx and .NET's resource lookup, never a table of ours, completing the step
PR 1 left open), 9 (each function measured in .NET where .NET decides it, and pinned against the workbook Excel saved,
with a list of known differences that may only shrink), 14 (a transpiler gap met on the way is fixed in the
transpiler). Bends: none; text comparison stays ordinal and each row where Excel's collation differs is recorded as a
known difference, as the design decided.

## Delivery

This pull request carries this change and archives it before it merges (`openspec archive
the-catalogue-grows-and-speaks-the-culture --yes`), so `openspec/specs` on `main` matches the code on `main`. It lands
after PR 1, in any order with PR 2 and PR 3.
