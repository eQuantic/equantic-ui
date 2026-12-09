- **2026-12-09 · DirectWrite ends a cut line in a trailing ellipsis, inside the width it measures**: a Feature under
  #159 ([#170](https://github.com/eQuantic/equantic-ui/issues/170)). The last of four targets: a `Text` cut to its
  `MaxLines` on a Photon window on Windows ended where the wrap stopped, with no mark, while CoreText, Android and the
  web drew one, and `TruncationContractTests` carried DirectWrite as withholding. The last line a cut block shows is
  now laid out again from where it starts to the end of its paragraph, on one line, and DirectWrite's own trimming
  (`SetTrimming`, character granularity, with the ellipsis sign `CreateEllipsisTrimmingSign` makes in the line's
  face) cuts it at a character and puts the mark inside the box; `Measure` and `Rasterize` take that line from one
  helper, so the width measured and the glyphs drawn are one line. The first thing DirectWrite offered, trimming the
  wrapped block by its height, was measured and refused: it sets the mark after the last whole word (133.09 in a 160
  box, where the rebuilt line runs to 148.24), which the contract's assertions could not tell from a truncation, so a
  DirectWrite case now asks that the text before the mark runs past the wrap. A line that ends its paragraph is not
  cut and draws no mark, as the stand-in measurer stops at a hard break, and the paragraph after it is no longer
  drawn into it. The withholding case and the roster's flag are gone, and the raster case reads the ink on every
  rasterizer. Pixel goldens of truncated text on Windows move once. Proposed and archived through OpenSpec
  (`openspec/specs/text-measurement`).
