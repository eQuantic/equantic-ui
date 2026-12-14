# Proposal

Closes #2284, a Bug under #2194 (the benchmark against Blazor, and the runtime work it measures).

## Why

BenchBoard's full run on 0.3.0-preview.1 measured every light gesture of eQuantic.UI at 32 ms, against 16 ms for both
Blazor apps: exactly one frame at 60 Hz. The runtime rendered a state change on the NEXT animation frame
(`core/render-scheduler.ts`), so a click's result reached the DOM inside that frame's callbacks, and anything that waits
for the DOM to change and then for a frame (the harness, a test, an observer) saw it one frame late. Measured with the
harness's own Chromium, the first mutation of every gesture but the route change ran inside a frame callback. Flutter's
`setState` marks the element dirty and the build runs in the same frame, before layout and paint; Blazor renders inside
the event's own task. The heavier gestures (sort 1,000 rows, inline edit, route change) were also about twice as slow
beyond that frame: profiled, the whole grid page is lowered again on each of them, and about a fifth of that was the
style atomizer hashing the same declarations again.

## What Changes

- **A state change is written in the task that asked for it.** A render a `SetState` (or a theme, a culture, an owner's
  mark) asks for runs in the microtask checkpoint that ends the asking task: after the handler returns, so several
  `SetState` calls in one event still render once, and before the browser lays out or paints, so the frame that
  follows the event shows its result.
- **What a render asks for still waits for the frame.** A render asked for while a render runs (a `SetState` inside a
  build, what `BuildOwner` keeps for the next frame) waits for the next animation frame, as before; so does one asked
  for after a task already ran eight renders, so a build that asks again after every write is paced by frames rather
  than hanging the page. The frame path keeps its timer backstop and its `visibilitychange` drain for a hidden tab.
- **The style atomizer looks a declaration up.** `atomizeEntries` keeps, per theme, the class each property and value
  was atomized to, so a declaration a render writes again is a lookup rather than a rewrite and a hash.
- **Reached:** the web runtime alone (`core/render-scheduler.ts`, `shared/style-atomizer.ts`). eqc, the web realizer
  on the server, Photon, the SDKs and the templates are untouched. Neither the public surface nor the developer
  surface moves, and no migration line is needed: the C# an app writes is the same, and its result is on screen a
  frame sooner.

## Principles

Follows PRINCIPLES.md's "Flutter is the question" (Flutter's build phase runs in the frame the mark was made for) and
"prefer the structural fix" (the render is scheduled where the event ends, not given a faster timer). The cost beyond
the frame that is not in reach here, the page lowered whole on a gesture that changes one cell or reorders rows, is
filed with its measurement under #2194.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `element-tree`: a requirement that a state change reaches the DOM in the task that asked for it, and that a render
  asked for during a render waits for the frame.
