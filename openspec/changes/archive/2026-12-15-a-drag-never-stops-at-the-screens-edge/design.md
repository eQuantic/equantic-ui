# Design

## Prior art

- **Flutter** has no way to hold the pointer. Its `PointerEvent` carries `delta` and `localDelta`, the distance since the last move or hover, zero on a down, an up and a cancel, and its drag recognizers build their updates from them. An app that wants the cursor held reaches for a platform channel per embedder. This design takes Flutter's `Delta`, with its meaning, and adds the hold Flutter lacks, as a property of the `Listener` that already follows the press.
- **Blazor** reaches the browser's pointer lock only through JavaScript interop, and a WebAssembly app writes the `requestPointerLock` call and the `movementX` handling by hand. **.NET MAUI**'s `PointerGestureRecognizer` reports positions and nothing relative, and has no lock on any platform. Both leave the work to the person, in the platform's language, which the product principle refuses.
- **The browser's Pointer Lock API** hides the cursor, freezes `clientX`/`clientY` and reports `movementX`/`movementY`. It must be asked during a user activation, Escape always leaves it, and the cursor shows again where the lock began.
- **Blender** ("continuous grab") and **Godot** (`MOUSE_MODE_CAPTURED`) hold the cursor for the length of an operation: Blender while a value is dragged or a view is orbited, and Blender's Escape cancels the operation and restores the value.

## Decisions

### A property of the listener, decided at the drag

`HoldsPointer` is declared on the `Listener`, not asked for by a callback. The callbacks are `Action<PointerEvent>` and run on two targets. One of them, the browser, accepts a lock only during the press's user activation. A declaration lets each target take the hold at the moment that suits it.

The hold begins when the press becomes a drag, past `Touch.PressCancelSlop`, the travel every drag of the SDK starts at. A click on a value field still focuses it, and the browser's notice that the pointer is locked appears only for a real drag. The browser's activation from the press outlives that much travel.

The alternative was to hold at the down. Every click would then lock and unlock the browser's pointer and flash its notice.

### Position stays meaningful, and Delta is the motion

While held, `Position` is the hold's start plus the motion since, so it goes past the listener's box and past the screen, as the existing contract already says a followed press does ("A pointer followed past the listener's edge reads negative or past its size"). A listener written for an unheld drag works unchanged over a held one.

`Delta` is the difference of two consecutive positions of the same pointer, computed once per platform event, so the listener controller and the gesture arena read the same value. The browser's frozen `clientX` never reaches a listener or a recognizer.

### Escape cancels for the listeners

On every target, Escape ends the hold and the listeners hear `OnPointerCancel`. Blender restores a grabbed value on Escape, and `OnPointerCancel` already means "nothing it was doing lands".

The browser leaves the lock on Escape by itself, and the controller reads the lock's change. Photon's host reads Escape in `KeyDown` before any binding. The rest of the press (a `Pressable` inside, the arena) is left as the browser leaves it, so both targets agree.

### Each shell holds by its own mechanism

- **Windows** parks the hidden cursor at the window's centre and warps it back after each move. Each move away from the park is the travel, with the system's own acceleration kept, as Blender's GHOST does. The echo of the warp (a move at the park itself) is skipped. The press's capture already brings every move to the window wherever the cursor is.
- **macOS** detaches the cursor from the mouse (`CGAssociateMouseAndMouseCursorPosition`), hides it, and reads each event's own `deltaX`/`deltaY`.

The host only says when the pointer is held (`HoldsPointer`). Each shell reads it after delivering an event, as it reads `CursorAt`: the host has no callback into the shell, and a shell that holds nothing ignores it.

Each shell's arithmetic is a small class tested with a fake system:
- Windows: `PointerHold`;
- macOS: `MacPointerHold`.

The real Windows window is driven by a test that moves the system's cursor, run only where the host allows it (`EQ_DRIVE_THE_POINTER=1`).

## Risks

- **The browser can refuse a lock.** A frame without `allow-pointer-lock`, or a request within a second of the person leaving one, is refused. The drag then goes on unheld, and the refusal is swallowed: nothing an app writes changes.
- **A lock releases the pointer's capture on the web.** A `Draggable` inside a holding listener, which captures the pointer, would lose it. Holding is declared on purpose, over a surface that drags itself.
- **The macOS shell is proven on a Mac by its class's test and CI.** The real AppKit run waits for the Mac session.
