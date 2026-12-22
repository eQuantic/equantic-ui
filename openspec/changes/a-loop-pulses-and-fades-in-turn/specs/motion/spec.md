## ADDED Requirements

### Requirement: A loop scales and fades as well as slides

`LoopMotion` SHALL loop its child by one effect, on the web and on Photon: `SlideX` translates it by a fraction of its
own width, `Scale` scales it about its centre, and `Fade` sets the opacity of its subtree as one group. `from` and `to`
SHALL be the effect's own unit. Each period SHALL move on the loop's `curve`, linear when none is given.

#### Scenario: A dot that pulses

- **WHEN** a `LoopMotion` with `LoopEffect.Scale`, `from: 1`, `to: 2`, `durationMs: 1000` and no curve is drawn at
  250 ms on Photon
- **THEN** its child is drawn scaled by 1.25 about its centre, and the web's wrapper animates `eq-scale` over 1000 ms,
  linear, from 1 to 2

#### Scenario: A ring that grows and fades

- **WHEN** a `Scale` loop from 1 to 2 sits inside a `Fade` loop from 0.6 to 0, both over 1000 ms, drawn at 500 ms on
  Photon
- **THEN** the ring is drawn at a scale of 1.5 and an opacity of 0.3

#### Scenario: A window's pattern in a box that pulses

- **WHEN** a box with a pattern attached to the window sits in a `Scale` loop from 1 to 2, drawn at 0 ms on Photon, where
  the scale is 1
- **THEN** the pattern is placed in its own box, as in every other frame of the loop

### Requirement: A loop has its child's bounds

A loop SHALL take its child's bounds on both targets: the width of a child that has one of its own, the whole width of one
that fills, with its cap, and the width the parent gives one that takes it, a text or a row that hugs. Wrapping a child in
a loop SHALL NOT move it. A slide SHALL move by a fraction of those bounds and a scale SHALL grow from their
centre, whatever width the parent has.

#### Scenario: A dot in a column pulses about itself

- **WHEN** a `Scale` loop around a dot 20 wide sits in a column 200 wide
- **THEN** the dot is scaled about its own centre, 10 from the column's start, on Photon, and the web's wrapper is
  `fit-content` wide

#### Scenario: A centred text that fades stays centred

- **WHEN** a text aligned to the centre sits in a `Fade` loop in a column 600 wide
- **THEN** the text is 600 wide on Photon, and the web's wrapper states no width, so it spans the column

#### Scenario: A child that fills

- **WHEN** a loop's child fills its parent's width up to a cap of 200
- **THEN** the web's wrapper is `100%` wide with a `max-width` of 200

#### Scenario: A component that fills

- **WHEN** a loop's child is a component whose box fills its parent on both axes, with nothing inside it
- **THEN** the web's wrapper is `100%` wide and `100%` tall, and the box is as large as Photon lays it out

### Requirement: Loops run in turn and back and forth

A loop SHALL start `phase` of its period ahead, where `phase` is at least 0 and below 1, and with `repeat: Reverse`
SHALL go back and forth. A loop made with `repeat: None`, or with a phase outside that range, SHALL be refused when it
is made.

#### Scenario: Three dots fade in turn

- **WHEN** three `Fade` loops from 0.3 to 1 over 900 ms, with `repeat: Reverse` and phases 0, ⅓ and ⅔, are drawn at 0 ms
  on Photon
- **THEN** the dots are at opacities 0.3, about 0.53 and about 0.77, and the web's wrappers carry delays of 0, -300 and
  -600 ms with `alternate`

#### Scenario: A loop with no repeat is refused

- **WHEN** a `LoopMotion` is made with `repeat: AnimationRepeat.None`
- **THEN** it throws an `ArgumentException` naming `repeat`

### Requirement: A loop moves on the same simulation as a value that animates

On Photon a loop's value SHALL be what a `CurveSimulation` with the loop's `from`, `to`, duration, curve and repeat
answers at the frame's time plus `phase` of the period.

#### Scenario: The loop and the simulation agree

- **WHEN** a `Fade` loop from 0 to 1 over 400 ms, on `Curve.Standard` with `repeat: Reverse` and `phase: 0.25`, is drawn
  at 650 ms, a time at which the curve, the direction and the phase each change the value
- **THEN** its opacity is `new CurveSimulation(0, 1, 400, Curve.Standard, AnimationRepeat.Reverse).X(0.75)`

### Requirement: The web runs a loop on the same curve

On the web a loop SHALL run on its curve's own control points, as `cubic-bezier(x1, y1, x2, y2)`, so that at every time
the value it draws is the value `CurveSimulation` answers on Photon, for every curve the vocabulary exposes.

#### Scenario: Every curve agrees on both targets

- **WHEN** a loop is lowered on each `Curve` the vocabulary exposes, found by reflection, and the `cubic-bezier()` it
  writes is evaluated at sampled times
- **THEN** each value is within the tolerance of `CurveSimulation`'s at the same time, and no curve is outside it

### Requirement: Reduce Motion stills every loop

With Reduce Motion on, a loop SHALL draw its child unmoved, unscaled and opaque, or not at all where `hideAtRest` is
set, on the web and on Photon, from the frame on which the setting changes.

#### Scenario: A pulse under Reduce Motion

- **WHEN** Reduce Motion is on, and a dot sits beside a pulse ring made with `hideAtRest: true`
- **THEN** the dot is drawn and the ring is not, and Photon asks for no frame for the loop

#### Scenario: Three dots under Reduce Motion

- **WHEN** Reduce Motion is turned on while three dots fade in turn in a browser
- **THEN** no loop of the page has an animation left, and each dot computes an opacity of 1
