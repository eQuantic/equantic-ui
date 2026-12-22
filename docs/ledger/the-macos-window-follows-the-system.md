- **2026-12-21 · The macOS window follows the system's appearance, contrast and Reduce Motion while it runs**:
  it read light or dark, Increase Contrast and Reduce Motion once, when it opened, where the other three
  Photon shells had followed them since #499. It now reads them again when AppKit tells its content view that
  the effective appearance changed, and when the workspace posts that its accessibility display options
  changed, on the workspace's own notification center, and a `SystemSettingsFollower` lays the change over the
  host, keeping a mode the app fixed. `PhotonWindow.Run` takes `ThemeMode? mode` with no default, null
  following the system, as on Windows. The text size was settled with its evidence: macOS has the setting and
  applies it to the apps System Settings lists, and gives any other app no public read of it, so the shell
  states 1; with the slider at its largest, the public Body text style still answered 13 points. Checked at
  System Settings on macOS 27.3: each switch wrote its line, and the text size wrote none
  ([#1382](https://github.com/eQuantic/equantic-ui/issues/1382), slice 3 of
  [#2450](https://github.com/eQuantic/equantic-ui/issues/2450)). Proposed through OpenSpec
  (`openspec/specs/system-settings`).
