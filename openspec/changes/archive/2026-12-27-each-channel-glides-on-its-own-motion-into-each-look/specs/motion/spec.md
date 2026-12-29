## ADDED Requirements

### Requirement: A transition states a motion for each group of channels

A `TransitionSpec` SHALL hold, after its own channels, duration, delay and curve, any number of further entries
(`Others`), each with its own, and `first.And(next)` SHALL answer `first`'s entries followed by `next`'s. A channel
SHALL glide on the LAST entry that covers it (`MotionOf`), on the web and on Photon, and a channel no entry covers
SHALL change at once. `TransitionSpec.Snap(channels)` SHALL be an entry of no time, under which its channels change at
once. `TransitionSpec.Merge(under, over)` SHALL answer `under`'s entries followed by `over`'s, and null when both are.
Two transitions with the same entries in the same order SHALL be equal. A transition of one entry SHALL draw what it
drew before this change, and the web SHALL write for it the declaration it wrote. Every node that takes a transition
(a box, a text, a pinned header, an anchored panel) SHALL read it by channel, and no realizer SHALL read a
transition's duration, delay, curve or channels except through `MotionOf`.

#### Scenario: The colours on one motion and the corners on another

- **WHEN** a black box 40 by 40 with square corners states a linear transition of 100 ms over `StyleChannels.Colors`
  and then one of 400 ms over `StyleChannels.Corners`, and `Pressed = new StyleDiff { Background = white, CornerRadius = new(20) }`,
  and has been pressed for 100 ms
- **THEN** both targets draw it white with corners of 5

#### Scenario: One motion for everything and another for the colours

- **WHEN** a box states a linear transition of 400 ms over `StyleChannels.All` and then one of 100 ms over
  `StyleChannels.Colors`, and a hover that changes its fill and its opacity has held for 100 ms
- **THEN** both targets draw the hover's fill, and the opacity a quarter of its way

#### Scenario: The line of a border that leaves a gap

- **WHEN** a box whose border states a cutout states a transition of 15 ms over `StyleChannels.Colors` and then one of
  400 ms over `StyleChannels.Corners`, and a state changes its border's colour and its corners
- **THEN** the pieces of the line glide their colour in 15 ms and their corners in 400 ms on the web

#### Scenario: The later entry wins

- **WHEN** a box states `TransitionSpec.Colors(100).And(TransitionSpec.All(400))`
- **THEN** its fill glides in 400 ms

#### Scenario: A channel no entry names

- **WHEN** the box of the first scenario also changes its opacity when pressed
- **THEN** the next frame draws the new opacity

#### Scenario: An entry of no time

- **WHEN** a box states `TransitionSpec.All().And(TransitionSpec.Snap(StyleChannels.Colors))` and its fill changes
- **THEN** the next frame draws the new fill, on Photon and in a browser

#### Scenario: One entry writes what it wrote

- **WHEN** a box with `Transition = TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Size, Motion.Press)` is
  lowered before and after this change
- **THEN** the `transition` declaration is the same bytes

#### Scenario: Two motions in one list

- **WHEN** the box of the first scenario is lowered
- **THEN** it has one `transition` declaration, in which `background-color` carries `100ms` and `border-radius`
  carries `400ms`, each property once

#### Scenario: An anchored panel that fades on one motion and moves on another

- **WHEN** an `Anchored` takes `motion: new TransitionSpec(StyleChannels.Opacity, 100).And(new TransitionSpec(StyleChannels.Transform, 300))`
- **THEN** the web writes `opacity` and `visibility` with `100ms` and `transform` with `300ms`

#### Scenario: Equal entries

- **WHEN** `TransitionSpec.Colors(15).And(TransitionSpec.Snap(StyleChannels.Size))` is built twice
- **THEN** the two are equal, and each differs from the same entries in the other order

### Requirement: Every number a box glides belongs to one family of channels

The six first members of `StyleChannels`, `Colors`, `Opacity`, `Transform`, `Shadow`, `Filters` and `Size`, SHALL be
the families: every number a realizer glides SHALL belong to exactly one of them, so that an entry over
`StyleChannels.All` covers it. `StyleChannels.Corners` SHALL name the corners alone, a part of `Size`: an entry over
`Size` or over `All` SHALL cover the corners, and an entry over `Corners` SHALL cover nothing else. No member of the
enum SHALL change its number.

