# A frame moves by its own step

Closes #2861 and #2862, both sub-issues of #2736.

## Why

Both were found while reviewing #2674, are older than it, and are about the time and the place a frame is drawn from.

- **On Photon the first scroll after a pause jumps.** `ScrollClock` measured the first frame of a glide from the last frame that glided. A window at rest draws no frame, so the whole pause was one step of the glide: after 300 ms the list was where the wheel sent it on the very next frame.
- **In the browser C# code was handed doubles where it says `float`.** The runtime rounds what the browser measures at the seams where it enters C#. A frame's delta, a motion sample and the pointer's place over the code, the sheet and the table entered as they were measured, and `FloatSeamsTests`, which derives the seams, did not reach an object the runtime writes for itself.

## What Changes

- **A glide starts from its own first frame**, as a table's scroll already does and as Flutter's ticker counts. A pause of any length before it changes nothing in how it moves.
- **What the browser measures reaches C# as a single at every seam**: `IFrameTicker.OnFrame`, `IMotionSensor.Subscribe`, and what the code, the sheet and the table are told of a pointer, a window and a box to reveal.
- **`FloatSeamsTests` derives the seams from the vocabulary's interfaces too**: what an interface hands whoever subscribes, and what a model the runtime drives is told.

An app writes nothing. The public surface and the developer surface do not move. The change follows `docs/PRINCIPLES.md` on one answer for both targets and on instruments that fail.

## Capabilities

### Modified Capabilities

- `scrolling`: a glide begins at the frame it starts on.
- `transpiler-vocabulary-values`: a value the browser measures reaches C# as .NET would hold it.

## Impact

- `src/eQuantic.UI.Native.Framework` (`ScrollClock`)
- `src/eQuantic.UI.Runtime` (`dom/point-in.ts`, the frame ticker, the motion sensor, the code and sheet surfaces, the table's viewports)
- `tests/eQuantic.UI.Web.Tests` (`FloatSeamsTests`), `tests/eQuantic.UI.Native.Engine.Tests` (`SmoothScrollTests`)
