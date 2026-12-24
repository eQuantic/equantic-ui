# Proposal

Closes #2430, a Bug under #2069. It finishes what #2342 did for a `Text`.

## Why

Photon rasterizes a curve into a coverage texture and draws it as a quad sampled `Nearest`, which is right while a texel
is one device pixel. Two things broke that for an `Icon`, a `Vector` and every shape of a `Drawing`:

- **A scale `Transform` around the box** changed the quad and not the raster, so rows of texels were repeated or left
  out. A scale within a percent of one is the worst to recognise: every edge that crosses a repeated row steps by a pixel,
  all on the same line, on a disc that is otherwise smooth.
- **A box of a fractional size**, with no transform at all: the raster was `ceil(size * scale)` texels wide and the quad
  `size * scale` pixels, so one row was left out.

A field's text under a scale had the first defect too, left by #2342 because the caret's arithmetic reads the raster's
width as the text's width in dp.

## Prior art

Flutter hands Skia or Impeller a path and a matrix, and the path is covered where the matrix puts it, at every frame. A
browser places an `<svg>` on whole device pixels, and applies a CSS transform to it exactly, a fraction of a pixel
included. Photon keeps its coverage textures, so an icon that stands still costs one raster, and takes from both the rule
of where a curve stands.

## What Changes

- With nothing but the device's scale around it, a curve's box stands on whole device pixels, as a fill does (#1344), and
  its raster has exactly those pixels.
- Under a scale, the raster is the whole pixels the box touches, with the curve in them where the transform puts it, each
  axis at its own scale. Nothing is moved to a whole pixel there, so a curve that grows does not jump.
- The curve is placed inside its raster through the glyph's viewBox, which every platform's rasterizer already fits to the
  raster it makes: `IIconRasterizer` does not change.
- The rasters kept are bounded by their bytes as well as their count, because a scale that animates asks for another
  raster at every frame.
- What a scale can cost is bounded: a shape of a drawing is rasterized where it is and no larger, no raster passes 4096
  pixels a side because of a scale, and a drawing whose shapes together pass the budget is drawn from its resting rasters.
- A field's text is measured at the device's scale, as before, and drawn from a raster made at the scale it is drawn at.
- **BREAKING** (experimental, `EQX0001`): `IconRasterCache.Get` leaves the public surface. It took a size in dp and a
  scale, which cannot say where a curve stands.

For a developer: nothing to write.

## Parts reached

- The native track: `EmitVisitor.Media.cs`, `EmitVisitor.Text.cs`, `IconRasterCache.cs`, and the two types that say where
  a curve is rasterized, `CurveRaster` and `CurvePixels`.

Not in it: a curve that is turned or skewed, which no pixel grid lines up with, is rasterized at the scale it is drawn at
and sampled as before.
