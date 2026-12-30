## Context

A `Table`'s row is a `Grid` of equal columns inside the box that states the row's least height. #3108 made that grid's row stand in
the middle of the least height. What decides where a shorter cell stands is the tallest cell, inside the grid.

## Goals / Non-Goals

**Goals**

- A shorter cell in the middle of its row, on both targets, with no node of a cell's own.

**Non-Goals**

- An item that says where it stands by itself. Nothing asked for it, and `Cross` on the grid answers for a whole row.
- An item that fills its cell on Photon, a box whose content fills it included, which is #2829.

## Decisions

### One declaration for the grid

A box around each cell would add a node a cell, on every table there is, and #2293 asks for fewer. Flutter's `Table` says it once,
`defaultVerticalAlignment`, with `TableCellVerticalAlignment.middle`. The name here is the one the vocabulary has for the same thing
in a line, `Cross`, with the same values.

### The default writes nothing

CSS stretches a grid's items where nothing is said, so a stretch is no declaration and no existing grid's markup changes.

### What fills its cell keeps its row's height on the web

`align-items: center` makes an item as tall as its content, and a `height: 100%` inside it is then of no height: a coloured cell or
a vertical rule, which a stretched item gave its row's height, was as tall as its words. Such an item says `align-self: stretch`
itself. A stack covers itself with each of its layers, whatever they hold, so a layer is asked by what it holds, and a badge stays
in the middle.

### Photon shares a grid's height among its rows

CSS stretches a grid's automatic rows over the height it was given, so a `Cross` put an item in the middle of a taller row there
and at the top on Photon, whose rows were as tall as their items. The alternative, `align-content: start` on the web, would
have moved every grid an app has today that is taller than its rows. Photon takes the web's answer, for a stretch too.

### A text is a table's cell, whatever its drawing follows

#2293 made a text a builder returns the grid's item and kept a box around two of them, one cut to several lines and one filled with
a gradient: a stretched item is as tall as its row, a browser paints the lines past the cut in that height, and the gradient runs
over it. An item in the middle of its row is as tall as its lines, so neither needs the box. A control keeps its box, which the grid
stretches across the column in its place, and it stands in the row's middle beside the words.

### On Photon the item is moved, never measured again

The row's height is known once every item is measured, so the placing pass offsets each item by the room its row leaves over it. No
item is measured a second time.
