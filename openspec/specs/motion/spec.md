# motion Specification

## Purpose
How a value moves over time, written once for every target: the simulations a run follows (`Simulation`,
`CurveSimulation`), the run a node keeps (`ValueAnimation`), and `AnimatedBuilder`, whose build reads the value on its
way to a target, on the web and on Photon, with Reduce Motion honoured.

## Requirements

### Requirement: A build reads a value that animates

`AnimatedBuilder` SHALL hand its builder a value that moves toward its `value` on every frame, on the web and on Photon,
on the curve and duration of its `motion` (`Motion.State` by default). It SHALL start at `from` when it first appears,
and at `value` when `from` is null. Each frame SHALL rebuild the builder's subtree alone, and SHALL build no component
around it.

#### Scenario: A value moves on its curve

- **WHEN** an `AnimatedBuilder` appears with `from: 0`, `value: 1` and `motion: new MotionSpec(200, Curve.Standard)`,
  and its frames are drawn at 0, 100 and 200 ms
- **THEN** its builder is handed 0, the standard curve's eased value at one half, and 1, on Photon and in the browser

#### Scenario: Nothing moves on arrival without `from`

- **WHEN** an `AnimatedBuilder` appears with `value: 0.4` and no `from`
- **THEN** its first frame hands the builder 0.4, and no frame after it asks to be drawn for the node

#### Scenario: The server draws the arrival value

- **WHEN** a page whose `AnimatedBuilder` has `from: 0` and `value: 1` is rendered on the server
- **THEN** the HTML holds the builder's subtree for 0, and the browser adopts it and moves on from 0

### Requirement: A new target starts from where the value is

When a build hands an `AnimatedBuilder` a different `value`, it SHALL start a new run from the current position, over the
full duration of its `motion`. A build that hands the same `value` SHALL leave the run as it is.

#### Scenario: A curve retargets mid-run

- **WHEN** a run from 0 to 1 over 200 ms is at 0.5 and a build hands it `value: 0`
- **THEN** the next frames move from 0.5 to 0 over 200 ms, and never jump to 1 or to 0

#### Scenario: The same target changes nothing

- **WHEN** a run from 0 to 1 over 200 ms is at 0.5 and a build hands it `value: 1` again
- **THEN** the run goes on as it was and reaches 1 at 200 ms

### Requirement: A run repeats and ends as asked

With `repeat: Restart` or `Reverse`, an `AnimatedBuilder` SHALL move from `from` to `value` again without end, from the
start or back and forth. A repeat SHALL need a `from`, and a node that asks for one without it SHALL be refused when it
is made. A repeat with nothing to move, a `from` at its `value` or a motion of no duration, SHALL ask for no frame after
the one that draws its `value`. A run that comes to rest SHALL tell `onEnd` once, after the frame that
drew the resting value, or in the frame after the render of the page that drew it.

#### Scenario: A restarting run loops

- **WHEN** an `AnimatedBuilder` with `from: 0`, `value: 1`, `motion: new MotionSpec(100, Curve.Standard)` and
  `repeat: Restart` is drawn at 50 and 150 ms
- **THEN** the builder is handed the same value at both times

#### Scenario: A repeat with no `from` is refused

- **WHEN** an `AnimatedBuilder` is made with `repeat: Reverse` and no `from`
- **THEN** it throws an `ArgumentException` naming `from`, and the browser's node refuses it as well

#### Scenario: A repeat with nothing to move asks for no frame

- **WHEN** an `AnimatedBuilder` with `from: 1`, `value: 1` and `repeat: Restart` is drawn at 0 and 50 ms
- **THEN** its builder is handed 1, and the host asks for no frame after it

#### Scenario: `onEnd` is told once

- **WHEN** a run from 0 to 1 over 200 ms is drawn at 100, 200 and 300 ms
- **THEN** `onEnd` is told once, after the frame at 200 ms

#### Scenario: A render draws the resting value

- **WHEN** a run over 200 ms is drawn at 190 ms, the page renders at 203 ms, and a frame is drawn at 206 ms
- **THEN** `onEnd` is told once, in the frame at 206 ms, and no frame is asked for after it

### Requirement: Reduce Motion draws the target at once

With Reduce Motion on, an `AnimatedBuilder` SHALL hand its builder its `value` on the first frame of every run, ignore
`from`, hold a repeating run at `value`, and tell `onEnd` on that frame. Reduce Motion turned on while a value moves
SHALL bring it to its `value` from the next frame, on Photon and in the browser, with no build of the component above.

#### Scenario: A run under Reduce Motion

- **WHEN** Reduce Motion is on, and an `AnimatedBuilder` appears with `from: 0` and `value: 1`
- **THEN** its builder is handed 1 on its first frame, on Photon and in the browser, and `onEnd` is told after it

#### Scenario: Reduce Motion turned on mid-run

- **WHEN** a run from 0 to 1 over 200 ms is drawn at 50 ms, and Reduce Motion is turned on before the frame at 60 ms
- **THEN** its builder is handed 1 at 60 ms, `onEnd` is told after it, and no frame is asked for after it

### Requirement: Simulations answer the same on both targets

`Simulation` SHALL answer a position (`X`), a velocity (`Dx`) and whether it is done (`IsDone`) at a time in seconds.
`CurveSimulation` SHALL be written once in C#, and the browser's transpiled twin SHALL answer the same numbers as .NET for
the same arguments. `CurveEvaluator` SHALL answer in the browser as it does in .NET.

#### Scenario: A curve simulation, both sides

