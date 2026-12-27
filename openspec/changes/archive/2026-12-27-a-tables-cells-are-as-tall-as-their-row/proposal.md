# A table's cells are as tall as their row

## Why

Closes #2824, a bug under #2736. A `DataTable`'s row states a least height, `TableTheme.DataRowHeight`, 52 by default. It is
the height of the box around the grid of the row's cells, and a grid is as tall as its tallest cell, so the grid stood at the
row's top and what the cells draw stood above the row's middle. Measured in Chromium, a row of a name and a `Checkbox` was 52
tall and its cells 40: the checkbox had 10 over it and 20 under. A row of words alone has shorter cells, and was further off.

It had a second effect. A cell cuts what it draws (#2681), a control's touch target with it, so a checkbox alone in a row
answered a finger over 40 of its 48.

## Prior art

- **Flutter** states the least height on the cell: `DataTable._buildDataCell` builds a `Container` whose constraints hold
  `dataRowMinHeight` and whose alignment is the middle, inside a `Table` whose rows are aligned to the middle too.
- **The web** gives a table's cell its row's height and stands what it holds in the middle by itself (`vertical-align`), which
  a grid of boxes does not.

## What Changes

- Each cell of a row is at least as tall as the row, less the border the row draws over and under it. A row still loading and
  the selection column's cells are the same, on the web and on Photon.
- What a cell draws stands in the row's middle, and a control in a row of the default height keeps its whole touch target.
- A developer writes nothing for it. A row is as tall as it was, and what it draws moves down by half of what its
  cells were short of it: 5 dp for a checkbox, 7 for a line of the body text.

## Impact

- Spec: `data-table`, one requirement added, and "What a cell draws stays inside its column" modified, which stated the 40.
- Code: `DataTable`, which the web realizer, the runtime and Photon draw from the same source. Neither the public surface nor
  the developer surface moves.
- A row whose tallest cell is taller than the least height is the grid's to stretch: a browser does, and Photon does not
  yet (#2829), so there the shorter cells of that row keep the least height.
- A picture test of a screen with a `DataTable` moves with it.
