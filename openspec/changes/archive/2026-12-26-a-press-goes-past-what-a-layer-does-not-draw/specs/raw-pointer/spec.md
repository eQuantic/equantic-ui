## MODIFIED Requirements

### Requirement: A listener hears the raw pointer over any subtree

A `Listener` SHALL report the pointer over the node it wraps to `OnPointerDown`, `OnPointerMove`,
`OnPointerUp`, `OnPointerCancel`, `OnPointerHover` and `OnPointerScroll`, each with a `PointerEvent` whose
`Position` is relative to the listener's top-left corner, whose `Kind` is the device, whose `Buttons` are the
buttons held (none on an up and on a hover), and whose `Modifiers` are the keys held. A pointer that went down
on a listener SHALL be reported to it until its up or its cancel, wherever it moves. Hover SHALL be reported
for a mouse or a pen moving with nothing pressed, and never for a finger. A scroll SHALL carry its
`ScrollDelta` in dp toward the content's end. A listener SHALL take nothing from what it wraps: a control
inside it still presses and a scroll view inside it still scrolls. On the web the browser drags a picture or a
link by itself, which cancels the pointer: an `Opaque` listener, and one that holds the pointer, SHALL keep it
from a press they hear, and any other SHALL leave it to the browser.

#### Scenario: A press, a drag outside and a release

- **WHEN** a mouse presses the primary button 10 px right of a listener's left edge and 6 px below its top,
  moves 200 px to the right, past the listener's edge, and releases
- **THEN** the listener hears a down at (10, 6) with the primary button, a move at (210, 6) with the primary
  button, and an up at (210, 6) with no button

#### Scenario: A button inside a listener

- **WHEN** a `Pressable` inside a listener is clicked
- **THEN** the listener hears the down and the up, and the `Pressable` is pressed

#### Scenario: A finger does not hover

- **WHEN** a finger moves over a listener without touching it first, which no touch screen reports, and a
  mouse then moves over it with nothing pressed
- **THEN** the listener hears one hover, the mouse's

#### Scenario: A picture under an opaque listener

- **WHEN** on the web a mouse presses a picture that an `Opaque` listener wraps, moves 60 px and releases
- **THEN** the listener hears the down, the moves and the up, and no cancel
