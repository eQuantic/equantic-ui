# Proposal

Closes #2565 and #2566, two Bugs under #2498, found while proving #2500, which gives every factory a key, and #2691,
#2706 and #2707, which reading the same walk found.

## Why

A key says which item of a list an element is, so a rebuild that reorders the list moves each element with its item. On
the web two cases broke that promise.

- **A key that comes back with another tag** (#2565). An item whose lowering changes element, a row that becomes a link,
  is replaced, and must be replaced once. When the list reordered in the same rebuild, the reconciler had read the old
  element before the patch replaced it, and its move pass put that old element back: the parent held one child too many,
  in the wrong order. Where the rebuild inserted an item before such a key and moved nothing, it anchored the insertion
  on the element it had taken out, and threw.
- **The rows of a navigable grid** (#2566). Each row is lowered inside a `role="row"` element, which had no key. That
  element is the sibling the reconciler matches, so a reorder rebuilt every row, and the focus and the state of its cells
  went with it, whatever keys the rows carried. Measuring it found the same in the two other containers that lower each
  child inside an element of their own: a `Stack`'s layers in their cells, and a custom layout's children in the wrappers
  its delegate moves.
- **A row drawn again by itself** (#2691). A composite writes into its rows below their roots: the ids its active
  descendant names, and a header's `columnheader` roles. A row that is a component of its own state was lowered without
  the composite around it, and lost them until the page rendered whole.
- **A calendar open in a grid's cell** (#2706). The walk that ids a row's cells went through a grid standing inside one, so
  a date field's days took the outer grid's ids, the calendar's active day named nothing, and the outer cells after it
  were counted wrong.
- **A cell that stops being one** (#2707). A component that is a cell and draws something else in a render of its own had
  the cell's id written back on what it drew, and the cells after it kept their old count.

## What Changes

- **The reconciler reads the element of a matched key after it patched it**, so what it moves, and what it inserts
  before, is the element the parent holds.
- **Siblings that repeat a key are matched one to one.** The children both lists begin or end with are matched by place, as
  before, and of the rest, those that share a key are matched in order, as the element engine matches them. The keyed diff
  matched every one of them to the last new child of that key, so the parent kept the others, drawn by nothing.
- **The element a container lowers a child inside carries the child's key**, in the server's lowering and in the
  browser's: a grid's row, a stack's cell, and a custom layout's wrapper, which is the `LayoutId`'s element and so carries
  its bookmark and its origin too. It is the key of the child the container was handed. A key that a component's build
  gives its own root stays on that root: every instance repeats it, and it changes when the component renders alone.
- **A composite's walk over its rows says what it wrote into**, so a component that stands between a row and its cells is
  lowered with the composite. One that is a cell, or stands inside one, is still lowered alone.
- **That walk stops at a composite inside a cell**, in the server's lowering and in the browser's: a grid or a tree there
  gave its cells ids of its own. Photon's search of a grid's active cell, which the menu key and a sort by the keyboard
  start from, counts the same way.
- **A component that was a cell and draws no cell is lowered with its composite**, which counts its cells again.

A developer writes nothing new. The runtime and the web realizer change, and no public or developer surface moves.
Photon matches the nodes themselves by their keys, so it had neither defect of the keys.

## Capabilities

### Modified Capabilities

- `element-tree`: a key that comes back with another element is replaced once, at its place in the new order, siblings that
  repeat a key are matched one to one, and a keyed layer of a stack and a keyed child of a custom layout keep their elements
  across a reorder.
- `navigable-composites`: a keyed row keeps its cells across a reorder, what a composite wrote into a row outlives a render
  of the row's own, and a composite inside a cell keeps the ids of its cells.
