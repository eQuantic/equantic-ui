# Proposal

Closes #2584, a Bug under #2498, found while #343's change was designed.

## Why

A type style's `Tracking` was drawn on the web and never on Photon. The web writes it as `letter-spacing`; on Photon only
`ApproximateTextMeasurer` read it, to measure, and at the unscaled size. CoreText, DirectWrite and Android's text
engine drew every role at the font's own spacing, so a role whose author states a tracking, Material 3's Label Large at
0.1 or Display Large at -0.25, came out with the wrong spacing on Photon and was measured with one it was not drawn with.

## What Changes

- **The length each shell hands its engine** is `TypeStyle.ScaledTracking`, which came with the type curve (#2780): the
  tracking in the same ratio to the size at the person's text size, which is the web's em, and unchanged for a style that
  grows linearly.
- **CoreText**: the tracking attribute, beside the font in the attributes every line of a block is built from, the
  truncated last one included. It joins no optional ligature, where the kern attribute leaves them joined.
- **DirectWrite**: the format carries the tracking, and every layout made from it takes `SetCharacterSpacing` through
  `IDWriteTextLayout1`, and the font features a run is shaped with by itself less the optional ligatures.
- **Android**: the paint takes `LetterSpacing` in ems, part of the paint's key. A tracked paint turns the optional
  ligatures off, which Android does by itself only past 0.03em, and is linear, without which Android 9 rounds the
  tracking to a whole pixel.
- **The approximate measurer** measures the scaled tracking the shells draw.
- **`TextRaster.PadRight`**: a raster was exactly as wide as the text's advance, and a negative tracking shortens the last
  one too, so the last letter lost its edge: a "k" in the default theme's Title, 20 at -0.2, lost 0.4 of a dp. Each shell
  now reads how far the ink of a text passes its right edge, holds it, and says how much of the raster it is, so a
  field's caret and a gradient's axis still go by the text's own width.

## Capabilities

### Modified Capabilities

- `typography`: a type style's tracking is drawn and measured on every target.
