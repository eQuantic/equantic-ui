# Proposal

Closes #2491, a Bug under #2498, found while fixing #2447.

## Why

`Canvas` offers `OnPointerDown`, `OnPointerMove`, `OnPointerUp` and `OnPointerLeave`, and nothing for a press that ends
without its up. A press ends that way when the system takes the pointer away (a shell's cancel, a capture another
window took), when a second press goes down while it is still followed (#2447), or when the browser fires
`pointercancel` on a touch it turned into a scroll. Neither target told the app: since #2502 Photon lets the canvas go
silently, and the web's lowering had no `pointercancel` handler. An app that draws a drag on a canvas (a selection
rectangle, a stroke being painted, a slider it draws itself) kept the drag open forever.

## What Changes

- **The vocabulary.** `Canvas.OnPointerCancel`, an `Action`, as Flutter's `Listener.onPointerCancel`. The factory
  `UI.Canvas` takes it, and the TypeScript twin and its wire type carry it.
- **Photon.** The host calls it where a press it follows ends without its up (`EndArmedPress`, from #2502): a shell's
  cancel, which both desktop shells send for a lost capture, and a press that goes down while the canvas's is
  followed. It comes once, and the canvas hears nothing more of that press, its up included.
- **The web.** The canvas's lowering listens for `pointercancel` and calls it.
- **Both.** A canvas that listens for the cancel alone takes the pointer, as one that listens for anything does.

For a developer: one more handler on `Canvas`, `OnPointerCancel = () => drag = null`.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a press that ends without its up tells its canvas so; the canvas hears a cancel in place of the up.
