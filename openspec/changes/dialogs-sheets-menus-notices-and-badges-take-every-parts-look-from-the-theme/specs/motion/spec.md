## ADDED Requirements

### Requirement: A part enters from a look and leaves to one

A `Presence` SHALL draw its child, when it is first drawn, going from the look `enter` states to its own, and, when
it leaves, from its own to the look `exit` states, each on that look's motion. A look SHALL state an opacity, a scale
about an origin, and a travel from an edge by a part of the child's own extent or by a distance. An edge SHALL be
`Top`, `Bottom`, `Start` or `End`, and `Start` SHALL be the right edge right to left. A `Presence` with no `enter`
SHALL appear at once and one with no `exit` SHALL leave at once. Under Reduce Motion both ways SHALL be the theme's
short cross-fade, with no travel and no scale.

#### Scenario: A sheet from the bottom edge

- **WHEN** a box 300 tall is drawn in a `Presence` whose `enter` states a travel of 1 from `PresenceEdge.Bottom` over
  200 ms
- **THEN** at its first frame its top is 300 below where it rests, half way it is between the two, and at the end it
  rests, on the web and on Photon

#### Scenario: A panel that grows from a corner

- **WHEN** a box is drawn in a `Presence` whose `enter` states a scale of 0.8 about `Alignment.TopStart`
- **THEN** at its first frame its top start corner stands where it rests and its size is eight tenths of its own

#### Scenario: A drawer right to left

- **WHEN** a panel at the start edge enters with a travel of 1 from `PresenceEdge.Start` in a right to left page
- **THEN** it comes in from the right

#### Scenario: Reduce Motion

- **WHEN** the person asked for reduced motion and the same sheet opens
- **THEN** it is drawn where it rests and fades in, with no travel

### Requirement: A part that leaves is drawn until it has left

A `Presence` that states an `exit` and is no longer in the tree a build makes SHALL stay drawn where it stood until
its exit ends, and then be gone. While it leaves it SHALL take no pointer, no key and no focus, SHALL be out of the
accessibility tree, SHALL change no sibling's layout, and a modal layer's focus SHALL already be back on what opened
it. A part that is built again while it leaves SHALL turn round from where it is.

#### Scenario: A dialog that closes

- **WHEN** a page stops building an open dialog whose `Presence` states an exit of 200 ms
- **THEN** 100 ms later the dialog is still drawn, part of the way to its exit's look, a click where its button stood
  reaches the page under it, the accessibility tree holds no dialog, and the focus is on the control that opened it;
  250 ms later nothing of it is drawn, on the web and on Photon

#### Scenario: Opened again half way

- **WHEN** the page builds the dialog again 100 ms after it stopped
- **THEN** the dialog goes back to its own look from where it was, and takes the focus again

#### Scenario: A part in flow

- **WHEN** a column holds three boxes, the second in a `Presence` whose exit is 200 ms, and a build leaves it out
- **THEN** 100 ms later the third box stands where the second stood and the second is still drawn, over the page,
  part of the way to its exit's look, on the web as on Photon

#### Scenario: A Hero that flies out of a part that leaves

- **WHEN** a sheet whose `Presence` states an exit holds a Hero, and the build that closes the sheet shows a Hero of
  the same tag on the page
- **THEN** the picture is drawn once, in flight, and the sheet leaves without it

#### Scenario: No exit

- **WHEN** a `Presence` states no `exit` and leaves the tree
- **THEN** it is gone in the same frame

#### Scenario: An email

- **WHEN** a tree is realized as an email
- **THEN** a part that is in the tree is drawn at its own look, and nothing is drawn of one that is not
