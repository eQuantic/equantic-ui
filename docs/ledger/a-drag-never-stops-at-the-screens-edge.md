- **2026-12-15 · A drag never stops at the screen's edge**: a User Story under #1660, in the 3D epic #1624
  ([#1664](https://github.com/eQuantic/equantic-ui/issues/1664)). `Listener(child, holdsPointer: true)` holds a
  mouse press on it once the press travels past `Touch.PressCancelSlop`, until it ends: the cursor hides, the moves
  keep coming past the screen's edge, and the cursor shows again where the hold began. Every `PointerEvent` carries
  Flutter's `Delta`, and Escape, or the system taking the pointer away, ends the hold as a cancel for the listeners.
  The browser holds it through its pointer lock, read once per event for the listeners and the gesture arena. Windows
  parks the hidden cursor at the window's centre and warps it back after each move, and macOS detaches the cursor from
  the mouse. On a real Windows window driven by the system's mouse, a drag past the left edge of every screen reported
  its whole travel, and the cursor came back within 2 px of where the hold began. Without the hold, the same drag
  stopped at x = 0. The served runtime grew by 6 bytes.
