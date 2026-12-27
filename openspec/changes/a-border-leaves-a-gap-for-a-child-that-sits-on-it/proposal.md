## Why

Material's outlined text field draws its raised label on the outline, and the outline is not drawn behind the label
(#3011, gap G3 of #815's change). The outlined field has no fill, so a patch of the ground's colour behind the label
is not it: the ground is whatever is behind the field. `Border` (#712) has four sides, a place and a line, and no way
to leave part of a side undrawn.

## What Changes

- **`Border.Cutout`**, a `bool` of the border value: the border is not drawn where the marked child lies across it.
- **`BorderCutout(child, padding)`**, a node that lays out as its child and marks it as what the border of the nearest
  box that states a cutout makes way for.
- A state's border is the whole border, so a state opens the gap, and its length glides on the box's transition of
  `StyleChannels.Size`.
- Every `IVisualNodeVisitor` visits the node: the email walk draws the child and the border whole.

## Capabilities

### Modified Capabilities

- `box-paint`: a border leaves a gap for a child that sits on it.

## Impact

Public API added: `Border.Cutout`, `BorderCutout`, `IVisualNodeVisitor.Visit(BorderCutout, …)`, `UI.BorderCutout`,
and on Photon's engine the cut a `Border` command carries. An app's own realizer implements one more visitor member,
and nothing else an app writes stops compiling. A look laid over a box keeps the box's gap, and a theme's border
refuses a `Cutout`, which is a fact of the box's structure. A box with no cutout is drawn and written as before.
