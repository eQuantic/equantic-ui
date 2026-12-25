## ADDED Requirements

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

## MODIFIED Requirements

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
