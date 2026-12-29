- **2026-12-28 · A unified Windows window's buttons are drawn where they answer**: under `WindowChrome.Unified` the shell
  draws minimize, maximize and close itself, after the page's frame has taken the screen's scale off, so at 150% they stood
  in the middle of the window, small, and answered to nothing, while the places that answered showed nothing. The machines
  that run the tests are at 100%, where a dp is a pixel. It was found by reading the screen's pixels for #3261. One class
  holds the buttons' places now, for the drawing and the hit test alike, and a test compares the two pixel by pixel at three
  scales ([#3262](https://github.com/eQuantic/equantic-ui/issues/3262)). Proposed and archived through OpenSpec
  (`openspec/specs/window-chrome`).
