## ADDED Requirements

### Requirement: A state states the motion into it

A `StyleDiff` SHALL state a `Transition`, and while its state holds its entries SHALL be laid over the box's own
transition, channel by channel, as `TransitionSpec.Merge(box, state)` reads: a channel the state names glides on the
state's motion, and every other channel keeps the box's. So a change INTO the state SHALL glide on the state's motion,
and the change back to rest on the box's own, on the web and on Photon. A state that states none SHALL keep the box's.
A diff that states only a transition SHALL count as stating something (`StyleDiff.IsEmpty` is false). A
`BoxStyle.Collapsed` look that states one SHALL be refused where it is written, naming `Transition`, since a collapsed
look follows the scroll.

#### Scenario: Half way in and half way out

- **WHEN** a box of opacity 0.2 states a linear transition of 100 ms over `StyleChannels.Opacity` and
  `Hover = new StyleDiff { Opacity = 1, Transition = t }`, `t` a linear transition of 400 ms over the same channel,
  and the pointer has been over it for 200 ms; and then, the glide ended, the pointer has been away for 50 ms
- **THEN** both targets draw it at 0.6 the first time, and at 0.6 the second

#### Scenario: A state that states no motion

- **WHEN** the same box's hover states no transition and the pointer has been over it for 50 ms
- **THEN** both targets draw it at 0.6, on the box's 100 ms

#### Scenario: A state that names another channel

- **WHEN** the same box's hover states a transition over `StyleChannels.Colors` alone
- **THEN** its opacity glides in and out on the box's 100 ms

#### Scenario: A state that states only a motion

- **WHEN** a box states `Focus = new StyleDiff { Transition = t }` and nothing else of the focus
- **THEN** the diff is not empty, and a value a rebuild changes while the control is focused glides on `t`

#### Scenario: A collapsed look with a motion

- **WHEN** a box is written with `Collapsed = new StyleDiff { Opacity = 0, Transition = t }`
- **THEN** it is refused with an `ArgumentException` naming `Transition`

### Requirement: Between states, a channel glides on the motion of the look arrived at

The transition of a box in several states SHALL be its own with each state's laid over it in the states' order, the
scrolled look, the populated one, the hover, the focus and the press, channel by channel, and a change SHALL glide on
what that answers AFTER the change, on the web and on Photon. From one state straight into another, a channel SHALL
take the second state's motion where it names the channel. When a state ends and another still holds, it SHALL take
the motion of the state that still holds. Two states that hold at once and name different channels SHALL both apply.

#### Scenario: Hovered, then pressed

- **WHEN** a box's hover states a grey fill and a linear transition of 400 ms over `StyleChannels.Colors`, its press a
  white fill and one of 100 ms, and it is pressed under a pointer that has rested on it
- **THEN** both targets draw the fill half way from grey to white 50 ms after the press

#### Scenario: Released while hovered

- **WHEN** the press of that box is released once its fill is white, and the pointer stays on it
- **THEN** both targets draw the fill half way from white to grey 200 ms after the release, on the hover's motion

#### Scenario: Two states that name different channels

- **WHEN** a box's focus states a linear transition of 400 ms over `StyleChannels.Colors`, its press corners of 6 and
  one of 100 ms over `StyleChannels.Corners`, and the focused box is pressed while its screen builds it again with
  another fill
- **THEN** both targets draw the corners where they end 100 ms later, and the fill a quarter of its way

### Requirement: The web writes a state's motion as a custom property per channel

A box one of whose states states a transition SHALL declare, in its resting rule, a custom property for each channel
such a state names, `--eq-glide-` followed by `colors`, `opacity`, `transform`, `shadow`, `filters`, `size` or
`corners`, holding the timing that channel has at rest, and no time where the rest does not glide it; its `transition`
list SHALL read that property for every property of the channel; and each state's rule SHALL declare the property for
the channels it names, in the family the state's other declarations use, an entry over `StyleChannels.Size` declaring
both `size` and `corners`. Every time in such a property SHALL be written as every time of a transition is, so that
less motion covers it. A box none of whose states states a transition SHALL write no such property and the list it
writes today. The server's lowering and the runtime's twin SHALL write the same declarations byte for byte, and no
script SHALL run for a state's motion.

#### Scenario: The declarations of a state's motion

- **WHEN** the box of "Half way in and half way out" is lowered inside no control
- **THEN** its resting rule declares `--eq-glide-opacity: calc(100ms * var(--eq-motion, 1)) cubic-bezier(0, 0, 1, 1)`
  and `transition: opacity var(--eq-glide-opacity)`, and its hover rule declares the same property with `400ms`

#### Scenario: A channel only a state glides

- **WHEN** a box states no transition and `Focus = new StyleDiff { Foreground = accent, Transition = TransitionSpec.Colors(45) }`
- **THEN** its resting rule declares `--eq-glide-colors` with no time and lists the colours' properties on it, so the
  ink glides into the focus and changes at once out of it

#### Scenario: A box inside a box in its state

- **WHEN** a box whose hover re-times `StyleChannels.Opacity` holds a box that states a state's motion over the same
  channel, and the outer one is hovered
- **THEN** the inner box glides on its own resting motion, in Chrome and in Firefox

#### Scenario: A box whose states state no motion

- **WHEN** a box with `Transition = TransitionSpec.Colors()` and a hover that states a fill is lowered
- **THEN** its declarations are the ones it had before this change, byte for byte

#### Scenario: The twin writes the same

- **WHEN** the box of "Half way in and half way out" is lowered by the server and by the runtime's twin
- **THEN** the two write the same classes and the same rules

## MODIFIED Requirements

### Requirement: A state's corners and size glide on the geometry channel

A box SHALL glide its corners between two looks under the entry of its transition that covers them, the last one over
`StyleChannels.Corners`, `StyleChannels.Size` or `StyleChannels.All`, and a state's size under the last one over
`StyleChannels.Size` or `StyleChannels.All`, on the web and on Photon, a glide reversed mid-flight starting from what
is drawn. Each
corner of a box that states its width or its height, and whose states or collapsed look name corners, SHALL be
interpolated as it is drawn, on both targets; any other box's corners are interpolated as written and held where
each target draws them. Photon holds a corner to half the shorter side of the rectangle it draws. The web writes
each look's corners held to half the shorter side the box can have while that look is in force: on each axis the
look's own size, or the resting one where it names none, and every size a state in force with it lays, a state over
it in the cascade always and a state under it only where the look names no size on that axis. The resting corners
are held to the resting size. Corners no entry covers SHALL change at once, and so SHALL a state's size no entry
covers. While a size glides, nothing outside the box SHALL move.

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

#### Scenario: The corners on a motion of their own

- **WHEN** the handle of 16 that is 28 when pressed, with corners of 2 at rest and of 6 pressed, states a linear
  transition of 400 ms over `StyleChannels.Size` and then one of 100 ms over `StyleChannels.Corners`, and has been
  pressed for 100 ms
- **THEN** both targets draw it 19 by 19 with corners of 6

#### Scenario: The corners alone

- **WHEN** the same handle states only a linear transition of 100 ms over `StyleChannels.Corners` and has been pressed
  for 50 ms
- **THEN** both targets draw it 28 by 28 with corners of 4
