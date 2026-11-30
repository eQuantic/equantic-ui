# Proposal

Closes #2008, a Bug under #1587.

## Why

`PerfHarnessTests.AFrameAfterAPress_StaysUnderItsCeiling` read 34,849 bytes a frame on the merge queue's Linux runner, over its 34,816 ceiling, and took #2002 out of the queue for a test it does not touch. In October the pressed frame read 31,246. A bisection of main found two steps: #1211 (+1,344 bytes, a hit region's id and shape) and #1884 (+928). A frame allocated its thirteen region lists afresh, each sized like the last frame's, so a frame cost more each time a region grew, on a dashboard that draws no shape and takes no gesture. The measurement also read more on a slower runner, since it was taken while the JIT was still promoting what the frame runs.

## What Changes

- **A host that recycles its frames hands the frame before last to the next frame**, which empties that frame's region lists and fills them (`FrameRegions.Reuse`). The last frame is the one input reads until the next is drawn, so its lists are never touched. `PhotonRealizer.Realize` takes the discarded frame (`discarded`).
- **The pressed frame's guard reads a steady frame**: a warm-up long enough for the JIT's final tier, and the least of five batches. Its ceiling is 31 KiB, an eighth over the 28,312 bytes it now reads.

## Impact

- `eQuantic.UI.Native.Components`: `FrameRegions`, `PointerTargets`, `PhotonRealizer.Realize`, `PhotonHost`. The native track is experimental (`EQX0001`); `Realize` gains a parameter.
- `tests/eQuantic.UI.Native.Engine.Tests`: the guard, and the recycling tests.
- `openspec/specs/frame-passes`.
