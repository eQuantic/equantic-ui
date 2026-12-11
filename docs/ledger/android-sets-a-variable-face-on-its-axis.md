- **2026-12-11 · Android sets a shipped variable face at the weight on its axis**: the paint now carries the
  file's `wght` variation, clamped to the file's range, and the typeface is asked for its own weight so minikin
  lays no fake bold over the instance. Measured on an Android 15 emulator against the table the Mac and Windows are
  held to: every weight measured 1.000 em before, and 0.5, 0.835, 1, 1.1, 1.3 and 1.5 em after, at 170 dp. With
  this, every shell and the web set the axis ([#1061](https://github.com/eQuantic/equantic-ui/issues/1061)).
  Proposed and archived through OpenSpec (`openspec/specs/font-faces`).
