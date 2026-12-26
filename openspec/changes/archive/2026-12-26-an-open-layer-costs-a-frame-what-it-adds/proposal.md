# Proposal

Closes #3021, a Bug under #2901.

## Why

`PerfHarnessTests.AnOverlayLayer_CostsAFrameLessThanItsCeiling` read 531 bytes a layer on the merge queue's Windows runner, against a ceiling of 528, and took #2989 out of the queue for a test it does not touch. In September the test read 506, and `main` reads 523 on a Mac today.

Two things were in that number.

- **The JIT's first tiers.** The test warmed a scene up for ten frames, so it read code that still allocates on the heap what its final tier keeps on the stack: about 75 bytes a layer, and how many of them a run catches is the machine's. This is the defect of #2008, whose cure only the pressed frame had taken.
- **16 bytes a layer does cost.** A steady frame says 432 in September and 448 today. A layer's `PressScope` went from 144 bytes to 192 as features added to it what the host says of a frame (a phone's composition, a drawing's hovered part, the window) and of where it stands (how far its header collapsed), and a layer's look took 8 more, while the path a layer used to build, 40 bytes, went.

## What Changes

- **What the host says of a frame's input is held once.** The press, the focus, the pointer, the field under edit, the composition, the density and the window are the same for every layer of a frame, and each layer carried a copy. They are one `FrameInput` a frame, which every layer's `PressScope` reads. The scope holds what the walk pushes and restores, 80 bytes, so what a later feature adds to the frame's input costs a frame once and a layer nothing. An open layer adds 336 bytes to a steady frame, from 448.
- **Every pooled ruler of a scene reads a steady frame**, past the JIT's final tier: in rounds with a pause between them, until three in a row read no less. A warm-up of a fixed length, which the pressed frame's ruler had, stopped a tier short in half of the runs of a few tests alone, and passed a layer with one more object. Each ceiling moves down to what it reads now.

An app sees no difference but the memory: it writes the same C#, and every frame draws and answers what it did. No public name moves.

The rule it follows is `docs/PRINCIPLES.md`'s on guards: a test decides on what happened, never on the machine it ran on.

## Impact

- `eQuantic.UI.Native.Components`: `FrameInput` (new, internal), `PressScope`, `PhotonRealizer.Realize`, the carried copy of a sorted item.
- `tests/eQuantic.UI.Native.Engine.Tests`: the harness's rulers.
- `openspec/specs/frame-passes`.
