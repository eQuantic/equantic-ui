- **2026-12-30 · A color emoji is drawn in its own colours on Photon**: a text reached the engine as coverage alone, so `☀️` was a
  black disc and `😀` a filled circle, in the ink of the letters
  ([#1073](https://github.com/eQuantic/equantic-ui/issues/1073)). A raster now carries its colours beside its coverage, in small
  RGBA pages (`TextRaster.ColorPages`), and a text with none costs what it did. What is colour is told by the pixels: a shell draws
  the text in white and in black over nothing, what differs is the ink, and one rule (`ColorGlyphs`) serves Core Text, Android and
  DirectWrite, with no list of characters. The engine draws such a glyph at the ink's opacity and in none of its colour, and a
  gradient through its outline, as Chrome was measured to do and as Impeller's shader does. The first version drew a whole line
  through a colour bitmap, and a test of the letters' weight found them 15% lighter there than alone, so Core Text draws the
  letters and the emoji of a line apart. Seen on the iOS Simulator and on an Android emulator in both themes. Windows is held by a
  test that its CI runs, and there is no Linux shell to draw it. Proposed and archived through OpenSpec
  (`openspec/specs/color-glyphs`).
