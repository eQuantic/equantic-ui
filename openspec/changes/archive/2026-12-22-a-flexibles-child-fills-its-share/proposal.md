# Proposal

Closes #2590, a Bug under #2498.

## Why

A `Flexible` shares its container's leftover room, and the two targets disagreed about what its child does with the
share. Photon lays the child out in a slot: a child that states no size fills it on both axes. The web wrote the item as a
block, which gives its child the width and leaves it as tall as its content, so a pane in a column's share ended where its
content did, with the rest of the share empty under it, a list in one grew past its share and never scrolled, and a button
or a text hugged on both axes.

## Prior art

- **Flutter** has two: `Flexible` is loose, so its child may be smaller than its share, and `Expanded` is the tight one,
  which fills the main axis. The cross axis is the container's `crossAxisAlignment`. Most code writes `Expanded`.
- **Blazor** has no layout of its own: an app writes the browser's flexbox, where a flex item's own box fills its share
  and what is inside it is a block.
- **.NET MAUI**'s `FlexLayout.Grow` sizes the view itself, so the view fills its share on the main axis, and
  `AlignItems` stretches it across.

What this does: the one node is tight on both axes, which is the maintainer's decision on the issue. There is no
`Expanded` and no fit to choose. A child that keeps its content's size is put in a `Row`, a `Column` or a
`Stack`, which fills the slot and aligns it there.
`Flexible`'s summary says so, and why it differs from Flutter's default.

## What Changes

- **The web's item is a grid of one cell**, in both lowerings: `display: grid`, `grid-template-rows: minmax(0, 1fr)`,
  `grid-template-columns: 100%`. A child that states no size is stretched to the cell and a fixed one keeps its size. The
  column is `100%` and not `1fr`: a `1fr` column tells the containers around it that its content can shrink to nothing, and
  a word in a table's cell was squeezed from 134 to 60, in Chrome and in Firefox.
- **`/shares`**, a page of the dashboard whose cases both targets lay out against one table.
- **A `Pinned` is as tall as its content**, in a share or in a row that stretches, on both targets. It travels inside what
  holds it, and the slot would have stretched it to its whole height: measured in Chrome and in Firefox, a rail that stayed
  at 10 went away with the page. On Photon a rail in a share of a stretched row had no travel already.
- **What takes its child's size is laid out in the slot as its child is.** A pressable, a link or a group is an element on
  the web, and the cell would have stretched that element alone: measured in Chrome and in Firefox, a button in a row's share
  stood its content 68 down in the middle of the slot, and took a press all over it around a control of 60 by 24. Each such
  element is now a cell of its own, which fills the axes its child fills. The one classifier that says whether a node keeps
  a size, `DeclaredSize`, moves from Photon's measure pass to the vocabulary, so both targets ask it.
- Photon changes in the `Pinned` alone.

## Capabilities

### Modified Capabilities

- `flex-layout`: a share is a slot its child fills on both axes, on every target.
- `scrolling`: a pinned node is as tall as its content, whatever holds it.
