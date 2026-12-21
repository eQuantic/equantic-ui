# Design

## Prior art

- **Flutter (Impeller)** draws each entity with a vertex buffer of the geometry it covers, so a pixel outside the shape
  is never shaded; a clip is a scissor when it is an axis-aligned rectangle (`ClipContents`, the entity's coverage).
  Its answer weighs most: the work follows the coverage of the command, not the target.
- **Skia (Ganesh and Graphite)** bounds every draw by its device bounds and sets the scissor from them
  (`GrAppliedClip`, `DrawOp::bounds`), and drops a draw whose bounds miss the target.
- **Blazor** has no renderer of its own, and **.NET MAUI** hands drawing to each platform's compositor: neither has
  the question.

What it costs those engines is a geometry per draw. Photon's engine chose the other end on purpose (D4 of the GPU
plan): one fullscreen triangle per draw and an analytic signed-distance shader, so a command has no geometry to
bound. The bound is therefore a scissor, the cheapest way to give a fullscreen triangle the coverage Impeller's
geometry gives its entity. What this design does differently is that it needs no new computation: `DisplayList` already
reads each command's reach for its layers (#2038), and that read has been checked against both renderers.

## Decisions

### D1. The reach is the one `DisplayList` already computes

`DisplayList.Reach` widens a command's shape under its transform by its stroke's half, its shadow's blur and its edge's
anti-aliasing, and cuts it by its clip. It was written to say whether a layer can touch the surface at all, so it is
conservative by construction and was measured against the Reference backend and the GPU. A second reading would be a
second place for the rule to be wrong. `ScissorOf` rounds it outward to whole pixels and cuts it to the surface.

### D2. The scissor is a parameter of `Draw`, not a state

A `SetScissor` beside `Draw` would let a backend, or a new call site, draw with whatever the last command left. With
the rectangle a parameter, a draw without its bound cannot be written: the old signature goes, as the preview rule says,
and every call site had to say what its draw reaches. A layer's composite, a blur level and a backdrop's composite pass
what they read (the whole layer or target, or the glass region's rect).

### D3. What is not drawn, and what stays whole

A command whose reach holds no pixel of the surface is not drawn: its draw would change nothing, and Metal refuses a
scissor of no area. A reach that is not a number (a NaN edge from a transform or a clip) is the whole surface, as
`LayerMeetsSurface` reads it, so a command nothing bounds is never cut by a guess.

### D4. A layer's composite stays whole

The composite of a group-opacity layer reads the whole layer target. Bounding it by the union of what its scope drew
is a second slice of the same idea (it needs the union to be as conservative as the parts), and no scene measured
needs it: the cost this change removes is the one per small command.

### D5. Backends set it only when it moves

Both APIs keep the scissor as state of the pass. A command list remembers the last rectangle and sets it when the next
one differs, so a run of draws of one rectangle costs nothing extra.

## Proof

- `ADrawShadesOnlyWhatItCanReachTests` records what the renderer hands a device. A fake cannot show that the bound is
  right, so a theory renders each of fifteen kinds of command on the Reference backend and asserts that every pixel it
  changes lies inside the scissor the renderer drew the command in.
- The goldens are the proof that the bound moves no pixel: the Metal and Vulkan scenes are hashed before and after.
  Vulkan runs through MoltenVK on a Mac; CI runs no Vulkan, so this arm is proved on a developer machine only.
