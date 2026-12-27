# Proposal

Closes #2268 and #2269, two Bugs of the spreadsheet (#981).

## Why

A sheet can have Excel's 1 048 576 rows by 16 384 columns, and two of its commands did not hold there.

An insert of rows or columns moved what the sheet holds past its last line. Past XFD a cell's key is the next row's
first cell, so with 5 in XFD1 and 7 in A2 an insert of one column left one of the two values, in A2, and since the
formulas move with their cells a formula could be written over another cell the same way.

A copy walked every cell of the selection, twice: once for the text and once for the inputs the sheet remembers, so ⌘A
and ⌘C on a sheet of 100 000 rows by 100 columns built twenty million strings whatever the sheet held.

## What Changes

- **An insert that would push a cell off the sheet is refused**, as Excel refuses it: nothing changes, no undo step is
  recorded, and `SheetController.Insert` answers `false`. The app decides what it says about it.
- **`SheetController.Delete` takes the lines the sheet has**: a band past the last one ends there, and `false` means
  that there was none to delete.
- **The undo of either puts back the sheet's lines and their sizes.** An insert on a full sheet shrank it by its undo,
  and a deleted row came back at the default height.
- **A copy costs what the selection holds.** The text of a selection that reaches the sheet's last row or column ends at
  the last cell that holds something, as Excel's does, and the sheet's own paste still writes the whole shape, emptying
  what the empty cells land on.
- **An empty cell copies as an empty line**, as Excel writes it, so copying one and pasting it clears a cell. It put
  nothing on the clipboard, and the paste wrote whatever was there before.
- **A copy longer than a string can be is refused** on every target alike, and a cut of it empties nothing.

## Impact

- `eQuantic.UI.Sheet` and its twins in the runtime. No realizer, no shell and no setting changes.
- **Break**: `SheetController.Insert` and `SheetController.Delete` answer a `bool`. A call that ignores the answer
  compiles as it did.
- docs/PRINCIPLES.md: the engine is written once, so both rules hold in .NET and in the browser by one implementation, and
  the vocabulary names nothing of a target.
- `openspec/specs/spreadsheet`
