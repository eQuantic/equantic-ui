# Proposal

Closes #987, slice 5 of the spreadsheet plan (`docs/SPREADSHEET-PLAN.md`), a sub-issue of the epic #981 (a grid
that stands beside Excel and Google Sheets). Fixes D7, D8 and the fill half of D16. Edgar put it ahead of slices
3, 4 and 6 on 2026-12-10, because the formulas of slice 7 (#989) operate on the values it types: its value model
and its calculator seam are the contract #989 builds on.

## Why

Every value of the sheet is text. `1234567` sits on the left as a word does, `7,01` on a pt-BR page is the same
kind of thing as `hello`, a date is a string, and nothing can tell a calculator what a cell means (D8). Long
text is cut with an ellipsis where Excel lets it run over its empty neighbours (D7). The fill handle only tiles:
`1`, `2` dragged down repeats `1`, `2` where Excel counts on, a double-click on the handle does nothing, and
dragging it back into the selection does nothing (D16). And typing in a column of names offers none of them.

## What Changes

- **A cell holds the value it means.** Beside what was typed, a cell holds a value: a number, text, a boolean, a
  date and time, or an error. Typed input is read in the app's culture by .NET's own rules, and as Excel reads
  it: `1,000` is a thousand and `7,01` is text in en-US; `7,01` is a number and `7.01` is text in pt-BR; `50%` is
  0.5; a date or a time the culture reads is a date; the culture's words for true and false are booleans; Excel's
  error codes are errors. The value is read when the input is written and kept, as Excel keeps it.
- **A cell shows its value's kind.** Numbers and dates stand at the end of the cell, text at its start, booleans
  and errors in its middle. Text that is wider than its cell runs over its empty neighbours, with no gridline
  through it, and stops at the first one that holds something. A number wider than its column shows `###`.
- **A calculator plugs in.** The engine knows that an input may be one something else computes: a calculator an
  app (or `eQuantic.UI.Sheet.Formulas`, #989) gives the controller claims such inputs and answers their values.
  Without one, `=7*6` stays the text that was typed.
- **The fill handle fills series.** Two numbers count on by their step, one date by a day, a weekday and a month
  by their names in the culture, a text ending in a number by that number; one number is copied, as Excel copies
  it, and holding Ctrl (⌥ on a Mac) while dragging switches between a series and a copy. A double-click on the
  handle fills down to where the column beside it holds data; dragging the handle back into the selection clears
  the cells it leaves.
- **AutoComplete.** Typing the start of a text that the column already holds above or below offers the rest of
  it, selected after the caret, as Excel does; typing on replaces it, and Enter takes it.
- **The status bar sums values.** A cell counts as a number when its value is a number or a date, so `1,000` adds
  a thousand in en-US.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet`: typed values and their reading in the culture, display by kind with spilling text and `###`, the
  calculator seam, fill series with the double-clicked and the dragged-back handle, AutoComplete, and the status
  bar's numbers read from the values.

## Impact

- **Engine** (`eQuantic.UI.Sheet`, transpiled into the runtime): the value model (`SheetValue`, its kind and its
  error), the reader of typed input, the document's values beside its inputs, the calculator seam
  (`ISheetCalculator`), the fill series, the fill handle's double-click and drag back, AutoComplete in the entry,
  and where text spills. Its `PublicAPI` declares each.
- **Components** (`eQuantic.UI.Spreadsheets`): `Spreadsheet` draws each cell by its value's kind, the spilling
  text over transparent empty neighbours, and `###`; `SdkStrings` gains the words for true and false in each
  culture, which the component hands the engine.
- **Web and Photon realizers**: unchanged; the cells are the components' boxes and texts.
- **Developer surface**: unchanged.
- **Documentation**: the wiki's Components page (the spreadsheet) in its five languages; `docs/SPREADSHEET-PLAN.md`;
  a ledger entry under `docs/ledger/`.
