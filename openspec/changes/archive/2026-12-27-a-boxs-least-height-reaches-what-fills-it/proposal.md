## Why

Closes #3108, found while a table's cells were given their row's height (#2824), and #3171, found while this was measured.

A row that states a least height and holds something shorter drew it at the row's top. A `ListItem` of one line is 52 tall and
draws 20, and had 8 over it and 24 under it. A `Table`'s row of words is 44 and had 8 and 16. The handoff draws a list's row in
its middle.

The least height is the outer box's, and the row inside it was as tall as what it held. A child that fills a box takes the box's
least height on Photon and did not in a browser, where `height: 100%` of a box that states only `min-height` is of no height at
all. A greatest height is the same: a scroller in a box that fills a capped box grew past the cap, was cut there, and scrolled
nothing.

## What Changes

- On the web, a box that states a least height or a greatest one, and no height, lays the child that fills it out in a grid of
  one row that shares the box's height. The child is as tall as the box, and so is what fills the child. Both producers write it.
- A `ListItem`'s row and a `Table`'s fill the box they stand in, and draw what they hold in its middle, on both targets.

No public member changes. An app's lists and tables draw up to 8 lower in their rows, whose heights do not change, and a box of
an app's own that bounded a child that fills it is laid out on the web as it already was on Photon.
