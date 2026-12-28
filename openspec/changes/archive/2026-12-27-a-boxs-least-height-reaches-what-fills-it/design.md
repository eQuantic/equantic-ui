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
a button, starts at the box's start, since a grid would stretch it. A link is a block on the web, and is as wide as the box in both. The element says it (`justify-self`) and not the box:
the server's page holds every arm of an adaptive node, and each answers for its own width. So it does for its height: one arm that
fills is enough for the box to share its height, and one that states none starts at the row's start (`align-self`), as tall as what
it holds.

**An arm that does not fill is drawn as the box draws it alone**, which is what the page holds once it hydrates. A box that caps its
child is a flex column around such an arm, and any other is a block. So under a cap a button keeps the column's stretch, and an arm the
column would shrink, one that states a height it may lose or one that cuts what it holds, is no taller than the row. Its own greatest
height is laid beside the box's in one `min()`, and not beside a percentage: a percentage there counts for nothing while the box is
measured, and the box would be as tall as all the arm holds. An overlay's layer is held to the window by its edges, and is told none
of this: an alignment of its own makes it as tall as what it holds. Measured in Chromium and in Firefox against each arm alone, one
difference is left. An arm of the window's height, or a picture, that holds more than the cap is as tall as the cap in the page as it
is sent, and as what it holds in the column, whose items are never shorter than their content.

**Only for a child that asks for all the height**, or an adaptive node with an arm that does, which is read off what the child
lowered to, as a pressable's box already is. A
child that hugs keeps its own height at the top of the box, which is what Photon draws, and a capped box over such a child stays
the flex column it was.

**Only on a box whose height is not decided.** A stated height, or one an aspect ratio gives, is a height a percentage is of.

**A `Table`'s row gains one node, and a cell none.** A grid as tall as its tallest cell does not reach the row's least height, so a
line that fills the row centres the grid. A property of `Grid` that aligned its cells would save the node, and would be a public
member that a row's least height alone does not ask for. A cell shorter than the tallest of its row stands where it stood.
