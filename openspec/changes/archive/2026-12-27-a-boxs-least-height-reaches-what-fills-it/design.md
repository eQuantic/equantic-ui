## Prior art

- **Flutter** hands a box's constraints to its child, so the child of a `ConstrainedBox(minHeight: 60)` is 60 tall at least, and
  a `Row` in it centres what it holds. Its `ListTile` centres one, two and three lines unless the theme says otherwise.
- **.NET MAUI** and **WinUI** arrange a child that fills in the size its parent came to, `MinimumHeightRequest` included.
- **CSS** resolves a percentage height against a height the parent states, or against a grid area's or a stretched flex item's
  own size. A `min-height` and a `max-height` are neither.

## Decisions

**A grid of one row, `minmax(0, 1fr)`.** Measured with thirteen contents in Chromium, Firefox and WebKit against the block of
today:

| the box as | the child of a least height of 60 | what fills that child | a scroller under a cap of 100 |
|---|---|---|---|
| a block | as tall as its content | no height | grows past the cap |
| a flex column whose child grows | 60 | no height | 100, one box down 300 |
| a grid with a row of its own size | 60 | 60 | grows past the cap |
| a grid with a row of `minmax(0, 1fr)` | 60 | 60 | 100, and one box down 100 |

The column is `100%`: an `auto` column grows with a long word, where a block does not. What a block leaves as wide as its content,
a button or a link, starts at the box's start, since a grid would stretch it. The element says it (`justify-self`) and not the box:
the server's page holds every arm of an adaptive node, and each answers for its own width. So it does for its height: one arm that
fills is enough for the box to share its height, and one that states none starts at the row's start (`align-self`), as tall as what
it holds.

**Only for a child that asks for all the height**, or an adaptive node with an arm that does, which is read off what the child
lowered to, as a pressable's box already is. A
child that hugs keeps its own height at the top of the box, which is what Photon draws, and a capped box over such a child stays
the flex column it was.

**Only on a box whose height is not decided.** A stated height, or one an aspect ratio gives, is a height a percentage is of.

**A `Table`'s row gains one node, and a cell none.** A grid as tall as its tallest cell does not reach the row's least height, so a
line that fills the row centres the grid. A property of `Grid` that aligned its cells would save the node, and would be a public
member that a row's least height alone does not ask for. A cell shorter than the tallest of its row stands where it stood.
