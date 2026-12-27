# box-paint Specification Delta

## MODIFIED Requirements

### Requirement: A mask changes neither layout nor where the subtree takes the pointer

An `OpacityMask` node SHALL be layout-transparent: its parent SHALL size, floor and shrink it as it would its child. A mask
SHALL NOT change any hit test: a point where the mask's opacity is zero SHALL take the press, the hover and the pointer
it took without the mask, on both targets. A box that paints nothing SHALL take no press through an `OpacityMask` or
any other layout-transparent wrapper around it, on both targets. What the child draws outside the node's bounds SHALL
be cut, on both targets.

#### Scenario: A press where the mask hides everything

- **WHEN** a `Pressable` sits where a mask's opacity is zero and the point is pressed
- **THEN** on Photon, driven through `PhotonHost` across a frame, the press reaches the `Pressable`; and in Chrome and
  Firefox `elementFromPoint` at that point returns the pressable's element

#### Scenario: A mask around a box that paints nothing, in a stack

- **WHEN** a `Stack` holds content and, above it, an `OpacityMask` around a box that fills the stack and paints
  nothing
- **THEN** a press on the content reaches it: on the web neither the layer's element nor the box is a target, and on
  Photon the box registers none

#### Scenario: A child that overflows

- **WHEN** a masked box's child is positioned 40 dp outside it, or the box casts a spread shadow
- **THEN** nothing of either is drawn outside the masked node's bounds, on both targets

#### Scenario: A fill child

- **WHEN** an `OpacityMask` holds a box whose width is `Fill` inside a row
- **THEN** the wrapper element fills the row on the web, as the box would alone, and Photon lays out the same width
