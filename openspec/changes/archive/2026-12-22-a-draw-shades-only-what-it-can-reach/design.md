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
  right, so a theory renders each of sixteen kinds of command on the Reference backend and asserts that every pixel it
  changes lies inside the scissor the renderer drew the command in.
- `AGpuPassDrawsInsideItsScissorTests` draws the whole target in one real pass of Metal and one of Vulkan, each draw with
  a scissor of its own, and asserts that nothing lands outside it. The bound moves no pixel of a frame, so a backend that
  ignored it would pass every golden and every parity test and cost the whole surface again.
- The goldens are the proof that the bound moves no pixel: the Metal and Vulkan scenes are hashed before and after.
  Vulkan runs through MoltenVK on a Mac; CI runs no Vulkan, so this arm is proved on a developer machine only.

## Measured

On an Apple M4 Pro, .NET SDK 10.0.301, Release builds of the engine before this change (a worktree of the `main` it was cut
from) and after it, from the program of #2482's measurement cut down to its two scenes of cost (a thousand fills of a 4 by
4 square, and 480 controls and 24 cards at 2560 by 1600 and scale 2). Vulkan is MoltenVK, which translates to Metal. Each
side was run in three rounds, before and after one after the other, holding the build lock; the machine's load average was
17 (1 minute) at the first round and 8 at the last. The medians of the three rounds' medians, and the lowest and highest
median in square brackets, in milliseconds a frame:

| Scene | Metal before | Metal after | Vulkan before | Vulkan after |
|---|---|---|---|---|
| 1000 fills, 640 by 400 | 3.74 [3.73-5.35] | 1.15 [1.15-1.18] | 3.86 [3.69-5.80] | 1.04 [1.01-1.04] |
| 1000 fills, 1280 by 800 | 12.53 [12.51-13.09] | 1.21 [1.15-1.24] | 13.06 [12.69-13.76] | 1.05 [1.04-1.05] |
| 1000 fills, 2560 by 1600 | 48.80 [48.52-54.31] | 1.28 [1.27-1.29] | 54.62 [51.94-58.47] | 1.14 [1.10-1.15] |
| 1000 fills, 5120 by 3200 | 209.36 [207.41-215.57] | 1.41 [1.39-1.42] | 215.29 [206.21-227.48] | 1.43 [1.40-1.43] |
| 480 controls, no shadow | 12.03 [12.01-12.03] | 0.67 [0.66-0.67] | 12.00 [11.98-12.01] | 0.41 [0.41-0.43] |
| 480 controls, 3 shadow layers | 46.84 [46.83-46.85] | 2.08 [2.07-2.08] | 47.06 [46.69-49.58] | 1.18 [1.17-1.25] |
| 24 cards, no shadow | 0.73 [0.72-0.75] | 0.49 [0.49-0.50] | 0.78 [0.77-0.79] | 0.39 [0.37-0.39] |
| 24 cards, 3 shadow layers | 2.45 [2.45-2.46] | 0.66 [0.65-0.66] | 2.48 [2.46-2.62] | 0.94 [0.69-1.04] |

The fills now cost about the same at 640 by 400 and at 5120 by 3200 (1.15 and 1.41 ms on Metal), where they cost 56 times
as much before. The Reference backend, whose code this change does not touch, took 5.2 to 5.4 ms at 640 by 400 and 8.7 to
9.2 at 2560 by 1600 on both sides: the spread of the instrument. The surface the issue measured (3.75 ms at 640 by 400)
is the one that reads the same here.

The pixels are the same: every scene of the table, on the Reference, Metal and Vulkan, was read back and hashed (SHA-256 of
the RGBA bytes) in each of the three rounds, before and after, and the 24 scene and backend pairs have one hash each, never
two. The 29 golden scenes of `GoldenScenes` on Metal and on Vulkan were hashed the same way before the change and after it,
and none of the 58 hashes moves. CI runs no Vulkan, not even on its runner, so the Vulkan half of that proof, and the
Metal half, which CI's macOS jobs run only in the queue, were run on this Mac (Vulkan through MoltenVK, the development
driver) and are not covered by a pull request's own run.

## The proof that a test fails without the bound

`ADrawShadesOnlyWhatItCanReachTests` was run three ways. With the bound (the tree): 22 of 22 pass. With the scissor taken
away (`ScissorOf` answering the whole surface): 20 of 22 fail, the fifteen cases of the theory (each asserts the scissor is
smaller than the surface) and the five that read a small fill, a thousand fills, a shadow, a layer and a command below the
surface. With the most plausible wrong bound, the shape without its shadow's blur (the shadow's `beyond` of `Reach` set
to 0): exactly three fail, the two shadow cases of the theory (a pixel of the blur's tail lies outside the scissor) and
the shadow case that reads the scissor; every other case passes, which is why the theory has a case for each kind of
command and not only for the ones where bounding helps.

The two backends and the stretched ramp were proved the same way, with `AGpuPassDrawsInsideItsScissorTests` beside it, 25
cases together, on a Mac's own GPU through Metal and through Vulkan. The tree passes all 25. With each backend ignoring a
draw's scissor, and with each keeping the first one of a pass for every draw after it, exactly the two GPU tests fail, one
a backend. With the reach leaving out the edge's anti-aliasing, exactly the theory's case of a fill stretched along one
axis fails: it paints (38, 20), one pixel left of a scissor that starts at 39.
