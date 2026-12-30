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

### Requirement: A Hero flies from the box it left to the box it arrives at

A `Hero(tag, child, motion, path, shuttle, placeholder)` SHALL lay out and draw its child where it stands, and SHALL
add no box of its own: the server SHALL render its child alone. When one commit takes away the Hero showing a tag and
shows another Hero of the same tag at another position (a page navigation on the web, a build that switches screens on
either target), a shuttle SHALL fly from the departed Hero's last box to the arriving Hero's box, on Photon and in the
browser. The in-flight box at a frame SHALL be the arriving Hero's `path` (`FlightPath.Straight` when it is null)
evaluated between the departed box and the destination's box at `x`, where `x` is a `CurveSimulation` from 0 to 1 over
the flight's motion, and the frame at which the simulation is done SHALL draw the arriving Hero in place and no
shuttle.

#### Scenario: A picture flies from a list to its detail

- **WHEN** a screen shows `Hero("photo-7", child)` at the box (16, 100, 48, 48), a build replaces that screen with one
  showing `Hero("photo-7", child, new MotionSpec(200, Curve.Standard))` at (0, 0, 400, 240), and frames are drawn at
  0, 100 and 200 ms after that build
- **THEN** the shuttle is drawn at (16, 100, 48, 48), at `Rect.Lerp` of the two boxes at `Curve.Standard.Ease(0.5)`,
  and not at all at 200 ms, where the arriving Hero is drawn at (0, 0, 400, 240), on Photon and in the browser

#### Scenario: A page navigation flies its picture in a browser

- **WHEN** the dashboard sample's `/gallery` page, whose items wrap their picture in `Hero($"photo-{id}", …)`, is
  pressed on its seventh item, and the router shows `/gallery/7`, whose header is `Hero("photo-7", …)`
- **THEN** a shuttle is drawn over the page between the item's box and the header's for the length of the motion,
  the header is drawn in place when it ends, and going back flies the picture from the header to the item

#### Scenario: The server draws the child alone

- **WHEN** a page holding `Hero("photo-7", Image("/p/7.jpg"))` is rendered on the server
- **THEN** the HTML holds the image's element where a page without the Hero would hold it, with no element and no
  attribute added for the Hero

### Requirement: A flight follows its destination while it moves

A flight SHALL read its destination's box on every frame, and the in-flight box SHALL lerp toward the box read at
that frame.

#### Scenario: The router scrolls after the swap

- **WHEN** a forward navigation shows a destination Hero at y = 900 and the router then scrolls the page to its top,
  moving the destination to y = 0, before the flight's first frame
- **THEN** the flight lands at y = 0, and no frame draws the shuttle past it toward y = 900

#### Scenario: A destination moved mid-flight

- **WHEN** a 200 ms flight's destination moves by 300 points at 100 ms
- **THEN** the frame at 150 ms draws the lerp toward the moved box, and the flight lands on the moved box at 200 ms

### Requirement: Which Heroes fly is decided once, on both targets

`HeroFlights` SHALL be written once in C# and transpiled into the runtime, and SHALL decide the flights of a commit from
its departures and arrivals, by these rules, on Photon and in the browser alike:
- a tag with a departure and no arrival, or an arrival and no departure, SHALL NOT fly, and the arriving Hero SHALL
  be drawn in place at once;
- a tag shown by two Heroes that have a box on one side of the commit SHALL NOT fly, and SHALL be said through
  `DevelopmentNotices`; a Hero whose box is empty SHALL NOT be counted;
- a Hero in a layer that is closed SHALL NOT be counted, though a browser keeps a closed layer's elements on the page:
  the layer opening SHALL be the Hero's arrival and the layer closing its departure, and while a closing layer still
  shows its Hero, that Hero SHALL be drawn transparent for as long as the flight lasts;
- a matched Hero inside another matched Hero SHALL NOT fly on its own, and SHALL be drawn in its outer Hero's picture;
- a Hero whose position stays through the commit SHALL NOT fly, wherever its box moves;
- a commit that takes away the arriving Hero of a flight in progress and shows another Hero of the same tag SHALL start
  the next flight from the box the shuttle is at, and when none arrives, SHALL end the flight at once.

#### Scenario: A tag on one side only

