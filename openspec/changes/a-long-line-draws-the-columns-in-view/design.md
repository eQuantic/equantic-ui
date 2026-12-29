# Design

## Prior art

- **Flutter** lays a paragraph out whole, an editable one included, and has no window inside a line.
- **Monaco** draws the first 10,000 characters of a line and stops (`stopRenderingLineAfter`), with a mark that says so.
- **CodeMirror 6** leaves gaps in a long line outside the view (`LineGap` in `viewstate.ts`), a margin of 2,000 characters on
  either side, each gap an element as wide as what it stands for, and never around the selection's ends.

This takes CodeMirror's way with the grid's arithmetic: the columns are cells of one width, so the room before the view is
known without measuring anything, and one empty room at the line's start is enough. Nothing is cut as Monaco cuts it.

## Decisions

- **Where the view stands is asked of the view.** The editor already keeps how far across it is, for the lists it opens over
  the code. A slide draws again only when the first column built changes, and only for code that has a long line, so ordinary
  code slides as it did, with no build.
- **512 characters.** A line up to that is drawn whole: it is more than most screens show, and a row of it costs what two
  ordinary ones do. Every line of ordinary code is under it, so nothing about them changes.
- **A margin of 64 columns, in steps of 64.** The view is covered from one to two margins before it and one to two after, so
  the frame that follows a step of the wheel has its columns already, as eight rows do up and down.
- **Before layout, 1,024 columns.** A server measures nothing. It writes the widest view it can turn out to be, a screen of
  8K, as it does for the rows (#2808).
- **The code stays as wide as its widest line**, which the block is told, so the scroll reaches as far as it did and does not
  breathe.
- **What a person selects, copies, finds or hears is the document's**, as it is for the rows out of view, so nothing is lost
  with the columns that are not drawn. A `CodeBlock` on a page of its own has no such model: the browser selects and finds in
  the page, so its lines stay whole.

## Not here

A line's text elements are still found from its start at each key, 0.8 ms for 10,000 characters, and its colours are still
read whole.
