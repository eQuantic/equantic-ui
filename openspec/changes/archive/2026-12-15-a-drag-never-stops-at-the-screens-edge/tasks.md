# Tasks

## 1. The vocabulary

- [x] 1.1 `PointerEvent.Delta` after `Position`, and `Listener.HoldsPointer`, with the runtime's twins (`PointerEvent` in `value-types.ts`, the `Listener` node and its wire shape). Verify: the public API files declare both, and every construction site builds the new shape.

## 2. Photon's host

- [x] 2.1 The host computes `Delta` for the listeners and the recognizers, says `HoldsPointer` from the drag past the slop to the press's end, and takes Escape while holding as a cancel for the listeners. Verify: `ListenerHostTests` covers:
  - the deltas of a drag;
  - the hold beginning past the slop and not before;
  - a click never held;
  - a finger never held;
  - the up ending the hold;
  - Escape cancelling, and the up after it heard by no listener.
- [x] 2.2 A recognizer's events carry the same delta as the listeners', read once per move (`Travel`). Verify: `RawGestureDetectorHostTests` still passes over the new shape. The delta itself is `ListenerHostTests`'s.

## 3. The web

- [x] 3.1 The listener's lowering marks a holding listener on both sides (`LowerListener` and `lowerListener`). Verify: `listener-holds` in the component parity fixture, which the C# side writes and the runtime's twin replays.
- [x] 3.2 The pointer controller and the arena read each event once (`held-pointer.ts`): the virtual position while locked, the delta, the lock asked past the slop on a mouse press, released at the up and the cancel, and the browser's own exit heard as a cancel. Verify: `pointer-listener.spec.ts` covers the deltas, the lock asked past the slop and not on a click, the virtual position, the release at the up, and Escape heard as a cancel. Then a real browser drags the dashboard's dial (`/gestures`), a holding listener.

## 4. The desktop shells

- [x] 4.1 Windows: `PointerHold` parks and warps the hidden cursor, and `PhotonWindow` holds while the host says so, ending at the up, at Escape and when the capture is taken. Verify:
  - `PointerHoldTests`, with a fake system;
  - `HeldPointerWindowTests`, with `EQ_DRIVE_THE_POINTER=1`, which drives the system's cursor past the screen's edge on a real window and reads the listener's travel. Without the hold, the same drive stops at x = 0 and fails.
- [x] 4.2 macOS: `MacPointerHold` detaches and hides the cursor and adds each event's delta. Verify: `MacPointerHoldTests`, with a fake system, on the CI's Mac. The real AppKit run is the Mac session's.

## 5. Documentation

- [x] 5.1 The wiki's Interaction page, in its five languages: "Holding the pointer for a drag", a subsection of the Listener's under the mark of 0.3.0-preview.2, which says what `Delta` is too, the older section left as it was. `docs/FLUTTER-PARITY.md`'s `Listener` row says where it goes past Flutter. The ledger entry, citing #1664.
