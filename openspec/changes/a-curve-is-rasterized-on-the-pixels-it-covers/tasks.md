# Tasks

## 1. Measured on main

- [ ] 1.1 A disc against the ellipse it should be, pixel by pixel, on Reference and Metal, in ten cases

## 2. The fix

- [x] 2.1 `CurveRaster` says which device pixels a curve covers and where its box stands in them
- [x] 2.2 `Icon`, `Vector` and `Drawing` are rasterized there, through the glyph's viewBox
- [x] 2.3 The rasters kept are bounded by their bytes, the frame being drawn excepted
- [x] 2.4 A field's text is measured at the device's scale and drawn at the scale around it

## 3. Held

- [ ] 3.1 The ten cases pass on both backends, and fail with main's emitter
- [ ] 3.2 A field's text is the pixels of a text's, and its caret stands where it stands unscaled
- [x] 3.3 The cache drops older frames' rasters by their bytes, and never the current frame's
