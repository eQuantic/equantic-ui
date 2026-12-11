# Proposal

Closes #2210 (7d), the third of four pull requests of #989, slice 7 of the spreadsheet plan
(`docs/SPREADSHEET-PLAN.md` §7), itself a sub-issue of the epic #981. Builds on `a-sheet-calculates-its-formulas`
(PR 1, 7a and 7b), whose design is the design of all of #989 and is this change's: its decisions "6. The editing
experience, through the code engine" and "9. Slicing, decided with Edgar (2026-12-10)", and its one open question,
whether the code editor's completion popup and argument hint can be placed in the grid's overlay coordinates, which
this change settles first. That change is archived by PR 1, so its design is read under `openspec/changes/archive/` by
its name.

## Why

Since PR 1 a sheet calculates, but a formula is typed as plain text: nothing shows which cells it reads, a reference is
written only by typing it, and the catalogue's names are found only by knowing them. Excel colours each reference in
the entry and outlines the range it names on the grid, writes a reference from an arrow, a press or a drag (Point
mode), cycles a reference's anchors with F4, completes function names and hints their arguments.

## What Changes

- **Each reference is coloured.** In the cell editor and the formula bar each reference of a formula being edited is
  drawn in a colour of the theme's sheet slot, and the range it names is outlined on the grid in the same colour, on
  the web and on Photon. The slot's colours default to the theme's data series; an app's theme may name its own
  (`SheetTheme.References`).
- **Point mode.** Where an operand may start, an arrow writes the reference of the cell it moves to, Shift extends it
  to a range, a press on the grid writes a cell's reference and a drag a range's; F2 switches between Point and Edit.
- **F4 (⌘T on a Mac)** cycles the reference at the caret through `$A$1`, `A$1`, `$A1` and `A1`.
- **Completion and the argument hint.** A name being typed is completed from the catalogue's names as the culture
  shows them, the app's own included, and Tab writes the name and `(`; inside a call a hint shows the parameters with
  the culture's argument separator and marks the one the caret is in.
- **No break.** `SheetEditMode` gains `Point`, appended (the enum's values are ABI-pinned, `EnumValueAbiTests`), and
  `ISheetEntryAssist`, declared by PR 1, is implemented. No migration line is needed.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet-formulas`: four requirements ADDED, "Each reference is coloured in the entry and outlined on the grid",
  "Point mode writes a reference from the grid", "F4 cycles a reference's anchors" and "Function names complete and
  their arguments are hinted". Completion lists the names the calculator's `Display` writes, so it shows the culture's
  names once `the-catalogue-grows-and-speaks-the-culture` lands, whichever of the two pull requests lands first.

## Impact

- **Package** `eQuantic.UI.Sheet.Formulas`: `ISheetEntryAssist` implemented (the formula language's tokens,
  `References`, `ReferenceSlot`, `CycleAnchor`, the completion and signature providers over the catalogue), answered
  by `FormulaCalculator.Assist`. Its `PublicAPI.Unshipped.txt` moves if the assist's type is public.
- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `SheetEditMode.Point`, `SheetEntryLanguage` taking the assist's
  language for a claimed entry, the keymap's F4 command; its `PublicAPI.Unshipped.txt` declares each.
- **Vocabulary** (`eQuantic.UI.Primitives`): `SheetTheme.References` and its hand-written TypeScript twin; its
  `PublicAPI.Unshipped.txt` moves.
- **Family** (`eQuantic.UI.Spreadsheets`): `EntryLines` draws each reference's span in its tint, `Spreadsheet` outlines
  each range in the overlay layer and draws the completion list and the hint. Its `PublicAPI` moves only if a
  constructor widens.
- **Realizers and Photon shells**: unchanged; the marks are the family's write-once components. **eqc, SDKs,
  templates**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged.
- **Documentation**: the wiki's Formulas page (editing, Point mode, F4, completion and hints) and the Components page's
  spreadsheet section, in the five languages; `docs/SPREADSHEET-PLAN.md`; a ledger entry under `docs/ledger/`.

## Principles

Follows: 5 (`References`, `Point`, `Assist`: words that exist without the web), 6 (the assist is the controller's
model, as a `TextField`'s formatters are `TextEditingController`'s; the outlines are drawn in the overlay layer of
Flutter's third tree, never by restyling cells), 15 (the editing marks are the family's components, coloured from the
theme slot; no new `CodeDecorationKind` widens both realizers). Bends: none.

## Delivery

This pull request carries this change and archives it before it merges (`openspec archive
a-formula-is-written-with-help --yes`), so `openspec/specs` on `main` matches the code on `main`. It lands after PR 1,
in either order with PR 2 and PR 4.
