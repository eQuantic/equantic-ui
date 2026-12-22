# Proposal

Closes #2631, a sub-issue of #2498.

## Why

On Photon, a scroll view built with an `Offset` of its own, a restored position or a list opened at an item, jumped to
the top of its content at the first notch of the wheel and glided down from there. The clock worked the target out
from where the view stood and glided from what its position kept, which is nothing until the view has been moved, read
as 0. A line or a page by the keyboard goes the same way. With smooth scrolling off, or once the view had been moved by
any other means, nothing showed.

Flutter's scroll position holds its pixels from the first frame, set from the controller's `initialScrollOffset`, so
every activity starts from them. Here the node's offset stands until something moves the view, so an app that builds it
again with another offset still moves it. What was missing is writing it down when the first movement begins.

## What Changes

- A glide is sent from where the view stands, and writes it on the view as it starts. A movement that moves nothing
  writes nothing, so the node's offset still decides.
- A fling carries on only a view that something has moved. A finger's drag always writes the offset first, so nothing
  an app does changes; it read 0 for a view nothing had moved.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: the first movement of a scroll view starts where the view stands, on Photon.

## Impact

- **Public surface** and **developer surface**: none.
- **The web**: none, since the browser owns the scroll.
- **Tests**: `SmoothScrollTests` and `NodeStateTests`, on the Photon host with no window.
