# Proposal

Closes #1664, a sub-issue of #1660 (navigation and gestures) in the 3D epic #1624. A view that orbits, or a value dragged sideways, keeps going when the cursor would hit the screen's edge. A drag that started near the edge no longer runs out of room.

## Why

A `Listener` follows a press wherever it goes, but the pointer itself stops at the edge of the screen. An orbit dragged to the left turns until the cursor reaches the edge and then stops, although the person is still moving the mouse. Blender grabs the cursor for that ("continuous grab"), the browser offers pointer lock, and every desktop system has its own call. An eQuantic.UI app had none of them, and reaching for them meant JavaScript on the web and Win32 or AppKit on Photon.

## What Changes

- **`Listener.HoldsPointer`.** A mouse press that went down on a listener that holds the pointer holds it as soon as the press becomes a drag (past `Touch.PressCancelSlop`) until its end:
  - the cursor hides;
  - the moves keep coming past the screen's edge;
  - when the hold ends, the cursor shows again where it began.

  A finger and a pen move where they touch, and are never held.
- **`PointerEvent.Delta`**, Flutter's `delta`: how far the pointer moved since the pointer's previous move or hover, in dp. It is zero on a down, an up, a cancel and a scroll. While the pointer is held, `Position` is where it would be had the screen no edge: where the hold began, plus every `Delta` since.
- **Escape**, or the system taking the pointer away (the window losing it, the browser leaving its lock), ends the hold, and the listeners that followed the press hear `OnPointerCancel` and nothing more of it. Nothing they were doing lands, as Blender's Escape restores what a grab changed.
- **Where it is realized:**
  - **The web:** the pointer controller asks the browser for the pointer's lock on the listener's element. A browser that refuses (a frame not allowed to lock, a request right after the person left a lock) leaves the drag unheld, and `Delta` still comes.
  - **Photon:** the host says when the pointer is held (`PhotonHost.HoldsPointer`), and each desktop shell holds it with its own calls:
    - **Windows:** the cursor hides and waits at the window's centre, warped back after every move. Each move away from there is the pointer's travel.
    - **macOS:** the cursor is detached from the mouse and hidden, and each event's own delta is the travel.
  - **Phones:** iOS and Android have no cursor and ignore the hold.

## Capabilities

### Modified Capabilities

- `raw-pointer`: a listener holds the pointer for a drag, and every pointer event carries its delta.

## Impact

- **Public surface:**
  - `eQuantic.UI.Primitives`: `Listener.HoldsPointer` is new. `PointerEvent` gains `Delta` after `Position`, so its constructor and `Deconstruct` change.
  - `eQuantic.UI.Components`: the `UI.Listener` factory gains `holdsPointer`.
  - `eQuantic.UI.Native.Components`: `PhotonHost.HoldsPointer` is new.
  - Nothing outside C# moves.
- **Break:** `new PointerEvent(phase, position, kind, buttons, modifiers, pointer, scrollDelta, timeMs)` becomes `new PointerEvent(phase, position, delta, kind, buttons, modifiers, pointer, scrollDelta, timeMs)`. An app that builds one, in a test of its own recognizer, passes `Point.Zero` for the delta. A positional pattern over the record gains the element too.
- **Parts reached:**
  - the vocabulary;
  - the runtime's pointer controller, gesture arena and value types, with the listener's lowering on both sides of the web realizer;
  - Photon's host, its Windows and macOS shells, and the runtime's served bytes.
- **Principles:** the vocabulary speaks no target's language. "Hold" is the SDK's own word, never the browser's "pointer lock", and `Delta` is Flutter's name. Each target reaches the same behaviour through its own mechanism.
