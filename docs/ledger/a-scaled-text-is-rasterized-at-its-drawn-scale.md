- **2026-12-15 · On Photon, a text under a scale is as sharp as the text set at that size**: a text's raster was made at
  the device scale and sampled `Nearest`, so a scale around it magnified the texels, and a collapsing header's title at
  its expanded scale of 1.5 was drawn with stepped edges ([#2342](https://github.com/eQuantic/equantic-ui/issues/2342)).
  Measured against the same words set at the scaled size, the scaled ones differed by a mean of about 20 of 255 on Metal
  and on the Reference backend. A text and a rich text's runs are now rasterized at the scale they are drawn at, as Skia
  and the browser rasterize a glyph, snapped to a 32nd and capped at four times the device scale, and the two pictures
  are the same. An icon and a field's text under a scale are
  [#2430](https://github.com/eQuantic/equantic-ui/issues/2430). Proposed and archived through OpenSpec
  (`openspec/specs/transformed-surfaces`).
