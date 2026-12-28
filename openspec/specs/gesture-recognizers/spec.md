# gesture-recognizers Specification

## Purpose
How an app writes a gesture the catalog does not ship (a `GestureRecognizer` of its own, hosted by a
`RawGestureDetector` through a `GestureRecognizerFactoryWithHandlers<T>`), how a recognizer outlives a rebuild,
and how every pointer is decided in one arena whose members are the app's recognizers and the SDK's own
gestures, written once in C# and answered the same on Photon and, transpiled, in the browser, where the
browser's own scroll is a member the arena can forestall but never overrule.

## Requirements

### Requirement: An app writes its own gesture recognizer in C#

An app SHALL write a gesture recognizer as a C# class deriving from `GestureRecognizer`, and SHALL host it over
any node with `RawGestureDetector(child, gestures)`, where each entry is a
`GestureRecognizerFactoryWithHandlers<T>(create, initialize)`. The recognizer SHALL be offered every pointer that goes down
where its detector is hit by its `Behavior` (the rule of `HitTestBehavior`), through `IsPointerAllowed` and
`AddAllowedPointer`; it SHALL hear every later move, up and cancel of a pointer it tracks through
`HandleEvent`, with the position in its detector's box, until the pointer ends or it stops tracking it. The
same class SHALL transpile and run in the browser and run on Photon, with no line of JavaScript written by
the app.

#### Scenario: A recognizer hears its pointer past its detector's edge

- **WHEN** a recognizer whose detector is 200 wide hears a mouse press at (10, 6) in the detector's box, a move
  200 px to the right and a release
- **THEN** its `AddAllowedPointer` hears the down at (10, 6), and its `HandleEvent` hears a move at (210, 6)
  and an up at (210, 6), on the web and on Photon

#### Scenario: A pointer the recognizer does not allow

- **WHEN** a recognizer whose `IsPointerAllowed` answers false for the secondary button hears a secondary press
- **THEN** it does not join that pointer's arena, and a `Pressable` under the press presses as if the detector
  were not there

#### Scenario: The recognizer's subclass crosses to the browser

- **WHEN** eqc transpiles an app's recognizer that keeps fields, overrides `IsPointerAllowed`,
  `AddAllowedPointer`, `HandleEvent`, `AcceptGesture`, `RejectGesture` and `DidExceedDeadline`, and calls
  `StartDeadline` and `Resolve`
- **THEN** the build reports no diagnostic, and the module's twin, driven by the same sequence of events as the
  C# class, reports the same calls in the same order

### Requirement: A recognizer outlives a rebuild

A `RawGestureDetector` SHALL keep one recognizer per place in its `gestures` list for as long as its position
lives: `create` SHALL run once for a place, `initialize` SHALL run on the kept recognizer with every build that
hands the position a new detector, and a place handed a factory of another type than the one before SHALL
create a new one, on every target. A recognizer in the middle of a gesture SHALL go on with the callbacks the
latest build gave it. A recognizer SHALL be dropped when its position leaves the
tree.

#### Scenario: A rebuild during a long press

- **WHEN** a detector's component rebuilds three times while a finger holds it still, each build handing an
  `initialize` that sets a different `OnHeld`, and the hold then reaches its deadline
- **THEN** `create` ran once, and the `OnHeld` the third build set is the one that runs

#### Scenario: A place that changes its type

- **WHEN** a build replaces the factory at a place with one of another recognizer type
- **THEN** the next press is offered to a newly created recognizer of the new type, and the old one hears
  nothing more
- **AND** an app's construction of the factory crosses to the browser with its type argument, so an app on
  the web answers the same

### Requirement: Recognizers compete for a pointer in one arena

Every pointer SHALL have one arena, whose members are the recognizers that took the pointer and the SDK's own
gestures under it, in hit order, innermost first and, between boxes that do not contain each other, topmost
first. The arena SHALL close once the down is dispatched, and no member SHALL join after it closes. A member
that resolves `Accepted` SHALL win and every other member SHALL hear `RejectGesture`; a member that resolves
`Rejected` SHALL leave, and when one member is left it SHALL win; a member alone at the close SHALL win at the
close; at the pointer's up, with nothing decided, the FIRST member SHALL win and the rest SHALL be rejected; a
cancel SHALL reject every member. A member SHALL hear `AcceptGesture` or `RejectGesture` exactly once per
pointer. The arena SHALL be written once and run by both targets, and both SHALL run the same cases.

#### Scenario: The first to accept wins

- **WHEN** two recognizers, an inner and an outer one, join a pointer's arena and the outer one resolves
  `Accepted` on the first move
- **THEN** the outer one hears `AcceptGesture` and the inner one hears `RejectGesture`, once each

#### Scenario: The sweep gives the pointer to the first member

- **WHEN** an inner and an outer recognizer join a pointer's arena and neither resolves before the up
- **THEN** at the up the inner one hears `AcceptGesture` and the outer one `RejectGesture`

#### Scenario: The last one left

- **WHEN** of three members, two resolve `Rejected` before the up
- **THEN** the third hears `AcceptGesture` at the second rejection, before the up

#### Scenario: Both targets run the same cases

- **WHEN** the cases of `gesture-arena.fixture.json` run against the C# arena and against its transpiled twin
- **THEN** every case gives each member the same outcome, at the same step, on both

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

