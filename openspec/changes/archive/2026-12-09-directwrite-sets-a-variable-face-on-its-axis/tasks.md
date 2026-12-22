## 1. DirectWrite

- [x] 1.1 `DWrite`: `IDWriteTextFormat3` (QueryInterface, `SetFontAxisValues` at slot 38), `DWRITE_FONT_AXIS_VALUE`
  and the `wght` tag.
- [x] 1.2 `DirectWriteTextService.FormatFor` sets the axis of a variable file's format at the weight, clamped to the
  file's range.
- [x] 1.3 Check: `FontWeightWindowsTests.AVariableFile_IsSetAtTheWeightOnItsAxis`, on Windows 11. Without the axis
  five of six weights fail; asking DirectWrite for the file's instance instead of the weight changes no width and no
  coverage, so the format is asked for the weight as it was.

## 2. Records

- [x] 2.1 The ledger entry; the wiki's DesignSystem page in five languages; #1061 keeps its Android half.
- [x] 2.2 Check: the font suites, the docs guards, `check-openspec.sh`.
