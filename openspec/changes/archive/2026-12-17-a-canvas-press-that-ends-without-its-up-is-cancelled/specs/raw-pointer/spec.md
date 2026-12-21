## MODIFIED Requirements

### Requirement: A press that ends without its up lets its canvas and its table's scroll go

When a press that Photon follows ends without its up, because a shell cancels it or because another press goes down
while it is followed, the host SHALL let go the canvas and the table viewport's scroll that press armed. A canvas that
took it SHALL be told so once, through its cancel (#2491), and SHALL hear nothing more of it, as the web's canvas
hears the browser's `pointercancel`, so the next press's moves and its up are not that canvas's. A table viewport's
scroll that took it SHALL be told it was cancelled.

#### Scenario: A press outside a canvas after a canvas press

- **WHEN** a press goes down on a canvas and moves, and a second press goes down on a pressable outside it, moves and
  lifts, with no up between them
- **THEN** the canvas hears its down, its moves and a cancel, and nothing of the second press, and the pressable is
  pressed

#### Scenario: A press after a table's press

- **WHEN** a press goes down on a table viewport's cells, and a second press goes down outside it
- **THEN** the table's scroll hears the first press's down, then a cancel

#### Scenario: A move after a shell cancels a canvas press

- **WHEN** a shell cancels a press a canvas took, and a mouse then moves over the canvas with no button held
- **THEN** the canvas hears no drag

## ADDED Requirements

### Requirement: A canvas hears a press that ends without its up as a cancel

A `Canvas` SHALL take an `OnPointerCancel` handler, as Flutter's `Listener` takes `onPointerCancel`, and SHALL call it
once, in place of the up, whenever a press the canvas took ends without one: on Photon when a shell cancels the press,
which is how both desktop shells report a capture another window took, or when another press goes down while it is
followed; on the web when the browser fires `pointercancel`, a touch it turned into a scroll among them. The canvas
SHALL never hear an up for a press it was told was cancelled, nor a cancel for a press that had its up. A canvas that
listens for the cancel alone SHALL take the press it may cancel, on both targets.

#### Scenario: A shell cancels a canvas press

- **WHEN** a press goes down on a canvas, a shell cancels it, and the pointer then lifts
- **THEN** the canvas hears the down, then one cancel, and no up

#### Scenario: The browser cancels a canvas press

- **WHEN** a press goes down on a canvas on the web and the browser fires `pointercancel`
- **THEN** the canvas hears the down, then one cancel

#### Scenario: A press that ends with its up

- **WHEN** a press goes down on a canvas and lifts, and a shell cancel comes after it
- **THEN** the canvas hears the down and the up, and no cancel
