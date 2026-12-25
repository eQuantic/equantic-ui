- **2026-12-22 · A picture drawn with no window has the window's layout**: `--Eq:Photon:ScreenshotPath`
  drew a toolbar that is the title bar from the window's edge, where the real window has its controls,
  because the window told its host the safe area and the controls' corner and the headless path told
  neither, on both desktop shells. The README's picture of the gallery showed it. Each shell now answers
  both insets in one function that its window and its picture call, and a culture the app applies as it
  starts is in the picture too. The tests run each shell's own path and read the PNG it wrote
  ([#2733](https://github.com/eQuantic/equantic-ui/issues/2733)). Proposed and archived through OpenSpec
  (`openspec/specs/headless-screenshots`).
