# raw-pointer Specification

## Purpose
Any subtree hears the raw pointer, in its own coordinates and on every target, and the app chooses where a
listener is hit by Flutter's rule, which the web and Photon both run.

## Requirements

### Requirement: A listener hears the raw pointer over any subtree

A `Listener` SHALL report the pointer over the node it wraps to `OnPointerDown`, `OnPointerMove`,
`OnPointerUp`, `OnPointerCancel`, `OnPointerHover` and `OnPointerScroll`, each with a `PointerEvent` whose
`Position` is relative to the listener's top-left corner, whose `Kind` is the device, whose `Buttons` are the
buttons held (none on an up and on a hover), and whose `Modifiers` are the keys held. A pointer that went down
on a listener SHALL be reported to it until its up or its cancel, wherever it moves. Hover SHALL be reported
for a mouse or a pen moving with nothing pressed, and never for a finger. A scroll SHALL carry its
`ScrollDelta` in dp toward the content's end. A listener SHALL take nothing from what it wraps: a control
inside it still presses and a scroll view inside it still scrolls.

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

### Requirement: An app chooses how a listener is hit

`Listener.Behavior` SHALL decide where the listener hears a pointer, as Flutter's `HitTestBehavior` does.
`DeferToChild` SHALL hear only where its child is hit: where the pointer lands on something the child draws (a
text, an icon, an image, a vector, a canvas, a box with a fill, a border or a shadow) or on something in it
that answers the pointer (a control, a field, a scroll view, an `Opaque` listener). `Opaque` SHALL hear
anywhere in its box and SHALL hide the listeners behind it. `Translucent` SHALL hear anywhere in its box and
SHALL let the listeners behind it hear as well. Listeners that hear the same pointer SHALL be told innermost
and topmost first. The rule SHALL be the same on the web and on Photon, and both targets SHALL run the same
cases.

#### Scenario: The gap of a column

- **WHEN** a listener wraps a column of two texts with a gap between them, and the pointer goes down in the
  gap
- **THEN** a `DeferToChild` listener hears nothing, and an `Opaque` or a `Translucent` one hears the down

#### Scenario: Two listeners in a stack

- **WHEN** two listeners fill the same stack, the upper one wrapping a box that draws nothing, and the
  pointer goes down on them
- **THEN** with the upper one `Translucent` both hear the down, upper first; with it `Opaque` only the upper
  one hears it; and with it `DeferToChild` only the lower one hears it

### Requirement: Photon hears every phase its shells deliver

The Photon host SHALL report a listener's down, move, up and cancel from the presses, moves and cancels its
shells deliver, its hover from a mouse's moves, its scroll from `ScrollBy`, and a secondary click from
`ContextRequest` as a down and an up with the secondary button, with the same rule and the same positions the
web reports. A frame with no listener SHALL record nothing for it.

#### Scenario: A secondary click on Photon

- **WHEN** a shell reports a secondary click over a listener
- **THEN** the listener hears a down with the secondary button, then an up with no button, at the click's
  point in its box

### Requirement: A canvas that follows a drag keeps a finger's drag

A `Canvas` whose handlers follow a drag, an `OnPointerDown` and an `OnPointerMove`, SHALL write
`touch-action: none` beside `pointer-events: auto`, on both web producers, so a finger's drag reaches its
handlers instead of scrolling the page. A canvas that only hovers (an `OnPointerMove` without a press),
one that only takes a press, and one with no handler SHALL write no `touch-action`, so the page still
scrolls across them.

#### Scenario: A frame editor on a phone

- **WHEN** a page draws a `Canvas` with `OnPointerDown` and `OnPointerMove`
- **THEN** its element carries `touch-action: none`, and the C# and the runtime's lowering write the
  same atomic classes

#### Scenario: A chart's tooltip

- **WHEN** a page draws a `BarChart`, whose canvas listens to `OnPointerMove` and `OnPointerLeave`
- **THEN** its element carries no `touch-action`, and a finger's drag across the chart scrolls the page

#### Scenario: A canvas that only takes a press, or only draws

- **WHEN** a page draws a `Canvas` with only `OnPointerDown`, or with no handler
- **THEN** its element carries no `touch-action`

### Requirement: A press on Windows ends whatever takes the mouse from it

The Windows shell SHALL end a press whose mouse capture something else takes before the button is released, or whose
mode the system cancels, by telling the host a cancel, so that the listeners, the pressed control, the drag and the
recognizers following it hear it end, as a touch the platform takes away ends on iOS and Android. A release in the
window SHALL end its press with an up and never with a cancel, though giving up the capture itself tells the window the
capture changed.

#### Scenario: Another window takes the capture mid-press

- **WHEN** the left button goes down over a listener, and another window takes the mouse capture before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: The system cancels the mode

- **WHEN** the left button goes down over a listener, and the window is sent `WM_CANCELMODE` before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: A release in the window

- **WHEN** the left button goes down over a listener and is released in the window
- **THEN** the listener hears the down, then an up, and no cancel
