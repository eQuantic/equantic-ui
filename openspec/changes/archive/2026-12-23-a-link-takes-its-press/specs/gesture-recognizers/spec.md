## MODIFIED Requirements

### Requirement: The SDK's gestures are members of the arena

A `Pressable`'s press, a link's, a `Draggable`, a `DragDismiss`, a `Sortable`'s pick-up, a `ContextTarget`'s finger
hold, a scroll view's pan and a table viewport's pan SHALL each join the arena of a pointer they arm for. Each SHALL
keep its own arming: a press SHALL never accept before the up and SHALL win only as the first member at the
sweep; a drag, a sort and a pan SHALL accept when they arm, a context hold when its menu is asked. A built-in
that is rejected SHALL drop what it armed, and a press that lost SHALL press nothing and follow no link. A link's
press is the press of a `Link`, or of a run of text that links, that no control inside it took. Where a recognizer takes
the pointer, a disabled `Pressable` inside a link SHALL keep the tap from the link, which SHALL NOT be followed. A
secondary button's down SHALL be no press. In a browser a middle button's down on a link SHALL be a press of it, and one
that lost SHALL open no tab. Where no recognizer takes a pointer, every built-in SHALL resolve as it does with no
detector on the page. A field, a code surface and a sheet surface SHALL NOT join the arena: they keep the press they
take.

#### Scenario: A hold takes a button's press

- **WHEN** a finger holds a `Button` inside a detector whose recognizer accepts at 500 ms, and lifts after
  700 ms without moving
- **THEN** the recognizer hears `AcceptGesture`, and the button's `OnPressed` does not run, on the web and on
  Photon

#### Scenario: A hold takes a link's press

- **WHEN** a pointer holds a `Link`, or a run that links, inside a detector whose recognizer accepts at 500 ms, and
  lifts after 600 ms without moving
- **THEN** the recognizer hears `AcceptGesture`, and the page the link names does not open, on the web and on Photon

#### Scenario: A tap on a link inside a detector

- **WHEN** the same link is tapped, and the recognizer has asked for nothing
- **THEN** the link is the first member, so it is followed and the recognizer hears `RejectGesture`

#### Scenario: A tap on a detector inside a link

- **WHEN** a detector whose recognizer never asks for the pointer stands inside a `Link`, and is tapped
- **THEN** the recognizer is the first member, so it hears `AcceptGesture` and the link is not followed

#### Scenario: A tap on a disabled control of a link inside a detector

- **WHEN** a disabled `Pressable` inside a `Link` is tapped, and a recognizer around the link asks for nothing
- **THEN** the recognizer hears `AcceptGesture` and the link is not followed, on the web and on Photon

#### Scenario: A secondary click on a link inside a detector

- **WHEN** a link inside a detector is clicked with the secondary button, and the recognizer allows it
- **THEN** the recognizer is the pointer's only member and hears `AcceptGesture`

#### Scenario: A drag that arms first takes the pointer from a recognizer

- **WHEN** a `Draggable` inside a detector whose recognizer waits 500 ms is dragged 40 px along its axis at once
- **THEN** the draggable moves and reports, and the recognizer hears `RejectGesture` before its deadline,
  whose `DidExceedDeadline` never runs

#### Scenario: Nothing changes without a recognizer

- **WHEN** a `Pressable` inside a scroll view, with no detector anywhere, is tapped, and then swiped 80 px
  along the scroll's axis
- **THEN** the tap presses it and the swipe scrolls the view and presses nothing, as before this change

### Requirement: A lost press's click guard leaves with its click or the arena

On the web, the `click` the browser fires after the up of a press that lost its arena SHALL reach nothing: not that press, not the app's router, and, when the pointer came up beside the press, not what holds both ends of the click. The guard that stops it SHALL be owned by the arena's controller. The guard SHALL go, timer and listener, when it stops that click, and at once when the controller is reset, an ended arena's guard included. Otherwise it SHALL go 50 ms after the arena ends. No timer of it SHALL be left once the controller was reset.

#### Scenario: The click of a press that lost

- **WHEN** a recognizer takes a pointer from a button under it, the pointer lifts, and the browser clicks the button
- **THEN** the button is not pressed, and the guard goes with its timer

#### Scenario: The click of a link that lost

- **WHEN** a recognizer takes a pointer from a link to one of the app's own routes, and the pointer lifts on it
- **THEN** the router opens nothing, and the address stays as it was

#### Scenario: A lost press that comes up beside the link

- **WHEN** a `Pressable` card holds a link, a recognizer around the card takes the pointer that went down on the link, and
  the pointer lifts on the card beside the link
- **THEN** the card's `OnPressed` does not run

#### Scenario: The arena is reset after the press ended

- **WHEN** a recognizer takes a pointer from a button under it, the pointer lifts, and the arena's controller is reset before any click
- **THEN** no timer of the guard is left, and a click on the button afterwards presses it
