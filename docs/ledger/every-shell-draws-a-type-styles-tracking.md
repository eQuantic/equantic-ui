- **2026-12-21 · Every Photon shell draws a type style's tracking**: a Bug under #2498
  ([#2584](https://github.com/eQuantic/equantic-ui/issues/2584)). A type style's `Tracking` was drawn on the web as
  `letter-spacing` and never on Photon: only the approximate measurer read it, at the unscaled size, and CoreText,
  DirectWrite and Android drew every role at the font's own spacing, Material 3's tracked roles included.
  `TypeStyle.ScaledTracking` gives the tracking in the web's em ratio at a type scale, and each shell hands it to its
  engine: CoreText's tracking attribute, DirectWrite's character spacing through `IDWriteTextLayout1`, Android's paint
  letter spacing in ems. A tracked run joins no optional ligature, as CSS asks of `letter-spacing`, however small its
  tracking. CoreText's tracking attribute splits them by itself, where its kern attribute left "office" joined.
  DirectWrite never splits them, and Android only past 0.03em, so both are told to. Android 9 also rounds the tracking
  to a whole pixel, so Body Medium's 0.25 measured as none, and a tracked paint is linear. A list of features replaces
  the ones DirectWrite shapes a run with, so its list names the kerning and the contextual alternates too: with the
  ligatures alone, "AVAVAV" lost its kerning. A negative tracking shortens the last letter's room too, and a raster as
  wide as the text cut its edge, so a raster now holds the ink past the text and says how much
  (`TextRaster.PadRight`), which no caret, candidate window or gradient reads as the text's own width. `ATypeStylesTrackingIsDrawnTests` measures the tracking, the ligature, the kerning, the
  alternates and the last letter's ink, on CoreText on a Mac and on DirectWrite on the Windows runner, where each part
  of the fix taken away fails the case that names it. Proposed and archived through OpenSpec
  (`openspec/specs/typography`).
