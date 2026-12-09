## Why

Closes #170, a Feature under the epic #159 (hosts and realizers hold what Flutter splits). `ITextMeasurer.Measure`
promises a cut line "with a trailing ellipsis", inside the width it reports. CoreText (#123, #136), Android and the
web keep that promise; DirectWrite cuts at the wrap and draws nothing, and `TruncationContractTests` carries it as
withholding, with a case that fails the day it trims. So a `Text` with `MaxLines` in a Photon window on Windows ends
mid-sentence with no mark, where the same tree on the Mac, on a phone and in a browser ends in "…".

## What Changes

- **A cut line on Windows ends in a trailing ellipsis.** The last line a cut block shows is laid out again from where
  it starts to the end of its paragraph, on one line, and DirectWrite's own trimming cuts it at a character and puts
  its ellipsis sign, set in the line's face, inside the box. `Measure` reports that line's width, `Ellipsized` says
  whether DirectWrite trimmed it, and `Rasterize` draws that same line under the lines above it.
- **A line that ends its paragraph is not cut**, as the stand-in measurer stops at a hard break: no mark, and the
  paragraph after it is no longer drawn into it.
- **The contract has no withholder.** DirectWrite joins the contract theories; the withholding case and the roster's
  flag go, the raster case asks every rasterizer the machine hosts and reads its ink, and a DirectWrite case asks that
  the text before the mark runs past the wrap.

For a developer nothing is written: the same `Text(…, maxLines: 1)` now ends in "…" on Windows. Pixel goldens of
truncated text taken on Windows move once.

Parts reached: the Windows shell's text service (`DirectWriteTextService`) and its DirectWrite interop. The public
surface does not move (`DirectWriteTextService`'s members are unchanged and the interop is internal), and the
developer surface does not move.

Principles followed: the structural fix over the patch (the line is cut where it is made, by the platform's own
trimming, as #123 decided for CoreText), and an instrument that fails (the withholding case failed on the day it
closed, and the new case fails on the plausible wrong fix).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `text-measurement`: a cut line ends in a trailing mark inside the width measured, on every platform measurer, and
  DirectWrite's cut runs to the character.

## Impact

- `src/eQuantic.UI.Native.Shell.Windows/Graphics`: `DirectWriteTextService` and `DWrite` (`SetTrimming`,
  `CreateEllipsisTrimmingSign`, the inline object's metrics).
- `tests/eQuantic.UI.Native.Engine.Tests/TruncationContractTests.cs`.
- `docs/FLUTTER-PARITY.md` (the `TextOverflow.ellipsis` row reads SAME) and `docs/ARCHITECTURE-AUDIT.md` (step 7 done).
