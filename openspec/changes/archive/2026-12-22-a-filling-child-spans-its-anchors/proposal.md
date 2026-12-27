# Proposal

Closes #2595, a Bug under #2498.

## Why

A child anchored at two opposite edges of a `Stack` stands between them. On the web the anchor is an absolute box pinned at
both insets, so a child that fills it stops at the far one, whatever the child is. On Photon the room was given only to a
child that reads as filling where it is written, and that question is answered for a box, a flex, a stack, a drawing and a
few wrappers. A component that builds a filling box, a scroller, a canvas, a theme, an animated builder and an adaptive node
read as filling nothing. Between a start and an end each still got the room, as a block does (#2125); between a top and a
bottom each took the whole stack's height from its top anchor and ran past the stack's bottom. Measured on main in a 400 by
721 stack, `top: 12, start: 12, end: 30, bottom: 72`: a box was 358 by 637, and a component 358 by 721. In a stack that sizes
from its content the component was 0 tall.

## Prior art

- **Flutter**: `RenderStack` gives a child with both `left` and `right`, or both `top` and `bottom`, a tight extent, the
  stack's less the two. It asks nothing of the child, which is forced to that size.
- **Blazor** writes the CSS the app gives it, so the browser's absolute box decides, as on this SDK's web target.
- **.NET MAUI** has no anchored edges: `AbsoluteLayout` takes a rectangle, in units or in fractions of the layout.

The room is decided by the anchors here too, and asks nothing of the child. The child is offered the room and not forced to
it, which is where this SDK follows CSS and not Flutter: what has a size of its own keeps it.

## What Changes

- **On Photon a child anchored at both edges of an axis is offered the room between them, whatever it is.** What fills it
  stops at the far anchor, a scroller that hugs its content is capped there, and what has a size of its own keeps it.
- A child anchored at one edge is measured as it was. There a component that fills still takes the whole stack where a box
  stops at the far edge, and on the web it shrinks to nothing: that is another rule, with an issue of its own.

## Capabilities

### Modified Capabilities

- `layout`: the room between two anchors is the child's, whatever the child is.
