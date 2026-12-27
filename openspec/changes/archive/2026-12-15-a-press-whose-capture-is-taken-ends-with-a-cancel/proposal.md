# Proposal

Closes #2428, a Bug under #2069, found while fixing #2427.

## Why

The Windows shell captures the mouse when the left button goes down (`SetCapture`), so a drag that leaves the window
still reports its moves and its release, and gives the capture up when the button is released. It handled neither
`WM_CAPTURECHANGED` nor `WM_CANCELMODE`. When something else takes the capture while the button is held (Alt+Tab, a
system dialog, another window's `SetCapture`), the release goes to that window, and the host heard neither an up nor a
cancel: the press stayed held, with its pressed fill, its drag and the listeners following it, until the next down.

Win32 tells the window that loses the capture with `WM_CAPTURECHANGED`, and sends `WM_CANCELMODE` when the system cancels
a mode such as a capture. The Mac has the same guarantee from AppKit's tracking loop, and the iOS and Android shells
hand the host the platform's own touch cancel.

## What Changes

- On `WM_CAPTURECHANGED` or `WM_CANCELMODE` while the left button's press holds the capture, the Windows shell tells the
  host `PointerCancel`, as the other shells do when their platform takes a touch away.
- A release ends its press before the shell gives the capture up itself, so the `WM_CAPTURECHANGED` its own
  `ReleaseCapture` sends never turns a release into a cancel.

For a developer: nothing to write. A press on Windows ends, with an up or a cancel, whatever takes the mouse from it.

## Parts reached

- The Windows shell: `PhotonWindow.cs` and one constant in `Win32.cs`, `WM_CANCELMODE`. No public or developer surface
  moves. #2399, merged while this was open, handled `WM_CAPTURECHANGED` for a held drag only, with a flag of its own
  around the release; the two are one handler, and a held drag that loses the capture is a press like any other.

## Principles

- PROVING: the cases run the real window and its window procedure on the Windows runner, and fail on main.