- **WHEN** `new CurveSimulation(0, 1, 200, Curve.Standard, AnimationRepeat.None)` is asked `X(0.05)`, `Dx(0.05)` and
  `IsDone(0.2)` in .NET and in the browser
- **THEN** both sides answer the same three values

#### Scenario: A curve's eased value, both sides

- **WHEN** `Curve.Standard.Ease(0.3)` is evaluated in .NET and in the browser
- **THEN** both sides answer the same number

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

### Requirement: What moves does not depend on how long the window has been open

On Photon the frame's time SHALL keep its precision however long the window has been open: a transition, a presence, a
loop, a scroll that glides and a frame ticker SHALL draw the same values on a window open for days as on one that has
just opened. `FrameTick.TimeMs` SHALL be a `double` of milliseconds, and `FrameTick.DeltaMs` the time since the
subscriber's last frame.

#### Scenario: A window open for 200 hours

- **WHEN** a bar's weight changes from 300 to 800 on a window open for 200 hours, and its frames are drawn 16.667 ms apart
- **THEN** each frame draws the width that the same frame draws on a window that has just opened, within 0.001 dp

#### Scenario: A ticker after 200 hours

- **WHEN** a component subscribed to `IFrameTicker` hears 12 frames 16.667 ms apart on a window open for 200 hours
- **THEN** each `DeltaMs` after the first is 16.667, within 0.001

### Requirement: Reduce Motion draws a transition's new value at once

With Reduce Motion on, a transition that the SDK writes SHALL take no time and wait for no delay, for every channel,
colour included, on the web and on Photon. In a browser it SHALL follow the setting on the page that is open, both ways,
with no render, and the server SHALL write the same bytes whatever the person chose. A `transition` that a page writes
itself through `HtmlElement` SHALL stay as it was written.

#### Scenario: A page under Reduce Motion

- **WHEN** a browser that prefers reduced motion opens a page whose boxes carry a `Transition`, a progress bar and a
  draggable
- **THEN** the computed `transition-duration` and `transition-delay` of every one of them are 0

#### Scenario: The setting changes with the page open

- **WHEN** Reduce Motion is turned on, and then off, with that page open
- **THEN** the transitions take no time while it is on, and their own time after it is off

#### Scenario: A delay goes with the duration

- **WHEN** a box carries `new TransitionSpec(StyleChannels.Opacity, 100, 40)` and Reduce Motion is on
- **THEN** its new opacity is drawn at once, on Photon and in a browser

#### Scenario: A page's own transition

- **WHEN** an element of a page declares `transition: opacity 300ms ease-out` itself and Reduce Motion is on
- **THEN** its computed `transition-duration` is 0.3s

### Requirement: A frame of an animated builder leaves what a render of the page leaves

In the browser, a frame an `AnimatedBuilder` draws SHALL leave the page as a render of the page at that value would: what
stands around the builder SHALL keep what it did to the builder's subtree, what the subtree declares SHALL be settled
once the frame is written, the shortcuts it declares SHALL replace the ones it declared before, and its components SHALL
hear `OnMount` and `OnUnmount` when they arrive and leave. A frame SHALL build no component above the builder. When what
stands around the builder has to act on it differently, the page SHALL lower what is above with the builder, before the
browser paints the frame.

#### Scenario: A field beside its label

- **WHEN** a builder that draws a text field stands beside a label, and frames are drawn at 100 and 150 ms of a 200 ms run
- **THEN** the field is named by the label after each of them, and the page's DOM is the DOM a render leaves

#### Scenario: A field that appears in a frame

- **WHEN** the builder beside a label starts to draw a text field in the frame at 100 ms
- **THEN** the field is named by the label in that frame, and no component of the page was built

#### Scenario: A label that changes places in a frame

- **WHEN** a builder beside a text field draws a label and then a box, and from the frame at 100 ms the box and then the
  label
- **THEN** the field is named by the label before and after

#### Scenario: A builder inside another

- **WHEN** a builder shows a second one from 100 ms on, and in a later frame the second draws one more text
- **THEN** the text is on the page once, and the second builder's `onEnd` is told after its resting value is on screen

#### Scenario: A box in a control

- **WHEN** a builder inside a control draws a box whose width moves
- **THEN** the box keeps the lift the control gives it, and its hover answers the control's

#### Scenario: A scroller whose button leaves in a frame

- **WHEN** a builder in a scroll view draws a button, and from the frame at 100 ms a text
- **THEN** the scroll view takes a Tab stop of its own in that frame

#### Scenario: A canvas in the builder

- **WHEN** a builder draws a canvas that fills its box, with a circle whose radius is the value
- **THEN** each frame paints the circle at its own radius

#### Scenario: What first appears in a frame

- **WHEN** a frame draws a layout builder, or an element that reports when it is in view, for the first time
- **THEN** the layout builder is told its room and draws, and the element is watched

#### Scenario: A dialog that opens and closes in a frame

- **WHEN** a frame draws a modal overlay, and a later one draws none
- **THEN** the focus moves into the overlay, and back to the control that had it

#### Scenario: The focus a run's end asks for

- **WHEN** a run's `onEnd` calls `SetState` and asks for the focus of a control that the render it asked for draws in
  another place
- **THEN** the control has the focus once that render is written

#### Scenario: A shortcut in the builder

- **WHEN** a builder draws a shortcut, and two frames are drawn
- **THEN** the chord answers with the handler of the last frame, and it is bound once

#### Scenario: A component in the builder

- **WHEN** a frame draws a component for the first time, and a later one no longer draws it, or closes the panel it is in
- **THEN** it hears `OnMount` once in the first, and `OnUnmount` once in the second
