# Tasks

## 1. Reproduced

- [x] 1.1 On the Windows runner, a press in the real window, then another window of the same thread takes the capture:
      on main the listener hears the down and nothing after it

## 2. The fix

- [x] 2.1 `WM_CAPTURECHANGED` and `WM_CANCELMODE` while the press holds the capture tell the host a cancel
- [x] 2.2 A release ends the press before the window gives the capture up itself

## 3. Held

- [x] 3.1 `WindowsPressCaptureTests`: a capture another window takes, and a mode the system cancels, each end the press
      with a cancel; a release in the window ends it with an up and no cancel
- [x] 3.2 `HeldPointerWindowTests`: a held drag whose mode the system cancels ends with one cancel, and the cursor
      shows again