- **WHEN** a build replaces a screen holding `Hero("photo-7", …)` with one holding `Hero("photo-8", …)`
- **THEN** no shuttle is drawn, and the arriving Hero is drawn in place on the first frame

#### Scenario: A tag shown twice on one side

- **WHEN** a commit shows two Heroes tagged "photo-7" with a box each, and takes away one Hero tagged "photo-7"
- **THEN** nothing flies, both are drawn in place, and one development notice is heard, naming "photo-7"

#### Scenario: The arm the browser hides is not counted

- **WHEN** the browser shows a screen inside both arms of an `AdaptiveNode`, so that `Hero("photo-7", …)` is in the
  document twice and the arm that does not fit has no box, and a navigation arrives from a page holding "photo-7"
- **THEN** the shuttle flies to the Hero of the arm that is shown, and no notice is heard

#### Scenario: A Hero in a closed layer

- **WHEN** a page keeps a closed `Overlay` holding `Hero("photo-7", …)`, and shows `Hero("photo-7", …)` outside it
- **THEN** a build that moves the one outside flies it, and no notice is heard
- **WHEN** a build opens the layer and takes the one outside away, and a later build does the opposite
- **THEN** the picture flies into the layer, then out of it, and is drawn once in every frame

#### Scenario: Nested Heroes

- **WHEN** a commit takes away `Hero("card-7", Column(Hero("photo-7", …), …))` and shows `Hero("card-7", …)` holding
  `Hero("photo-7", …)` elsewhere
- **THEN** one shuttle flies, the card's, with the photo inside it
- **WHEN** the arriving side shows `Hero("photo-7", …)` and no "card-7"
- **THEN** the photo's shuttle flies on its own

#### Scenario: A Hero that stays does not fly

- **WHEN** a build grows a text above a `Hero("photo-7", …)` whose position stays, moving its box down by 20 points
- **THEN** nothing flies, and the Hero is drawn at its new box on that frame

#### Scenario: A flight diverted

- **WHEN** a 200 ms flight to the detail is at 100 ms and a build goes back, taking the detail's Hero away and showing
  the list's `Hero("photo-7", …)` again
- **THEN** the next flight starts from the box drawn at 100 ms and ends at the list item's box, with no frame drawing
  the shuttle at the detail's box or at the item's box before its end

#### Scenario: A screen that is built for its room

- **WHEN** a build takes away a list holding `Hero("photo-7", …)` and shows a `LayoutBuilder` that answers
  `Hero("photo-7", …)`
- **THEN** the picture flies from the list's box to the box the builder's Hero has, on Photon and in the browser

#### Scenario: Two trees drawn in one frame

- **WHEN** an `AnimatedBuilder` takes away one `Hero("photo-7", …)` and shows another on a frame that draws a second
  `AnimatedBuilder` of the page too
- **THEN** the picture flies from the box the first Hero had

#### Scenario: The same rules on both sides

- **WHEN** the conformance suite hands `HeroFlights` each of the commits above, in .NET and in the browser
- **THEN** both sides answer the same flights, the same notices and the same in-flight boxes at the same times

### Requirement: A flight draws above the app and takes nothing from the page

During a flight, the arriving Hero SHALL keep its box, its semantics and its input, and SHALL draw nothing at its
place unless its `placeholder` stands there. The default shuttle SHALL be the arriving Hero's drawing taken when the
flight starts, scaled uniformly to cover the in-flight box, centred and clipped to it. That drawing SHALL be the one the page shows: a transform of the Hero's child, or of
what the Hero stands in, SHALL be applied to it once, and it SHALL keep the look its place gave it, that of
a scrolled or collapsed header and that of a control that holds text included. A child that draws no box of its own SHALL be hidden and pictured by what it holds. Where a
target cannot copy what the child runs (a frame, a video), its picture SHALL be the empty room it takes, and SHALL start
nothing. Every shuttle SHALL be drawn above the page and above every overlay layer the page shows, and SHALL take no pointer and be hidden from assistive
technology. A layer that plays its exit SHALL be drawn without the Hero that flies out of it, and a frame whose in-flight
box is empty SHALL draw no shuttle.

#### Scenario: The arriving Hero during the flight

- **WHEN** a flight is at 100 ms
- **THEN** a press inside the arriving Hero's box reaches the arriving Hero's own handlers, a screen reader finds the
  arriving Hero where it stands and no second copy of it, and nothing is drawn at the arriving Hero's box but the page
  behind it

