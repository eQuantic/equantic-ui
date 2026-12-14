# Proposal

Closes #2174, a Bug found by the review of #2165.

## Why

`Text("short\nsecond", maxLines: 1)` in a Photon window on the Mac drew "shortsec…" on its one line, where the web,
Android and, since #2165, Windows draw "short". `CoreTextService.LineAt` rebuilds the last line a cut block shows so that
CoreText, which marks only a line that overflows, can truncate it. It rebuilt that line from where it starts to the end
of the CONTENT, so a line that ends its paragraph at a hard break ran the next paragraph into it.

## What Changes

- `LineAt` leaves a line that ends at a hard break as the frame laid it out, with no mark: the rest of its paragraph fit.
- A line cut inside its paragraph is rebuilt to the end of that paragraph, never past a hard break, as DirectWrite's
  `CutLine` does.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `text-measurement`: CoreText stops a cut line at its paragraph's end, as DirectWrite does.

## Impact

- `src/eQuantic.UI.Native.Shell.Apple/CoreTextService.cs`
- `tests/eQuantic.UI.Native.Engine.Tests/TruncationContractTests.cs`, run on macOS
