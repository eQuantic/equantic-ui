## Context

`ITextMeasurer` puts the mark inside the measurement (#123): each platform truncates where it makes the line, and
`Measure` and `Rasterize` share one helper so the width measured and the glyphs drawn are one line. DirectWrite is the
last measurer that cuts without a mark.

## How Flutter solves it

`TextPainter` hands `ellipsis` and `maxLines` to the paragraph, and the shaper truncates the last line during layout,
so the width it reports includes the mark (`docs/FLUTTER-PARITY.md`, the `TextOverflow.ellipsis` row). The decision
#123 took from it is *truncate where the line is made*, which on DirectWrite is its trimming.

## Decisions

- **The last shown line is rebuilt and trimmed, not the wrapped block.** DirectWrite offers trimming for a block that
  overflows its height, and that was measured first: in a 160 box the wrap keeps "the quick brown fox", and trimming
  the block by its height sets the mark right after it (133.09), because the wrapped line already fits. That is the
  no-op #123 met on CoreText in another shape, and the contract's assertion cannot tell it from a truncation, since
  the mark alone makes the line wider than the wrap. Laid out again from where it starts to the end of its paragraph
  without wrapping (`DWRITE_WORD_WRAPPING_NO_WRAP`), with character trimming and the ellipsis sign, the line runs to
  148.24, as CoreText's rebuilt line does on the Mac.
- **DirectWrite's sign, not a character appended.** `CreateEllipsisTrimmingSign` makes the mark from the format, so it
  is set in the line's face and size, and DirectWrite places it and draws it with the layout; the width read back
  (`GetMetrics`) already holds it. Appending "…" to a string by hand, as Android's rasterizer must, would choose the
  cut point outside the shaper.
- **The flag follows what happened.** `Ellipsized` is the trimmed line's `isTrimmed`, so a line DirectWrite did not cut
  reports no cut, as CoreText reports what `CTLineCreateTruncatedLine` returned.
- **A hard break ends the line.** Laid out to the end of the CONTENT, a line that ends its paragraph would run the next
  paragraph into it. It is laid out to the end of its paragraph, where DirectWrite's own line metrics put the break
  (`newlineLength`), and so it fits and is not cut, as the stand-in measurer stops at a hard break without a mark.
- **Two layouts are drawn.** The lines above the cut come from a layout of the text they hold, as before, and the cut
  line from its own, drawn one line height below; the ink's overhang is the first layout's at the top and the cut
  line's at the bottom.

## Risks

- The trimmed width is read from `DWRITE_TEXT_METRICS.width`, which measured as the trimmed text and the sign (the
  sign's right edge sits inside the box by the overhang DirectWrite reports). The raster case reads the ink, so a
  disagreement between the two would fail there.
- In a box too narrow for one character and the mark, DirectWrite keeps one character and the mark past the box (15.00
  in a 10 box). The measurement reports what is drawn.