#### Scenario: A wide picture flies into a square

- **WHEN** a picture drawn at 400 × 240 flies to a box of 48 × 48 and its last frame before landing is drawn
- **THEN** the default shuttle is scaled by the same factor on both axes, covers the 48 × 48 box and is clipped to it

#### Scenario: A child drawn at another scale

- **WHEN** the arriving Hero's child is laid out at 400 × 240 under a scale of 0.5, its own or a parent's, and a flight
  to it is drawn on its last frame before landing
- **THEN** the picture is drawn at 200 × 120, as the child is once it has landed

#### Scenario: A field that holds text

- **WHEN** the arriving Hero holds, or stands in, a `Control` whose entry shows text, a box of it states a `Populated`
  border, and a flight to it is drawn
- **THEN** the picture is drawn with that border, as the field at its place is

#### Scenario: A child that draws no box

- **WHEN** the arriving Hero's child is an `InView` around a picture, and a flight to it is at 100 ms
- **THEN** the picture is drawn once, in flight, and not at its place

#### Scenario: A flight out of a panel that fades away

- **WHEN** a build takes away a sheet with an exit motion that holds `Hero("photo-7", …)` and shows `Hero("photo-7", …)`
  on the page, and frames are drawn while the sheet fades
- **THEN** each of them draws the sheet fading without the picture, and the picture once, in flight

#### Scenario: A flight into an open panel

- **WHEN** the arriving Hero is inside an overlay layer the page opened (a sheet, a dialog)
- **THEN** the shuttle is drawn above that layer for the whole flight

#### Scenario: A panel that opens during the flight

- **WHEN** a menu opens while the browser draws a flight, and the browser raises the menu over the page
- **THEN** the shuttle is drawn above the menu, and a panel open inside a Hero is in no picture of that Hero

### Requirement: Reduce Motion replaces a flight with a fade

With Reduce Motion on, a matched tag SHALL NOT move: no shuttle and no placeholder SHALL be built or drawn, and the
arriving Hero SHALL fade in at its own box over `Motion.ReducedCrossfadeMs`. Reduce Motion turned on during a flight
SHALL take the shuttle away from the next frame, the placeholder SHALL give way to the child, and the arriving Hero
SHALL finish fading in at its own box.

#### Scenario: A flight under Reduce Motion

- **WHEN** Reduce Motion is on and a build replaces the list with a detail whose Hero has a shuttle builder and a
  placeholder builder, and frames are drawn at 0, 60 and 120 ms
- **THEN** neither builder is called, no shuttle is drawn, and the arriving Hero is drawn at its own box at opacity
  0, one half and 1, on Photon and in the browser

#### Scenario: Reduce Motion turned on mid-flight

- **WHEN** a 300 ms flight is at 100 ms and Reduce Motion is turned on before the frame at 110 ms
- **THEN** the frame at 110 ms draws no shuttle, and the arriving Hero's child is drawn at its own box

### Requirement: The flight's motion is a role of the theme

`Motion.Flight` SHALL be the handoff's flight role, `new MotionSpec(Motion.SlowMs, Curve.Standard)`, published as
`motion.roles.flight` in `docs/design/tokens.json` and compared with it by `HandoffTokenPinTests`. `IAppTheme.MotionRoles`
SHALL never be null, and SHALL default to `MotionRoles.Default`, whose `Flight` is `Motion.Flight`. `PhotonTheme` SHALL
answer the handoff's role and `MaterialTheme` SHALL answer Material 3's, `new MotionSpec(500, Curve.Standard)`. A flight
SHALL run on the arriving Hero's `motion` when it is given, else on the flight role of the theme in force where the
arriving Hero stands, on Photon and in the browser, and the browser SHALL receive the theme's
role through the theme bridge.

#### Scenario: The handoff's theme flies in 300 ms

- **WHEN** an app themed with `PhotonTheme` flies a Hero with no `motion`, and frames are drawn at 0, 150 and 300 ms
- **THEN** the shuttle is at the departed box, at the path's box for `Curve.Standard.Ease(0.5)`, and gone at 300 ms,
  where the arriving Hero is drawn in place

#### Scenario: Material's theme flies in 500 ms

