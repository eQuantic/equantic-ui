## MODIFIED Requirements

### Requirement: An app chooses how a listener is hit

`Listener.Behavior` SHALL decide where the listener hears a pointer, as Flutter's `HitTestBehavior` does.
`DeferToChild` SHALL hear only where its child is hit: where the pointer lands on something the child draws (a
text, an icon, an image, a vector, a canvas, a box with a fill, a border or a shadow) or on something in it
that answers the pointer (a control, a field, a scroll view, an `Opaque` listener). `Opaque` SHALL hear
anywhere in its box and SHALL hide the listeners behind it. `Translucent` SHALL hear anywhere in its box and
SHALL let the listeners behind it hear as well. Listeners that hear the same pointer SHALL be told innermost
and topmost first. The rule SHALL be the same on the web and on Photon, and both targets SHALL run the same
cases. A listener SHALL take no press, drag or scroll from what it holds, whatever its behaviour, and an `Opaque` one
SHALL keep them from what it stands over, a control or a scroll view, on both targets.

#### Scenario: The gap of a column

- **WHEN** a listener wraps a column of two texts with a gap between them, and the pointer goes down in the
  gap
- **THEN** a `DeferToChild` listener hears nothing, and an `Opaque` or a `Translucent` one hears the down

#### Scenario: Two listeners in a stack

- **WHEN** two listeners fill the same stack, the upper one wrapping a box that draws nothing, and the
  pointer goes down on them
- **THEN** with the upper one `Translucent` both hear the down, upper first; with it `Opaque` only the upper
  one hears it; and with it `DeferToChild` only the lower one hears it

#### Scenario: A listener over a button

- **WHEN** a listener that wraps a box that draws nothing stands over a button, and the button is pressed through it
- **THEN** the button does not run where the listener is `Opaque`, on both targets, and on Photon it runs where it is
  `Translucent` or `DeferToChild` (on the web the listener's box still takes the press, #3004)

### Requirement: Photon hears every phase its shells deliver

The Photon host SHALL report a listener's down, move, up and cancel from the presses, moves and cancels its
shells deliver, its hover from a mouse's moves, its scroll from `ScrollBy`, and a secondary click from
`ContextRequest` as a down and an up with the secondary button, with the same rule and the same positions the
web reports. Each event SHALL carry its pointer's id, and a move's `Delta` SHALL be measured from the same
pointer's previous event. A press of a pointer that is still
followed SHALL first end the followed one with a cancel, where it was last, with the keys held as the new press went
down, before it is heard. A secondary click is a second button of the followed press, not a new press, and SHALL
leave it followed.

#### Scenario: A secondary click on Photon

- **WHEN** a shell reports a secondary click over a listener
- **THEN** the listener hears a down with the secondary button, then an up with no button, at the click's
  point in its box

#### Scenario: A second press while one is followed

- **WHEN** a press goes down on one listener and moves, and a second press of the same pointer goes down on another
  listener with no up between them
- **THEN** the first listener hears its down, its move and a cancel where the move left it, before the second listener
  hears its down

#### Scenario: Two fingers on one listener

- **WHEN** two fingers go down on one listener, and move in turn
- **THEN** the listener hears both downs and each move with the id of its finger, and each `Delta` is that finger's own
