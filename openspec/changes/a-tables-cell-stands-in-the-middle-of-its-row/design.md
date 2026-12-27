## Context

A `Table`'s row is a `Grid` of equal columns inside the box that states the row's least height. #3108 made that grid's row stand in
the middle of the least height. What decides where a shorter cell stands is the tallest cell, inside the grid.

## Goals / Non-Goals

**Goals**

- A shorter cell in the middle of its row, on both targets, with no node of a cell's own.

**Non-Goals**

- An item that says where it stands by itself. Nothing asked for it, and `Cross` on the grid answers for a whole row.
- An item that fills its cell on Photon, which is #2829.

## Decisions

### One declaration for the grid

A box around each cell would add a node a cell, on every table there is, and #2293 asks for fewer. Flutter's `Table` says it once,
`defaultVerticalAlignment`, with `TableCellVerticalAlignment.middle`. The name here is the one the vocabulary has for the same thing
in a line, `Cross`, with the same values.

### The default writes nothing

CSS stretches a grid's items where nothing is said, so a stretch is no declaration and no existing grid's markup changes.

### On Photon the item is moved, never measured again

The row's height is known once every item is measured, so the placing pass offsets each item by the room its row leaves over it. No
item is measured a second time.
