## ADDED Requirements

### Requirement: A text drawn under a scale is as sharp as the text set at that size

On Photon, a `Text` and the runs of a rich text drawn under a scale `Transform` SHALL be rasterized at the scale they
are drawn at, the device scale times every scale the transforms around them add, and drawn at their size in dp, so that
a texel of the raster maps to one device pixel, as Skia and the browser rasterize a glyph at the scale it is drawn at.
With no scale around a text, its raster SHALL be the one made at the device scale. The scale MAY be snapped to a step
and capped, so that a text whose scale animates is not rasterized at every frame and a zoom does not grow a texture
without bound.

#### Scenario: A title scaled 1.5

- **WHEN** words set at 20dp are drawn under a 1.5 scale, and the same words are set at 30dp, at a device scale of 2,
  on the Reference backend and on Metal
- **THEN** the two pictures cover the same pixels alike, where a raster made at the device scale and magnified differs by
  a mean of about 20 of 255 and repeats its edge pixels
