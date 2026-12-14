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
- The scrollers and clipping boxes it is written in do not clip it: what it draws, the presses it takes and what
  counts as on screen are the window's (`DisplayListBuilder.PushUnclipped`, experimental surface).

## Capabilities

### Modified Capabilities

- `scrolling`: a floating header is fixed to the window.

## Impact

- `AFloatingPinnedTakesNoRoomTests` lays out, draws and presses the tree measured in Chrome.
- `DisplayListBuilder` gains `PushUnclipped` on the experimental native surface.
