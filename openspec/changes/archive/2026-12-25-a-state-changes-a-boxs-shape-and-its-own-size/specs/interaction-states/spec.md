## ADDED Requirements

### Requirement: A state changes a box's corners

A `StyleDiff` MAY state `CornerRadius`. While the state is active the box SHALL be drawn with those corners in
place of its own, on the web and on Photon, in its fill, its border, its shadows and its clip, in every family a
diff is read in: a hover, a control's focus and press, a header's scroll and a header's collapse, which SHALL
blend each corner by the header's fraction. A diff that states none SHALL keep the box's corners.

#### Scenario: A button that squares its corners when pressed

- **WHEN** a `Pressable` over a box 40 high with `CornerRadius = new(999)` and
  `Pressed = new StyleDiff { CornerRadius = new(8) }` is pressed
- **THEN** the web writes `border-radius: 8px` under the pressed family's selector for the box's class, and
  Photon draws the box, its border and its shadow with corners of 8

#### Scenario: A pictured press

- **WHEN** the same control is drawn inside `Simulated(SimulatedState.Pressed, …)`
- **THEN** both targets draw the corners of 8 with nothing held

### Requirement: A state changes a box's own size about its centre

A `StyleDiff` MAY state `Width` and `Height`, each a number. While the state is active the box's own rectangle
SHALL have that size about the centre of the rectangle layout gave it, what the box holds SHALL be laid out in
the new rectangle, and nothing outside the box SHALL move: its parent SHALL measure and place it at its resting
size, on the web and on Photon. A `Transform` in the same diff SHALL apply to the resized rectangle about the same
centre.

#### Scenario: A handle that grows while its switch is pressed

- **WHEN** a box 52 by 32 holds, 8 from its top and its start, a box with `Width = 16`, `Height = 16` and
  `Pressed = new StyleDiff { Width = 28, Height = 28 }`, which holds a centred 8 by 8 box, all inside a
  `Pressable` that is pressed
- **THEN** on both targets the handle is drawn 28 by 28 from 2,2 to 30,30 in the track, its centre at 16,16
  where it rested, the 8 by 8 box is centred in it, and the track keeps its rectangle

#### Scenario: Siblings in a row

- **WHEN** a row of a 40 wide box, a 16 by 16 box that states `Hover = new StyleDiff { Width = 28, Height = 28 }`
  and a 40 wide box, with a gap of 8, is hovered on the middle box
- **THEN** on both targets the first and the third box and the row keep every coordinate, and the middle box is
  drawn 28 by 28 about its resting centre

#### Scenario: A thumb that widens from the edge it rests against

- **WHEN** a 27 by 27 box states `Pressed = new StyleDiff { Width = 34, Transform = Transform2D.Translate(3.5f, 0) }`
  and its control is pressed
- **THEN** both targets draw it 34 wide with its start edge where it rested

### Requirement: A state's size replaces a size the box states

The web realizer, the runtime's twin and Photon SHALL refuse a box whose state sets `Width` or `Height` while the box does not state both its own
`Width` and its own `Height` as fixed numbers, with the vocabulary's own message naming the member.
`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff that sets `Width` or `Height`. The email realizer
draws no state and asks nothing of one.

#### Scenario: A state's width on a box that hugs

- **WHEN** a box with no `Width` and `Hover = new StyleDiff { Width = 28 }` is realized on the web, by the
  runtime's twin or on Photon
- **THEN** each fails with the same message, which names `Width` and says to state both of the box's sides

#### Scenario: A state's width on a box that states its width alone

- **WHEN** a box with `Width = 16`, no `Height` and `Hover = new StyleDiff { Width = 28 }` is realized on the
  web, by the runtime's twin or on Photon
- **THEN** each fails with that message: a wider box could wrap its content again and grow taller, which would
  move what is around it

#### Scenario: A size in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Height = 20 }`
- **THEN** the construction throws an `ArgumentException` naming `Height`

### Requirement: A state's corners and size glide on the geometry channel

A box whose `Transition` names `StyleChannels.Size` SHALL glide its corners and a state's size between two looks
under that transition, on the web and on Photon, a glide reversed mid-flight starting from what is drawn. Each
corner of a box that states its width or its height, and whose states or collapsed look name corners, SHALL be
interpolated as it is drawn, on both targets; any other box's corners are interpolated as written and held where
each target draws them. Photon holds a corner to half the shorter side of the rectangle it draws. The web writes
each look's corners held to half the shorter side the box can have while that look is in force: on each axis the
look's own size, or the resting one where it names none, and every size a state in force with it lays, a state over
it in the cascade always and a state under it only where the look names no size on that axis. The resting corners
are held to the resting size. A box whose transition does not name the channel SHALL change both at once. While a
size glides, nothing outside the box SHALL move.

A resting size that changes SHALL glide under the same transition, and SHALL add up with what a state's size adds
to it or takes from it: the web glides the resting size on the room the box stands in and writes a state's size as
what it adds over that room, as Photon glides the two on a track each.

#### Scenario: A full corner half way to a small one

- **WHEN** a box 40 high with `CornerRadius = new(999)`, `Pressed = new StyleDiff { CornerRadius = new(8) }` and a
  linear transition of 100 ms over `StyleChannels.Size` has been pressed for 50 ms
- **THEN** both targets draw corners of 14, the web having written the resting corner as 20px

#### Scenario: A corner under a press while a hover sizes the box

- **WHEN** a box of 16 by 16 states `Hover = new StyleDiff { Width = 28, Height = 28 }` and
  `Pressed = new StyleDiff { CornerRadius = new(999) }`, and is pressed under the pointer
- **THEN** both targets draw it 28 by 28 with corners of 14, the web having written `border-radius: 14px` under the
  pressed family

#### Scenario: A resting size that changes out of a press

- **WHEN** the handle of 16 that is 28 when pressed is released as the screen builds it resting at 24, under a
  transition over `StyleChannels.Size`
- **THEN** both targets glide it from 28 to 24 without passing under 24, Photon drawing 26 half way through a
  linear one

#### Scenario: A handle half way

- **WHEN** the handle of 16 that is 28 when pressed has been pressed for half of a linear transition over
  `StyleChannels.Size`
- **THEN** both targets draw it 22 by 22 about its resting centre, and its siblings have not moved

#### Scenario: A box that names no geometry

- **WHEN** the same handle states `Transition = TransitionSpec.Colors()` and is pressed
- **THEN** the next frame draws it 28 by 28

### Requirement: Less motion draws a state's shape and size at once

While the person has asked for less motion, a state's corners and size SHALL be drawn at once, whatever the box's
transition names. Photon's clock SHALL snap them. On the web the SDK's one rule for less motion, under which every
transition it writes takes no time (#2673), SHALL cover them, and this change SHALL write no rule of its own.

#### Scenario: A pressed handle under less motion

- **WHEN** the handle with a transition over `StyleChannels.All` is pressed while the setting is on
- **THEN** Photon's next frame draws it 28 by 28, and the web writes the box's transition as it writes any other,
  with no less-motion rule of this change's own
