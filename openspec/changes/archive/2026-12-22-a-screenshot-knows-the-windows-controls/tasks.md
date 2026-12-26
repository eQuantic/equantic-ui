## 1. One answer for the insets

- [x] 1.1 `WindowInsets.Of(WindowChrome)` in the macOS shell and in the Windows shell, internal, holding the numbers `PhotonWindow` held; `PhotonWindow` and `RenderScreenshot` both ask it.
- [x] 1.2 `RenderScreenshot` hands the culture's controller the host's repaint, and says beside it what the window tells its host and a picture does not.
- [x] 1.3 `HeadlessScreenshotTests` runs each shell's own headless path and reads the PNG it wrote: the toolbar's first and last column under both chromes, the content's first row, and a culture applied on mount.
- [x] 1.4 Check on this Mac (2026-12-22): 5 of 5 pass, 3 Windows cases skipped. Over main's runner 3 of 5 fail (both insets and the culture). Four wrong fixes, each one failing: the safe area alone (1), the controls' corner alone (1), the insets of a unified window whatever the chrome (2), and the controls' corner given as the safe area (1).
- [x] 1.5 Check on Windows, on the GitHub runner (run 51169369473, 2026-12-22): 5 of 5 pass, 3 Mac cases skipped. Over main's runner 3 of 5 fail (both insets and the culture). A unified window's insets whatever the chrome fail 2, and the controls' corner given as the safe area fails 1.

## 2. What shows it

- [x] 2.1 The README's two pictures of the gallery, taken again with `scripts/capture-readme.sh desktop` and looked at: only the toolbar moves (x 23 to 712, y 9 to 35), the arrows by 74 and the centred title by 37.
- [x] 2.2 The ledger's entry, and the wiki's Upgrading in English and Portuguese: a picture a build compares moves.
- [x] 2.3 equantic.tech (`../equantic-web`, `src/` on its origin/main, bb30914) says nothing of a headless picture or of a window's chrome.