### Requirement: On Photon, a scroll waits for the arena

On Photon a scroll view's pan SHALL be a member like any other: once a recognizer under the same pointer
accepts, the pan SHALL be rejected and the view SHALL not move for the rest of that pointer; and a pan that
travels past the slop first SHALL accept, rejecting the recognizers. A recognizer's deadline SHALL be counted by
the host's frame clock, and the host SHALL ask for a frame when the next deadline is due.

#### Scenario: A hold then a drag inside a scroll view, on Photon

- **WHEN** a finger presses a card inside a vertical `ScrollView` whose detector holds the sample's
  `HoldThenDrag`, the host renders frames for 600 ms without a move, and the finger then moves 80 px down and
  60 px right and lifts
- **THEN** `HoldThenDrag` reports its hold, moves with an offset of (60, 80) and a release there, and the
  scroll view's offset is where it was before the press

#### Scenario: A swipe at once scrolls, on Photon

- **WHEN** the same finger moves 80 px up within 100 ms of its press
- **THEN** the scroll view's offset moves by the whole 80 px, as Photon's pan has always moved, `HoldThenDrag`
  hears `RejectGesture`, and its hold is never reported

#### Scenario: An idle shell wakes for the deadline

- **WHEN** a finger holds a detector whose recognizer started a 500 ms deadline, and nothing else asks for a
  frame
- **THEN** the host answers that a frame is due 500 ms after the first frame that saw the press

### Requirement: On the web, the browser's scroll is a member that cannot be held

On the web the browser's own scroll SHALL join a pointer's arena as the member that accepts when the browser
starts a pan, which it announces with `pointercancel`: every other member SHALL then be rejected. Once a
recognizer has won a pointer, the runtime SHALL prevent the browser's pan for the rest of that pointer, and
SHALL prevent the text selection and the context menu the drag would start. A press that lost SHALL have the
`click` the browser fires after its up swallowed. A recognizer's deadline SHALL be counted by the document's
clock.

#### Scenario: A hold then a drag inside a scroll view, in the browser

- **WHEN** on the dashboard's gestures screen, in Chromium with touch, a finger presses a card inside the
  scrolling list, holds still for 600 ms, then travels 80 px down and 60 px right and lifts
- **THEN** the card is reported moved by (60, 80), and the list's `scrollTop` is what it was before the press

#### Scenario: A swipe at once scrolls, in the browser

- **WHEN** the same finger travels 80 px up within 100 ms of its press
- **THEN** the list scrolls, the browser fires `pointercancel`, and the card is not moved

#### Scenario: What the browser does with the finger, as measured in Chromium

- **WHEN** in Chromium 145 with touch input, a finger holds a card 600 ms and then travels (60, 80) in moves of
  (7.5, 10) px, and another finger travels 80 px up at once in moves of 16 px
- **THEN** after the hold every `touchmove` is cancelable and the runtime prevents it, no `pointercancel` fires
  and the list's `scrollTop` stays at 0; and for the swipe the first `touchmove` (16 px) is cancelable and not
  prevented, `pointercancel` follows it, every later `touchmove` is not cancelable, and the list scrolls

#### Scenario: A mouse's hold then drag selects nothing

- **WHEN** a mouse presses a card's text, holds still for 600 ms, then drags 100 px right and releases
- **THEN** the card is reported moved by 100 px, and `getSelection()` holds no text

#### Scenario: A tap still presses

- **WHEN** a card's button is tapped and released within 100 ms
- **THEN** its `OnPressed` runs once, and the recognizer hears `RejectGesture`

### Requirement: A pointer event carries its time

Every `PointerEvent` SHALL carry `TimeMs`, the moment the platform saw it, in milliseconds on a monotonic
clock: the DOM event's `timeStamp` on the web, and on Photon the shell's own event time or, when the shell
hands none, the host's monotonic clock. The unit SHALL be the same on every target, so the difference of two
events' times is the time between them.

#### Scenario: Two moves a recognizer measures

- **WHEN** a pointer moves twice over a listener, 16 ms apart as the platform saw them
- **THEN** the second move's `TimeMs` is 16 more than the first's, on the web and on Photon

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

### Requirement: A trackpad's gesture has an arena

Two fingers on a trackpad SHALL open an arena, as a pointer's down does, whose members are the recognizers under the cursor whose `IsPanZoomAllowed` answers true, innermost first, and after them the scroll view there that can scroll along the movement. A recognizer SHALL want none by default. Those that joined SHALL hear the gesture's updates and its end through `HandleEvent`, with the phases `PanZoomUpdate` and `PanZoomEnd`, and `AcceptGesture` or `RejectGesture` once. The scroll view SHALL accept at the first movement along it, and a recognizer that won SHALL keep it from moving until the gesture ends. A `Listener` SHALL hear the gesture whoever wins it.

#### Scenario: A recognizer that says nothing of a trackpad

- **WHEN** two fingers swipe over a detector whose recognizer does not override `IsPanZoomAllowed`
- **THEN** it hears nothing, and what is under the cursor scrolls

#### Scenario: A recognizer that takes a pinch

- **WHEN** a recognizer that wants it accepts on the first update that scales, inside a scroll view
- **THEN** it hears `AcceptGesture`, and a swipe later in the same gesture moves nothing under it
