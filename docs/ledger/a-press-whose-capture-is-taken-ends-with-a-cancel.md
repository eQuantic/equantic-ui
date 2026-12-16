- **2026-12-15 · On Windows, a press ends whatever takes the mouse from it**: the window captures the mouse when the
  left button goes down, and handled `WM_CAPTURECHANGED` only for a held drag (#2399) and `WM_CANCELMODE` not at all,
  so any other press whose capture something else took (Alt+Tab, a system dialog, another window) heard no up and no
  cancel and stayed held until the next down ([#2428](https://github.com/eQuantic/equantic-ui/issues/2428)).
  Reproduced on the Windows runner with the real window first, then fixed: the shell tells the host a cancel, as the
  other shells do when their platform takes a touch away, and a release ends its press before the window gives the
  capture up itself, so its own `ReleaseCapture` never turns a release into a cancel. The held drag's own handler is
  folded into the same one, which ends its hold with the press. Proposed and archived through OpenSpec
  (`openspec/specs/raw-pointer`).