- **WHEN** the same app is themed with `MaterialTheme.Instance`, after a hydration in the browser and on Photon
- **THEN** the frame at 300 ms still draws the shuttle, at the path's box for `Curve.Standard.Ease(0.6)`, and the
  flight lands at 500 ms

#### Scenario: A Hero's own motion wins

- **WHEN** an app themed with `MaterialTheme.Instance` flies a Hero whose `motion` is `new MotionSpec(200, Curve.Standard)`
- **THEN** the flight lands at 200 ms

#### Scenario: The handoff publishes the role

- **WHEN** `HandoffTokenPinTests` reads `motion.roles.flight` in `docs/design/tokens.json`
- **THEN** it compares its milliseconds with `Motion.Flight.DurationMs`, and fails naming the role when either side
  changes alone or when the handoff stops publishing it

### Requirement: A flight follows its path

`FlightPath.At` SHALL take `t` as a `double` and narrow it to a single once, where it meets the rect.
`FlightPath.Straight` SHALL answer `Rect.Lerp(begin, end, (float)t)`. `FlightPath.Arc` SHALL answer Flutter's
`MaterialRectArcTween` rule: the diagonal whose direction projects most on the vector between the two boxes' centres
is chosen, each of its two corners moves along its own arc (straight when it moves 2 points or less on either axis), and
the box at `t` is the rectangle the two corners span, computed in double and rounded to single once per number, with
`t = 0` and `t = 1` answering the ends exactly. Both SHALL be written once in C# and answer the same in the browser. A
path that throws SHALL be reported once, and its flight SHALL go on along `FlightPath.Straight` and land.

#### Scenario: The two paths at their middle

- **WHEN** `FlightPath.Straight.At` and `FlightPath.Arc.At` are evaluated from `new Rect(16, 400, 48, 48)` to
  `new Rect(200, 40, 160, 120)` at `t = 0.5`, in .NET and in the browser
- **THEN** `Straight` answers `(108, 220, 104, 84)` and `Arc` answers `(150.07317, 273.0322, 126.425446, 57.84789)` on
  both sides

#### Scenario: A path that throws

- **WHEN** the arriving Hero's path throws on a frame of a 200 ms flight
- **THEN** the failure is heard once, that frame and the ones after it draw the shuttle on the straight path, and the
  arriving Hero is drawn in place at 200 ms, on Photon and in the browser

#### Scenario: A Hero flies on the arc

- **WHEN** the scenario's two boxes are a departed and an arriving Hero with `path: FlightPath.Arc` and
  `motion: new MotionSpec(200, Curve.Standard)`, and the frame at the time where `Curve.Standard` eases to 0.5 is drawn
- **THEN** the shuttle is drawn at `(150.07317, 273.0322, 126.425446, 57.84789)` on Photon and in the browser

### Requirement: A shuttle builder draws the flight

A Hero's `shuttle` builder SHALL be called on every frame of a flight with a `HeroShuttle` holding the eased progress,
the in-flight box's size, and the departed and arriving children as nodes that draw their pictures, and its answer
SHALL be laid out at the in-flight box's size, at the in-flight box, in the page's own window: an `AdaptiveNode` in it
SHALL choose the arm the window's width chooses. The arriving Hero's builder SHALL be used, else the
departed Hero's, else `shuttle => shuttle.To`. Each frame SHALL rebuild the builder's subtree alone, on Photon at layout
and in the browser on the frame ticker, and SHALL build no component of the page.

#### Scenario: What a shuttle builder is handed

- **WHEN** a 200 ms flight on `Curve.Standard` from a 48 × 48 box to a 400 × 240 box has a shuttle builder that records
  what it is handed, and frames are drawn at 0, 100 and 200 ms
- **THEN** it is handed progress 0 and size 48 × 48, then `Curve.Standard.Ease(0.5)` and the lerped size, and it is not
  called at 200 ms, on Photon and in the browser

#### Scenario: A crossfade written by the app

- **WHEN** the builder answers a `Stack` of two filling `Box`es, `From` under `BoxStyle.Opacity = 1 - Progress` and
  `To` under `BoxStyle.Opacity = Progress`
- **THEN** the frame at 0 ms draws the departed Hero's picture alone, and the frame before the landing draws mostly the
  arriving one, both covering the in-flight box

#### Scenario: An adaptive answer

