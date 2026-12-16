## Why

Closes #2161, a Bug under #2069: on Photon a floating `Pinned`, the fixed header, did nothing its doc says. The web
lowers it as `position: fixed` at its offset from the window's top, `left: 0` and `right: 0`, so it spans the window,
takes no room and no gap in its parent, and stays put while the content scrolls under it. Photon measured it in its
column like any child, a gap below it, and the scroll view pinned it like a sticky header once the rows scrolled past
it. Its doc still carried a fence for a shell that landed long ago.

## What Changes

Nothing an app writes changes. A floating header on Photon is where the web puts it.

- A floating `Pinned` is laid out against the window: its child across the window's width and as tall as it comes
  out, the node empty in its parent's flow, then placed at its offset from the window's top once every ancestor is
  placed, so no scroll moves it.
- A line gives it no room and no gap, a single line and a wrapping one, whether it is written there or built by a
  component there. `LayoutTransparency` says it is not transparent, as an `Overlay` is not, so a parent's intrinsic
  size does not count it either.
- It is painted at the end of its layer, above everything the page drew, as the web's `z-index: 110` is above
  the page, whether it is written in a column or a component built it. The scrollers, clipping boxes and transforms
  it is written in reach none of what it draws, the presses it takes or what counts as on screen in it, and its
  focus stops, shortcuts and live regions keep its place in the document.

## Capabilities

### Modified Capabilities

- `scrolling`: a floating header is fixed to the window.

## Impact

- `AFloatingPinnedTakesNoRoomTests` lays out, draws and presses the tree measured in Chrome.
- No public member changes.
