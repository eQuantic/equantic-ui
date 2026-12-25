# Proposal

Closes #2681, a Bug under #2498. It stands on #2596's fix, which starts a line that overflows at its start.

## Why

A flexible column holds its share of the table whatever its cells ask for (#2554), down to nothing, and a cell drew all
of its content all the same. In a payments row 624 wide the customers' column holds 80, and a name covers 86 of the
payment method beside it. At 314 and 424, the row's widths in a window of 390 and of 500, the column has no width at all
and every name is drawn over the methods. On Photon, which shortens a text to its line, a name reaches 20 past its
column at 624, and at 314 and 424 the customers' pictures stand over the methods.

## Prior art

- **Flutter**: a `DataTable`'s column is as wide as its widest cell unless the app says otherwise
  (`IntrinsicColumnWidth`), so nothing overflows, the table outgrows a narrow window, and `RenderTable.paint` clips
  nothing. A `TableView`, whose columns are the app's extents, clips each section of its viewport, and a cell is laid
  out at its column's width, where a text wraps or ends in an ellipsis. A menu opened in either is an `OverlayPortal`, a
  layer above the page that no clip of the table reaches, and `RawMenuAnchor` closes it when a scroller around it moves.
- **Blazor**: `QuickGrid` is an HTML table, whose columns grow with their content too. It cuts a heading's title with an
  ellipsis, and its options popup is an absolute box, cut by whatever hides its overflow.
- **.NET MAUI**: a `Grid` draws a cell past its column, `IsClippedToBounds` being false unless the app sets it, and a
  `Picker`'s list is the platform's.

Our columns keep their widths, as `TableView`'s do, and a cell holds any content, not a text alone, so the cut is the
cell's and covers what no ellipsis can: a picture, a row of controls, a chart. A panel already is a layer on Photon, as
in Flutter. On the web it was a box inside its anchor's, which the cell would have cut.

## What Changes

- **A `DataTable`'s cell is cut at its column's edge, a heading included, on both targets.** The cut is the cell's box
  and the inset the row's inside it. A box that carried both would be as wide as its inset in a column of no width, and
  show 24 of the content beside it. The selection column's cells are not cut: the table draws their checkbox, which
  fits, and whose touch target is taller than a heading.
- **On the web a box that cuts its content no longer cuts a panel opened inside it.** The runtime gives a panel such a
  box would cut a fixed place, where its placement put it, moves it in the frame its anchor moves, whatever moved it,
  and puts it back when it closes or when a scroller hides the anchor. A fixed panel adds nothing to what the page
  scrolls, so one that would hang below the window stands above its anchor, or comes up into the window where it fits on
  neither side. It holds for every box with `Clip`, not the
  table's alone, and a panel no box cuts is written nothing.
- **It has a limit.** Where the box with `Clip`, or one between it and the panel, has a transform, a blur or a backdrop
  blur, the panel is still cut: a browser places and cuts a fixed box inside the nearest box with one of them. #2806
  covers it.
- A panel opened straight inside a scroller is cut by the scroller, as it was.
- **On the web a box that cuts goes back to its start when the focus leaves it.** A browser scrolls such a box to show a
  control the keyboard reaches past its edge, and left it there: the cell showed the end of its content from then on.
  One that does not hold the focus, scrolled by a selection, goes back at once.

What a control inside a cell draws around itself, a focus ring, has the cell's inset for room. Its touch target ends
with the cell, where it ran into the rows above and below before.

## Out of scope

- The least width of a flexible column. In a window of 390 and of 500 the dashboard's customer column still has no
  width, so nothing of it shows, and nothing is drawn over its neighbour. `DataColumn.MinWidth` as its floor would
  change a table that fits today: a column left 40 for a number of two digits would take 64, and push the last column
  past an edge nothing scrolls to. So the floor goes with #2722, which makes such a table scroll sideways.

## Capabilities

### Modified Capabilities

- `data-table`: what a cell draws stays inside its column.
- `anchored-panels`: a box that cuts its content cuts no panel opened inside it, but for one a transform or a blur holds.
