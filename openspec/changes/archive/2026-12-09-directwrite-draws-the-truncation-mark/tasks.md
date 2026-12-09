## 1. The Windows text service

- [x] 1.1 `DWrite`: `SetTrimming` (IDWriteTextFormat slot 9, which a layout inherits), `CreateEllipsisTrimmingSign`
  (IDWriteFactory slot 20), `DWRITE_TRIMMING`, the inline object's metrics and the no-wrap and character constants.
- [x] 1.2 `DirectWriteTextService.CutLine`: the last shown line laid out again to the end of its paragraph without
  wrapping, trimmed at a character with the format's ellipsis sign; `Measure` reads its width and `isTrimmed`, and
  `Rasterize` draws it one line height below the layout of the lines above it. The sign is made once per format and
  released with it.
- [x] 1.3 Check: measured on this Windows box before the code was written. The wrapped block trimmed by its height put
  the mark after the last whole word (133.09 in a 160 box), the rebuilt line ran to 148.24, two heads with different
  tails cut to one width, and a short line was not trimmed.

## 2. The contract

- [x] 2.1 `TruncationContractTests`: DirectWrite in the contract theories; the withholding case and the roster's flag
  gone; the raster case over every rasterizer the machine hosts, reading the ink; `ACutLine_RunsToTheCharacter_OnDirectWrite`
  and `ALineThatEndsItsParagraph_IsNotCut_OnDirectWrite`.
- [x] 2.2 Check: on Windows every case passes; with main's service four fail (the raster, the hard break, the
  character and the box), and with the height-trimmed block the character case fails, measuring the text before the
  mark exactly as wide as the wrap.

## 3. Records

- [x] 3.1 `docs/FLUTTER-PARITY.md`'s `TextOverflow.ellipsis` row reads SAME; `docs/ARCHITECTURE-AUDIT.md`'s roster row,
  its narrative and step 7; the ledger entry. No wiki page describes the gap, so none changes.
- [x] 3.2 Check: the Native.Engine suite on Windows, the docs guards, `check-openspec.sh`.
