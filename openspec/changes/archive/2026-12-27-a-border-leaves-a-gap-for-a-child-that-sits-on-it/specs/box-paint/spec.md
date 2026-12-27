## ADDED Requirements

### Requirement: A border leaves a gap for a child that sits on it

A `BorderCutout` SHALL lay out as its child, draw nothing of its own, and be realized by every realizer. The box that
claims a `BorderCutout` SHALL be the nearest box around it whose border states `Cutout` at rest or in a state. That
box SHALL NOT draw its border, on the top side where the `BorderCutout`'s laid out rectangle starts above the inner
edge of that side, and on the bottom side where it ends below the inner edge of that one, along the rectangle grown by
the node's `Padding` at each end. The gap SHALL NOT enter a corner or a side: it is kept between the larger of the
radius and the side's width from each end. The rest of the border SHALL be drawn as without it. The rectangle SHALL be
the one layout gave the child, before any transform. What is behind the box SHALL show through the gap. A box that
states `Cutout` and claims no `BorderCutout` SHALL be refused where it is realized, naming the member. A
`BorderCutout` that no box claims SHALL be only its child. An email SHALL draw the border whole.

#### Scenario: A label on the top edge

- **WHEN** a box 200 wide with `Border = new Border(1, outline) { Overlay = true, Cutout = true }` and a radius of 4
  holds a `BorderCutout(label, padding: 4)` laid out from 16 to 76 across its top edge
- **THEN** both targets draw no outline from 12 to 80 on the top side, draw it at 10 and at 82, and draw the other
  three sides and the four corners whole

#### Scenario: The ground shows through

- **WHEN** that box has no fill and sits on a gradient
- **THEN** the pixels in the gap are the gradient's on both targets

#### Scenario: Right to left

- **WHEN** the same box is drawn right to left, its child laid out from 124 to 184
- **THEN** the gap runs from 120 to 188

#### Scenario: A gap near a corner

- **WHEN** the child starts 2 from the box's start, the radius is 12 and the padding 4
- **THEN** the gap starts at 12, and the corner is drawn whole

#### Scenario: A cutout with nothing to make way for

- **WHEN** a box whose border states `Cutout` holds no `BorderCutout`
- **THEN** realizing it throws, naming `Border.Cutout`

### Requirement: A look laid over a box keeps the box's gap

The gap SHALL be the box's to state, and a theme's look SHALL say nothing of one. `PartStyle.ApplyTo` SHALL keep the box's
`Cutout` in every border the look draws: at rest and disabled the one the box states at rest, and in a state the one the
box states in that state, or else the one at rest. A `Border` that states `Cutout` SHALL be refused where it becomes a
`ThemeBorder`.

#### Scenario: A theme's outline over a box with a gap

- **WHEN** a box whose border states `Cutout` takes a look with a border at rest and a wider one under focus
- **THEN** both borders are the look's and both leave the gap

#### Scenario: A gap that opens under focus takes the look's line

- **WHEN** a box states `Cutout` only on its focus border, and the look states a border at rest, hovered and focused
- **THEN** the focused border leaves the gap, and the other two are whole

### Requirement: A border's gap opens and closes with the state that states it

A state's border SHALL be the whole border, its gap included: a box whose resting border states no `Cutout` and whose
state's border states one SHALL draw the gap while the state is active. Between the two the gap's length SHALL glide
from nothing to whole, growing from the start of the reading direction, under the box's transition of
`StyleChannels.Size`, and SHALL be drawn at once under less motion.

#### Scenario: A gap that opens under focus

- **WHEN** a box's resting border is `new Border(1, outline) { Overlay = true }`, its `Focus` diff's border is
  `new Border(2, accent) { Overlay = true, Cutout = true }`, and its control takes the focus
- **THEN** at rest both targets draw the top side whole, and focused both draw it 2 wide in `accent` with the gap

#### Scenario: The gap only grows as it opens

- **WHEN** frames are taken through the transition
- **THEN** the undrawn length is never shorter than in the frame before, on either target, and ends at the child's
  width plus twice the padding
