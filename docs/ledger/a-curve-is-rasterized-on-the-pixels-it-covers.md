- **2026-12-24 · A curve is rasterized on the pixels it covers**: a Bug under #2069
  ([#2430](https://github.com/eQuantic/equantic-ui/issues/2430)), which finishes for `Icon`, `Vector`, `Drawing` and a
  field's text what #2342 did for a `Text`. Photon draws a curve from a coverage texture sampled `Nearest`, and the
  texture had the size of the box at the device's scale whatever was around it: under a scale `Transform` rows of texels
  were repeated or left out, so an app's disc scaled by one percent had every edge stepped on the same line, and a box of
  a fractional size lost a row with no transform at all. The raster is now the device pixels the curve covers, with the
  curve where the transform puts it, a fraction of a pixel included, and each axis at its own scale. It is placed there
  through the glyph's viewBox, so no platform's rasterizer changed. The rasters kept are bounded by their bytes, since a
  scale that animates asks for another at every frame. A shape of a drawing is rasterized where it is and no larger, and
  no raster passes 4096 pixels a side because of a scale (`openspec/specs/transformed-surfaces`). Drawing the two side by
  side on a Mac found that a field drew its words 1dp below a text's at every scale, because it left out the ink above the
  line box that Core Text's raster holds: both stand on the same line now.
