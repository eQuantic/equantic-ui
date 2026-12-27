# Design

## Prior art

Flutter, Blazor and .NET MAUI have no spreadsheet. Flutter's `TableView` (`two_dimensional_scrollables`) scrolls a grid
of any size and holds no cells: its delegate says how many rows and columns there are, a size past what it can address
is the caller's to refuse, and a copy is what `SelectionArea` finds in the cells that are built, so what is off the
screen is not copied. Blazor's `Virtualize` and MAUI's `CollectionView` are the same: the items are the app's. None of
them has the question this change answers, so the authority is the program people compare the sheet with:

- **Excel** refuses an insert that would shift a nonblank cell off the worksheet, says so in a dialog, and changes
  nothing. Its copy of whole rows, whole columns or the whole sheet writes the text to the last cell in use, and a range
  picked inside the sheet keeps its size. An empty cell is an empty line on the clipboard.

What we do differently: the engine has no dialog, so it answers `false` and the app says it in its own words and
language.

## Decisions

**The refusal reads what is held, never the lines.** `HasRoom` walks the stored cells, as every other question about a
sparse sheet does, and only on an insert. A formula that spills past the last line would be the calculator's to answer,
and no function here spills.

**The sizes of the lines are kept by the edit.** An insert that pushes a resized, empty column past XFD loses its width,
and a delete loses the widths of its band. Both are in the undo step (`SheetEdit.RemovedSizes`), beside the cells it
already keeps.

**Every edit keeps the size the sheet had before it and has after it.** A full sheet does not grow by an insert and must
not shrink by its undo, so the size is recorded and never derived. It is recorded for every kind, since a paste past the
last line makes the sheet longer too: with the inserts' alone, undoing a paste and the insert before it and doing both
again put the pasted cells outside the sheet.

**What a step keeps is public.** A step is data a page may load (`HostHandRule`, #2948), and what crosses is what is public,
so a member only the engine sees is lost on the way and the browser undoes to another sheet. The sizes say nothing an app
should not know: `Changed` hands it the step. They are null where nobody said them, since an app pushes steps of its own
(`SheetHistory.Push`), and a size of zero there undid to a sheet of one cell.

**The copy keeps the held cells and the size of the selection.** The text says less than the copy knows: whole columns
end at the last cell in use, so the text of `A:A` is three lines where the paste has to empty a million cells. The
sheet's own paste reads what it remembers (the held cells, then `HeldIn` of the destination for what has to be emptied),
so both ends cost what is held. For that the sheet remembers a copy whether it calculates or not; a sheet without a
calculator gets with it Excel's rule for a cut, whose second paste does nothing.

**Where the text ends.** Only a selection that reaches the sheet's last row, or its last column, is cut at what it holds.
Cutting every selection would change what a bounded range pastes into another program, which counts its rows. A text that
is cut ends with a line break, as every text of Excel's does: without it a column holding one word copied as that word, and
the word copied from another program afterwards was taken for the sheet's own copy, whose paste emptied a whole column.
A text whose last line is empty ends with one too: a program that reads `x` and a line break counts one row, so a column of
two whose second cell is empty left the cell it landed on as it was.

**The bound is one number for every target.** Chrome's longest string is 536 870 888 characters and .NET's is twice that,
so the bound is Chrome's, computed before anything is built. A copy of everything between A1 and XFD1048576 is over it
whatever the cells hold.
