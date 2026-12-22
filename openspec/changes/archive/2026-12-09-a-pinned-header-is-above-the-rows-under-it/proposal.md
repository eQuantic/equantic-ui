# Proposal

Closes #2160, a Bug under #2069. It blocks #1558's collapsing headers.

## Why

On Photon a pinned header painted under the rows scrolled below it, and those rows took its presses. Photon emitted
a surface's children in child order, and a header is the first child of its column: the rows after it painted over
it, and their hit regions, registered later, won the press. The web writes the header `position: sticky` at
`z-index: 100`, a plane above the content (floating chrome at 110). Measured in a browser with the same tree,
scrolled 100: at the header's point the header is on top and takes the press, and below it the row does.

## What Changes

- **A node's children are emitted in paint order:** its other children first, then its pinned children, then its
  floating ones, each band in child order. A header is painted over its parent's content and takes the presses on
  it, and a floating header is a band above a pinned one, as on the web. A header pins within its parent (sticky's
  containing block), so what it can cover is its parent's content.
- **What follows the document stays at the header's place:** its focus stops, which Tab walks in order, its shortcuts,
  of which the last declared answers a chord, and its live regions, said in their order when they change together,
  are returned to where the header stands among its siblings.

Not in this change: a pinned header that outlives its parent (Photon pins with no end-of-container release, where
the web lets go) and a floating header laid out in flow (#2161).

## Impact

- `eQuantic.UI.Native.Components`: `EmitVisitor` (the walk of a node's children, the scroll view's and the clipped
  box's), `InputSink` and `FrameRegions` (returning stops and shortcuts to their place).
- `tests/eQuantic.UI.Native.Engine.Tests`: `APinnedHeaderIsAboveItsContentTests`.
- The wiki's Styling page. `openspec/specs/scrolling`.
