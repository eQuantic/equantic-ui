# Proposal

Closes #1662 (a trackpad's pinch, rotation and two-finger pan reach the app on every target), part of #1660, in the 3D epic #1624.

## Why

Two fingers on a trackpad reach an app as a wheel, or as nothing. A model viewer needs more: a swipe orbits, a pinch zooms, a turn of the hand rolls, and a wheel does something else again. Today a pinch is lost on macOS, and on Windows a list under it scrolls.

## What Changes

- `Listener` gains `OnPointerPanZoomStart`, `OnPointerPanZoomUpdate` and `OnPointerPanZoomEnd`, named as Flutter names them. Each hears a `PointerEvent` whose `PanZoom` says how far the gesture carried the content, by how much it scaled it and how far it turned it, all since its start.
- `PointerKind` gains `Trackpad`. A scroll says which device it came from, so an app tells a wheel's notches from two fingers.
- A trackpad's movement is told once to each listener: as a pan-zoom to one that asks for it, and as a scroll to one that does not, as until now.
- On the web, a pinch over a listener that hears pan-zooms no longer zooms the page.
- **BREAKING**: a pinch is no longer told to `OnPointerScroll` as a scroll with Control held, which is how a browser disguises it. A listener that zoomed on that hears it in `OnPointerPanZoomUpdate`, as `e.PanZoom.Scale`.
- **Three defects go with it.** On Windows a pinch over a list scrolled it, since Windows sends it as a wheel with Control, and a quick swipe was taken for a mouse's wheel and glided, since it reports more than a notch at once. In a browser a pinch over a table scrolled its grid and kept the page from zooming.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a listener hears a trackpad's gesture, and a scroll says which device it came from.

## Impact

- **Public surface:** the contract gains three callbacks, `PointerEvent.PanZoom`, `PanZoomReading` and `PointerKind.Trackpad`. `PointerEvent`'s constructor widens.
- **Code:** the vocabulary, the runtime's pointer controller, the Photon host, and the Windows and macOS shells. eqc, the SDKs and the templates do not change.
- **Principles followed** (`docs/PRINCIPLES.md`): the vocabulary's words are Flutter's, a capability is a node around any child, and one rule holds on every target. None is bent.
- **Not included:** a gesture made of these and of fingers on a screen (#1663), a trackpad on an iPad or an Android tablet, and Linux, which has no shell.
