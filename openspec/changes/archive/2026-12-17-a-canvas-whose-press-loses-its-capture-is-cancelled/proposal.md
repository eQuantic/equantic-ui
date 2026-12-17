# Proposal

Closes #2515, a Bug under #2498, found in #2514's review.

## Why

On the web a canvas captures the pointer at its press, and since #2514 it hears the end of a press through `pointerup` or
`pointercancel`. A press can also lose its capture with neither: to another capture, or to the canvas's element leaving
the page while the press is down (a rebuild that keys it anew, a panel closing over it). The browser then fires
`lostpointercapture`, and the up never reaches the old element, so the app heard neither `OnPointerUp` nor
`OnPointerCancel`, and a drag drawn on the canvas stayed open. Photon has no such case: a press that ends without its up
reaches the canvas's cancel (#2491).

## What Changes

- **The web's canvas follows its press by pointer.** Its press is recorded at `pointerdown` and ends at its
  `pointerup`, its `pointercancel`, or its capture lost first. A capture lost before either calls `OnPointerCancel`
  once: through the canvas's own `lostpointercapture`, or, when its element left the page, through the document's,
  where the browser fires it then.
- **The up is the press's.** A canvas hears an up only for a press it took and has not seen end, as Photon gives the up
  to the canvas that took the press: never after its cancel, and never for a press another canvas took.
- The browser fires `lostpointercapture` after an up and after a cancel as well, and neither is a second end.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a canvas whose press loses its capture before its up hears a cancel, and an up only for its own press.
