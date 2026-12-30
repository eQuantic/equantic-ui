## Why

Closes #3172, found while a row's least height was given to what fills it (#3108).

In a `Table`, a cell shorter than the tallest one of its row drew at the row's top: a line of text beside a picture 80 tall had 8
over it and 68 under it. A `DataTable` had the same defect and centres its cells since #2824.

A `Table` puts each row's cells in a `Grid`, and a `Grid` had no say over where an item shorter than its row stands. A `Row` has
one, `Cross`.

## What Changes

- `Grid` takes a `Cross`, as a `Row` and a `Column` do: an item shorter than its row stands at the row's top, in its middle or at
  its foot, on the web and on Photon. The default is a stretch, what a grid does today, and writes nothing.
- A `Table`'s header and rows ask for the middle. A control in a cell stands there too, where it stood at the row's top, and
  every text a builder returns is the grid's item, the two that kept a box since #2293 included.
- An item whose content fills its height keeps its row's height on the web, whatever the grid's `Cross`.
- On Photon a grid taller than its rows shares the rest among them, as a browser does, so each `Cross` answers the same there.

**BREAKING**: `cross` stands after `rowGap` in the `Grid` constructor and in the `Grid(…)` factory, where a line's stands after its
gap. A call that passed the factory's `width` by position names it now.
