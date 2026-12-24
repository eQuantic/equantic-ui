# Tasks

## 1. Measured on main

- [ ] 1.1 A disc against the ellipse it should be, pixel by pixel, on Reference and Metal, in ten cases

## 2. The fix

- [x] 2.1 `CurveRaster` says which device pixels a curve covers and where its box stands in them
- [x] 2.2 `Icon`, `Vector` and `Drawing` are rasterized there, through the glyph's viewBox
- [x] 2.3 The rasters kept are bounded by their bytes, the frame being drawn excepted
- [x] 2.4 A field's text is measured at the device's scale and drawn at the scale around it
- [x] 2.5 A shape's raster is the part of the artwork it reaches, and a scale is bounded by a longest side and a budget
- [x] 2.6 Ink past the viewBox ends with the box, and a pulse keeps the centre the box has at rest
- [x] 2.7 A field's words rise by the ink above the line box, as a text's do

## 3. Held

- [ ] 3.1 The ten cases pass on both backends, and fail with main's emitter
- [ ] 3.2 A field's text is the pixels of a text's, and its caret stands where it stands unscaled
- [x] 3.3 The cache drops older frames' rasters by their bytes, and never the current frame's
- [x] 3.4 The bounds, the edge and the pulse each have a test, and a wrong version of each fails it
