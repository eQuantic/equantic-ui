# Proposal

Closes #2342, a Bug under #2069. A collapsing header's expanded title (#2426) shows it at rest.

## Why

Photon rasterizes a text into a coverage texture at the device scale and draws it as a quad sampled `Nearest`, which
`RhiFilter`'s documentation says is right while "texels map 1:1". A scale `Transform` around the text grows the quad,
so the texels were magnified: a title scaled 1.5, as `FlexibleSpaceBar`'s `expandedTitleScale` scales the field guide's
title at rest, was drawn with stepped edges beside the page's own heading of the same family. Skia rasterizes a glyph at
the scale it is drawn at, and the browser does the same.

Measured on main: "Field guide" in Georgia, 20dp scaled 1.5, against the same words set at 30dp, at a device scale of 2,
both cropped to their ink. The scaled words differ from the set ones by a mean of 20.5 of 255 on Metal and 20.8 on the
Reference backend, with half again as many partly covered pixels (2,381 and 2,344 against 1,507): the magnified edges.

## What Changes

- A `Text` and each run of a rich text are rasterized at the scale they are drawn at, the device scale times every scale
  the transforms around them add (`DisplayListBuilder.CurrentTransform`), and drawn at their size in dp, so a texel stays
  one device pixel. With no scale around a text, the common case, the raster is the one it always was.
- The scale is snapped to a 32nd, so a text whose scale animates is rasterized once per step, and it stops growing at
  four times the device scale.

For a developer: nothing to write. A text under a scale is as sharp as the same text set at that size.

A field's text and an icon under a scale stay at the device scale here: the field's caret arithmetic reads its raster's
width as the text's width, and both are #2430.

## Parts reached

- The native track: `EmitVisitor.Text.cs`. No public or developer surface moves.
