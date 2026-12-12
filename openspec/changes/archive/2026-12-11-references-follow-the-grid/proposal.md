# Proposal

Closes #2209 (7c), the second of four pull requests of #989, slice 7 of the spreadsheet plan
(`docs/SPREADSHEET-PLAN.md` §7), itself a sub-issue of the epic #981. Builds on `a-sheet-calculates-its-formulas`
(PR 1, 7a and 7b), whose design is the design of all of #989 and is this change's: its decisions "2. The seam, widened
once" (`Shift`, `Relocate`, `Move`, the snapshots undo restores, `MoveRange`) and "9. Slicing, decided with Edgar
(2026-12-10)". That change is archived by PR 1, so its design is read under `openspec/changes/archive/` by its name.

## Why

Since PR 1 a sheet calculates, but its references do not follow the grid: an insert or a delete moves a formula with
its cell and leaves its text as it was written, so `=A5` reads the wrong cell after a row is inserted above row 5, and
a fill or Ctrl+Enter writes the same text into every cell. Excel moves every reference with the cells it names, turns
a reference into a deleted cell into `#REF!`, shifts a copied formula's relative references, and gives back the exact
formulas on undo. A grid that stands beside Excel does all of it.

## What Changes

- **An insert or a delete moves every reference past it**, anchored or not; a range across an inserted band widens and
  one across a deleted band shrinks; a reference wholly inside a deleted band becomes `#REF!` in the formula's text.
  Undo and redo give back each formula's text and value exactly, never re-derived from `#REF!`.
- **A fill, Ctrl+Enter and a paste of what the sheet copied relocate formulas**: relative references shift by the
  distance from the source, anchored ones hold, and one shifted off the grid becomes `#REF!`. A paste of text from
  another application is written as typed.
- **A copy puts on the clipboard what the cells show**, as Excel and Sheets do. A sheet without a calculator copies
  exactly what it copies today, since an input no calculator claims shows as it is.
- **`SheetController.MoveRange(source, to)`** (NEW): the cells' inputs and values move unchanged and every reference
  into the moved range follows it, as one undo step. No gesture calls it yet; #986 binds cut-and-paste and the border
  drag to it (decided with Edgar, 2026-12-10).
- **Behaviour change, not an API break**: copying a cell a calculator claims puts its shown value on the clipboard
  instead of its input. Migration line: *an app that read a calculating sheet's copied text as inputs reads what the
  cells show; copy and paste inside the sheet keeps the formulas.*

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet-formulas`: two requirements ADDED, "References follow inserted and deleted rows and columns" and
  "References follow fills, copies and moves". PR 1's requirement "A step recalculates what follows it, once, in order"
  already says that a fill never continues a line of formulas as a series; this change does not modify it.

## Impact

- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `ShiftRows`/`ShiftCols` ask `calculator.Shift` for the user's
  step and the `SheetEdit` records the rewritten formulas' snapshots; `SheetController` relocates on fill, Ctrl+Enter
  and an internal paste, remembers the copied range, and gains `MoveRange`. Its `PublicAPI.Unshipped.txt` declares
  `MoveRange`; the transpiled twins are regenerated.
- **Package** `eQuantic.UI.Sheet.Formulas`: `FormulaCalculator`'s `Shift`, `Relocate` and `Move`, declared by PR 1,
  are answered. Its public surface does not move.
- **Family, vocabulary, eqc, realizers, Photon shells, SDKs and templates**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged.
- **Documentation**: the wiki's Formulas page (references that follow the grid) and the Components page's spreadsheet
  section (copying a formula), in the five languages; `docs/SPREADSHEET-PLAN.md`; a ledger entry under `docs/ledger/`.

## Principles

Follows: 9 (the structural fix: the calculator answers the texts that change and the document stays their one writer,
rather than every formula parsed again on every insert), 13 (the clipboard's behaviour changes with no switch kept for
the old one), and Excel winning where Excel and Sheets differ (`SPREADSHEET-PLAN.md` §6). Bends: none.

## Delivery

This pull request carries this change and archives it before it merges (`openspec archive references-follow-the-grid
--yes`), so `openspec/specs` on `main` matches the code on `main`. It lands after PR 1, in either order with PR 3 and
PR 4.