- **WHEN** a window 1280 wide flies a Hero through boxes narrower than 600, and its builder answers an `AdaptiveNode`
- **THEN** every frame draws the arm of a window 1280 wide

#### Scenario: An answer that needs its room

- **WHEN** a shuttle or a placeholder answers a `Canvas`, or a `LayoutBuilder` that answers the departed Hero's picture
- **THEN** the first frame that shows the answer shows the canvas painted, and the picture in the room the builder was
  told, on Photon and in the browser

#### Scenario: The departed Hero's builder when the arriving one has none

- **WHEN** only the departed Hero has a shuttle builder
- **THEN** that builder draws the flight

#### Scenario: A builder that throws

- **WHEN** a shuttle builder throws on one of the flight's frames
- **THEN** the failure is reported, the flight goes on with the arriving Hero's picture and lands, and nothing else on the
  page is lost

### Requirement: A placeholder stands at the arriving Hero's place

A Hero's `placeholder` builder SHALL be called once when a flight to it starts, with a `HeroPlaceholder` holding the
Hero's size and a node that draws its child's picture, and its answer SHALL be drawn at the Hero's place, in the page's
own paint order, laid out at the Hero's box and cut by the boxes that cut the Hero, until the flight lands. The answer SHALL take no pointer and be hidden from
assistive technology. With a builder or without one, the child SHALL stay mounted at its place for the whole flight,
drawn transparent, keeping its state, its semantics and its input. The size handed SHALL be the one the Hero is laid out
at, whatever scales it. A placeholder that cannot be built or drawn SHALL be reported and left out, and the flight SHALL
go on and land.

#### Scenario: A placeholder during the flight

- **WHEN** a Hero of 400 × 240 has `placeholder: p => Box(new BoxStyle { Width = p.Size.Width, Height = p.Size.Height,
  Background = theme.SurfaceSubtle })`, and a flight to it is drawn at 100 and 200 ms of 200
- **THEN** at 100 ms its place shows the subtle box of 400 × 240 and not the child, and at 200 ms the child, on Photon
  and in the browser, and the placeholder builder was called once

#### Scenario: A placeholder that cannot be drawn

- **WHEN** a flight starts to a Hero whose placeholder's answer throws as it is drawn
- **THEN** the failure is reported, the shuttle flies with nothing at the Hero's place, and the arriving Hero is drawn in
  place when it lands

#### Scenario: The child keeps its state under a placeholder

- **WHEN** the arriving Hero's child is a component with state of its own, its Hero has a `placeholder` that does not
  use the child, and the flight starts and lands
- **THEN** the component was mounted once and never told it left, a press at its place during the flight reaches it, and
  a screen reader finds it there

#### Scenario: What the page draws over the Hero stays over the placeholder

- **WHEN** a `Stack` holds the arriving Hero and a button above it, and a flight to the Hero with a `placeholder` is at
  100 ms
- **THEN** the button is drawn over the placeholder

#### Scenario: A placeholder in a box that clips

- **WHEN** the arriving Hero, 480 tall, stands in a `ScrollView` or a `Box` that clips, 100 tall, and a flight to it with
  a `placeholder` is at 100 ms
- **THEN** the placeholder is seen in those 100 alone, on Photon and in the browser

#### Scenario: The page renders during a flight

- **WHEN** the component that holds the arriving Hero and what stands after it sets its state while a placeholder is drawn
- **THEN** the page's own children are the ones the build names, in their order, and the placeholder is still drawn at
  the Hero's place

#### Scenario: No placeholder

- **WHEN** a flight to a Hero with no placeholder builder is at 100 ms
- **THEN** the Hero's child is laid out at its place, drawn at opacity 0, and found by a screen reader there

### Requirement: A rect lerps as .NET computes it

`Rect.Lerp(a, b, t)` SHALL answer `a + (b - a) * t` for each of `X`, `Y`, `Width` and `Height`, each operation rounded to
a single as .NET computes it, and the browser's twin SHALL answer the same value.

#### Scenario: A lerp that rounding tells apart

- **WHEN** `Rect.Lerp(new Rect(656.125f, 0, 0, 0), new Rect(1487.5f, 0, 0, 0), 0.638233662f).X` is evaluated in .NET
  and in the browser
- **THEN** both answer `1186.7366f`, and not `1186.73645f`, which a twin computing in double and rounding once answers
