## ADDED Requirements

### Requirement: A border leaves a gap for a child that sits on it

A `BorderCutout` SHALL lay out as its child, draw nothing of its own, and be realized by every realizer. A box whose
`Border` states `Cutout` SHALL NOT draw its border, on the side the laid out rectangle of the `BorderCutout` it holds
lies across, along that rectangle grown by the node's `Padding` at each end; the rest of the border, its corners
included, SHALL be drawn as without it. The rectangle SHALL be the one layout gave the child, before any transform.
What is behind the box SHALL show through the gap. A box whose border states `Cutout` and that holds no
`BorderCutout` SHALL be refused where it is built, naming the member.

#### Scenario: A label on the top edge

- **WHEN** a box 200 wide with `Border = new Border(1, outline) { Overlay = true, Cutout = true }` and a radius of 4
  holds a `BorderCutout(label, padding: 4)` laid out from 16 to 76 along its top edge
- **THEN** both targets draw no outline from 12 to 80 on the top side, draw it at 10 and at 82, and draw the other
  three sides and the four corners whole

#### Scenario: The ground shows through

- **WHEN** that box has no fill and sits on a gradient
- **THEN** the pixels in the gap are the gradient's on both targets

#### Scenario: Right to left

- **WHEN** the same box is drawn right to left
- **THEN** the gap runs from 120 to 188

#### Scenario: A cutout with nothing to make way for

- **WHEN** a box is built with a border that states `Cutout` and no `BorderCutout` inside it
- **THEN** building it throws, naming `Border.Cutout`

### Requirement: A border's gap opens and closes with the state that states it

A state's border SHALL be the whole border, its gap included: a box whose resting border states no `Cutout` and whose
state's border states one SHALL draw the gap while the state is active. Between the two the gap's length SHALL glide
from nothing to whole under the box's transition on the geometry channel, and SHALL be drawn at once under less
motion.

#### Scenario: A gap that opens under focus

- **WHEN** a box's resting border is `new Border(1, outline) { Overlay = true }`, its `Focus` diff's border is
  `new Border(2, accent) { Overlay = true, Cutout = true }`, and its control takes the focus
- **THEN** at rest both targets draw the top side whole, and focused both draw it 2 wide in `accent` with the gap

#### Scenario: The gap only grows as it opens

- **WHEN** frames are taken through the transition
- **THEN** the undrawn length is never shorter than in the frame before, on either target, and ends at the child's
  width plus twice the padding
