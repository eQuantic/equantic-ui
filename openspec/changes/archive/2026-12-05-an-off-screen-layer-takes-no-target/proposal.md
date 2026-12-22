# Proposal

Closes #2038, a Bug under #1587.

## Why

On Photon a group layer whose node is entirely off screen still rendered into a target the size of the surface, every
frame: a group opacity, a backdrop's and, since #1938, an opacity mask. Phase one of `RhiRenderer.Render` drew each
layer scope into a pooled target before compositing it, and nothing first asked whether anything of the scope reaches
the surface. A long scrolling page with masked decorations, such as the dashboard's `/azulejo`, or with translucent
groups below the fold, paid a target and a full pass for each of them on every frame. The CPU Reference allocated a
surface the size of the frame for each as well. Found by #1938's security review (question Q2).

## What Changes

- **A display list answers whether a layer reaches a surface** (`DisplayList.LayerMeetsSurface`). The answer is
  conservative and read from the commands as recorded: each command reaches its shape's device bounds under its
  transform, widened by its stroke's half, its shadow's blur and its edge's anti-aliasing (half a pixel at the transform's
  average scale, and one device pixel), and cut by its clip. A
  masked layer reaches no further than its own rect. A box that is not a number reaches everything.
- **Every renderer skips a layer that does not.** The GPU renderer's phase one takes no target for it nor for the
  layers inside it, and the encoder composites nothing of it. The Reference takes no surface for it. No pixel changes,
  since everything such a layer holds lands outside the surface.
- **A partly visible layer composites as before**, through the whole surface: a target cut to the visible part is not
  part of this change.

## Impact

- `eQuantic.UI.Native.Engine`: `DisplayList.LayerMeetsSurface` (new, experimental `EQX0001`), `RhiRenderer`.
- `eQuantic.UI.Native.Engine.Reference`: `ReferenceBackend`.
- `tests/eQuantic.UI.Native.Engine.Tests`: the target counts, the Reference's surfaces, and a golden scene of layers
  across and past the edge, which Metal and Vulkan match.
- `openspec/specs/frame-passes`.
