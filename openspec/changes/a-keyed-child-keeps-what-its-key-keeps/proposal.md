# Proposal

Closes #2565 and #2566, two Bugs under #2498, found while proving #2500, which gives every factory a key.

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
  went with it, whatever keys the rows carried.

## What Changes

- **The reconciler reads the element of a matched key after it patched it**, so what it moves, and what it inserts
  before, is the element the parent holds.
- **The element a grid's row is lowered inside carries the row's key**, in the server's lowering and in the browser's.

A developer writes nothing new. The runtime and the web realizer change, and no public or developer surface moves.
Photon matches the nodes themselves by their keys, so it had neither defect.

## Capabilities

### Modified Capabilities

- `element-tree`: a key that comes back with another element is replaced once, at its place in the new order.
- `navigable-composites`: a keyed row keeps its cells across a reorder.
