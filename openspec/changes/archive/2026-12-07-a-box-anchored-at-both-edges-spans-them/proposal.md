# Proposal

Closes #2125, a Bug under #2069.

## Why

The studio's week (#2117), dragged by hand in the desktop app, showed no hour line in any day, and the outline of
where a carried event would land was a 4 px sliver. Both are a `Positioned` anchored at `start` and `end` around a box
with a height and no width. On the web the anchor spans its two insets and the block inside it takes the anchor's
width, so each line is as wide as its day. Photon's `MeasureStack` measured that child against the room between its
anchors as a maximum only, so a box that does not fill kept its content's width there, which is none.

## What Changes

- **A box anchored at both the start and the end takes the room between them.** `PositionedRoom` measures such a
  child with the stack's block stretch on its width, the stretch a `Box` already gives its own child. So it takes the
  width as the web's block does, and an inline boundary (a `Pressable`, which the web draws as a button, a `Link`)
  still stops it, as it does on the web. Its height is not stretched between a top and a bottom anchor, as a block's
  height is not.
- **Under a shift the child keeps its own width.** The web wraps a shifted child of a stretched anchor in a
  `fit-content` box, so the shift is a fraction of the child, and Photon does the same.

For a developer: `Positioned(Box(new BoxStyle { Height = 1, Background = line }), top: 40, start: 0, end: 0)` draws
an hour line across its stack on Photon, as on the web.

## Impact

- `src/eQuantic.UI.Native.Framework`: `MeasureVisitor.Containers.cs` (`MeasureStack`, `PositionedRoom`).
- The web does not change. The developer surface does not move.

Principles followed: one rule, the block stretch, read where a box hands its width down and where a stack does; the
two targets agree on what a tree draws, with nothing written for Photon in app code.
