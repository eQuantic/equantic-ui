## Why

Part of #1061, its Windows half, a Feature under the face work of #1055. A face a theme ships can be a variable font,
whose `wght` axis sets every weight between its ends. The web sets each weight from the axis, and the Apple shell
does since #1101. DirectWrite set every weight of a shipped variable file at its default instance, so a SemiBold
heading in such a face drew at 400 on Windows and at 600 on the web.

## What Changes

- **DirectWrite sets a variable file on its weight axis.** When the file `ShippedFaces.FileFor` chooses covers a
  range of weights, the text format's `wght` axis (`IDWriteTextFormat3::SetFontAxisValues`) is set at the weight asked,
  clamped to the range the family's catalog gives the file. Where the system predates the interface (Windows 10 before
  1809), the file's own instance is drawn, as before.
- The Windows tests hold DirectWrite to the Mac's table of widths along the axis, now one `TheoryData` both read.

Android's half stays open on #1061.

For a developer nothing is written. Parts reached: the Windows shell's text service and its DirectWrite interop. The
public and developer surfaces do not move.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `font-faces`: on Windows a variable face is set at the weight asked, on its axis.

## Impact

- `src/eQuantic.UI.Native.Shell.Windows/Graphics`: `DirectWriteTextService`, `DWrite`.
- `tests/eQuantic.UI.Native.Engine.Tests`: `FontWeightWindowsTests`, `FontWeightPhotonTests`.
- The wiki's DesignSystem page, in five languages.
