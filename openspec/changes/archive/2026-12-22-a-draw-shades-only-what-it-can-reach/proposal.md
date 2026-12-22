# Proposal

Closes #2608, a bug under #2498. It blocks #2482 (a shadow as its author states it) and #712 (a border's line and
sides), both in milestone 1.0.0.

## Why

On Metal and on Vulkan every draw command of a Photon frame is a fullscreen triangle, and nothing bounds it: a
command shades the whole surface whatever it paints. A frame's cost grows with the number of commands times the
window's pixels, not with what is drawn. Measured on an Apple M4 Pro while #2482 and #712 were designed, 1,000 fills
of a 4 by 4 square took 3.75 ms on a 640 by 400 surface and 62.8 ms on a 2560 by 1600 one, and 480 controls took
16.7 ms a frame with no shadow and 79 ms with three shadow layers each. The Reference backend, which bounds its loop,
took 8.3 ms for the thousand fills at the larger size.

An author's shadow list is not affordable on Photon until this lands, and every screen with many small commands
(a table, a form, text) gains from it.

## What Changes

- **Each draw of the shared renderer carries the pixels its command can reach**, and both GPU command lists draw it
  inside that rectangle as a scissor. The rectangle is what `DisplayList` already computes for its layers (the
  command's shape under its transform, widened by its stroke, its shadow's blur and its edge's anti-aliasing, and cut
  by its clip), rounded outward to whole pixels and cut to the surface.
- **A command that reaches no pixel of the surface is not drawn**, and one that reaches all of it stays whole.
- **`IRhiCommandList.Draw` takes the scissor** (`RhiScissor`) beside the uniforms. The old signature goes: a
  backend that draws without one is a defect this change exists to remove, so none keeps a way to.
- **The Reference backend is unchanged**, and no pixel of a golden moves.
- **Nothing an app writes changes.** The developer surface does not move.

## Capabilities

### Modified Capabilities

- `frame-passes`: how the shared renderer draws a frame on the GPU backends gains the bound on every draw.

## Impact

- `eQuantic.UI.Native.Engine`: `RhiScissor` arrives and `IRhiCommandList.Draw` widens (experimental surface,
  `[EQX0001]`), `DisplayList` gains the internal read of a command's reach as a scissor, `RhiRenderer` passes it.
- `eQuantic.UI.Native.Engine.Metal` and `.Vulkan`: their command lists set the scissor before each draw.
- Tests: `ADrawShadesOnlyWhatItCanReachTests` (what the renderer asks of a device) and the goldens, run on both GPU
  backends.
- Principles followed: the engine is measured against the Reference backend's contract (the pixels are the same on
  every backend); an instrument that fails (a test that reads each recorded draw's scissor) beside the fix.
