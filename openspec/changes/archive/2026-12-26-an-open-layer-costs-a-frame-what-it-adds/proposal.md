# Proposal

Closes #3021, a Bug under #2901.

## Why

`PerfHarnessTests.AnOverlayLayer_CostsAFrameLessThanItsCeiling` read 531 bytes a layer on the merge queue's Windows runner, against a ceiling of 528, and took #2989 out of the queue for a test it does not touch. In September the test read 506, and `main` reads 523 on a Mac today.

Two things are in the 523.

- **75 bytes were the warm-up's, in September as today.** A recycled node keeps its list of children as long as it ever grew, so a scene's frames allocate until every node of the pool has held the longest list it will be given: frame 332 with 24 layers open, 294 with 32. The test read frames 11 to 70. The number is the same on every run, with the JIT's tiers on or off.
- **16 bytes a layer does cost.** A steady frame says 432 in September and 448 today. A layer's `PressScope` went from 144 bytes to 192 as features added to it what the host says of a frame (a phone's composition, a drawing's hovered part, the window) and of where it stands (how far its header collapsed), and a layer's look took 8 more, while the path a layer used to build, 40 bytes, went.

What came in since September is the second alone: the test printed 506 for 506.9. And the reading was one sample: sixty frames of each scene, one scene after the other, divided by eight layers, so a few kilobytes allocated once in either move it past the five bytes the ceiling had left. The run that failed read 53,640 and 57,894 bytes a frame, where a Mac reads 53,704 and 57,888 every time. What those bytes were is not known.

## What Changes

- **What the host says of a frame's input is held once.** The press, the focus, the pointer, the field under edit, the composition, the density and the window are the same for every layer of a frame, and each layer carried a copy. They are one `FrameInput` a frame, which every layer's `PressScope` reads. The scope holds what the walk pushes and restores, 80 bytes, so what a later feature adds to the frame's input costs a frame once and a layer nothing. An open layer adds 336 bytes to a steady frame, from 448.
- **The four rulers of a scene read a steady frame**: the least of rounds with a pause between them, until three in a row read no less. Two scenes that are compared are read in the same rounds, so what the JIT's last tier takes off comes off both: read one after the other, one more object in every layer passed when that tier landed between them. Each ceiling moves down to what it reads now.

An app sees no difference but the memory: it writes the same C#, and every frame draws and answers what it did. No public name moves.

A ruler decides on what a frame allocates, never on when it was read or on the machine that read it.

## Impact

- `eQuantic.UI.Native.Components`: `FrameInput` (new, internal), `PressScope`, `PhotonRealizer.Realize`, the carried copy of a sorted item.
- `tests/eQuantic.UI.Native.Engine.Tests`: the harness's rulers.
- `openspec/specs/frame-passes`.