#### Scenario: The corners under the geometry

- **WHEN** a box states one transition over `StyleChannels.Size` and a press changes its corners
- **THEN** the corners glide, as they did before this change

#### Scenario: The corners under everything

- **WHEN** a box states `TransitionSpec.All()` and a press changes its corners
- **THEN** the corners glide

#### Scenario: A number no family holds

- **WHEN** a track is added to Photon's `GlideChannel`, or a property to the lists the web writes, and it is given no
  family
- **THEN** that target's enumeration test fails naming it

#### Scenario: The numbers of the enum

- **WHEN** the vocabulary's enums are read
- **THEN** `StyleChannels.All` is 63, `StyleChannels.Size` is 32 and `StyleChannels.Corners` is 64

### Requirement: A change glides on the motion of the look it arrives at

Whenever what a box draws changes, by a state that begins or ends or by a build that hands it another style, each
channel SHALL glide on the motion the box's transition states for it AFTER the change, on the web and on Photon. A box
first drawn SHALL glide nothing.

#### Scenario: A build that changes the fill and the motion

- **WHEN** a box built with a black fill and a linear transition of 400 ms over `StyleChannels.Colors` is built again
  with a white fill and one of 100 ms, and 50 ms pass
- **THEN** both targets draw the fill half way

#### Scenario: A selected look and an unselected one

- **WHEN** a component builds its selected look with a transition of 400 ms over the colours and its unselected look
  with one of 100 ms, and is selected and then, the glide ended, unselected
- **THEN** the colours take 400 ms to the selected look and 100 ms back, on both targets

#### Scenario: A box that appears

- **WHEN** a box with `TransitionSpec.All()` is drawn for the first time
- **THEN** its first frame draws its look, and nothing glides

### Requirement: A glide turned round takes the part of its time it has gone

A glide that, before it ends, is sent back to the value it started from SHALL start from the value drawn and take the
duration of its new motion multiplied by the part of the way the first glide had gone, read on that glide's curve, on
Photon as in a browser. A glide turned round again SHALL carry the factor on, as
`clamp(eased * factor + (1 - factor), 0, 1)`. A glide sent to any other value SHALL start from the value drawn and
take its motion's whole duration. A delay of zero or more SHALL be kept whole.

#### Scenario: Turned round at a quarter

- **WHEN** the box of "Half way in and half way out" (in 400 ms, out 100 ms, linear, opacity 0.2 to 1) has been
  hovered for 100 ms and the pointer leaves
- **THEN** it is drawn at 0.4 as the pointer leaves, at 0.3 after 12.5 ms and at 0.2 after 25 ms, on Photon and in
  Chrome and Firefox

#### Scenario: The way back as long as the way in

- **WHEN** the same box states 400 ms both ways and is turned round at a quarter
- **THEN** the way back takes 100 ms

#### Scenario: A third value

- **WHEN** a glide from 0.2 to 1 is at 0.4 and a build hands the box an opacity of 0.7
- **THEN** it glides from 0.4 to 0.7 over its motion's whole duration

### Requirement: Less motion holds for every entry and every state's motion

While the person has asked for less motion, every channel SHALL change at once whatever entry covers it and whatever
a state's transition states, on the web and on Photon, and this change SHALL write no less-motion rule of its own.

#### Scenario: A state's motion under less motion

- **WHEN** the box of "Half way in and half way out" is hovered while the setting is on
- **THEN** Photon's next frame draws it at 1, and in a browser that prefers reduced motion the computed duration of
  its `opacity` transition is 0, into the hover and out of it

### Requirement: An email states no motion

An email SHALL draw every box at rest once, and its markup SHALL be the same whatever a transition's entries and a
state's transition state.

#### Scenario: A box with two motions in a message

- **WHEN** a box with `TransitionSpec.Colors(15).And(TransitionSpec.Of(StyleChannels.Corners, Motion.State))` and a
  hover that states a transition is rendered as an email, and again with neither
- **THEN** the two messages are the same bytes
