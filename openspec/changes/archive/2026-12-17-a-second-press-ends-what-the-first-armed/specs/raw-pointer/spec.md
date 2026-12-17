## ADDED Requirements

### Requirement: A press that ends without its up lets its canvas and its table's scroll go

When a press that Photon follows ends without its up, because a shell cancels it or because another press goes down
while it is followed, the host SHALL let go the canvas and the table viewport's scroll that press armed. A canvas that
took it SHALL hear nothing more of it, as the web's canvas hears nothing of a pointer the browser cancels, so the next
press's moves and its up are not that canvas's. A table viewport's scroll that took it SHALL be told it was cancelled.

#### Scenario: A press outside a canvas after a canvas press

- **WHEN** a press goes down on a canvas and moves, and a second press goes down on a pressable outside it, moves and
  lifts, with no up between them
- **THEN** the canvas hears its down and its moves and nothing of the second press, and the pressable is pressed

#### Scenario: A press after a table's press

- **WHEN** a press goes down on a table viewport's cells, and a second press goes down outside it
- **THEN** the table's scroll hears the first press's down, then a cancel

#### Scenario: A move after a shell cancels a canvas press

- **WHEN** a shell cancels a press a canvas took, and a mouse then moves over the canvas with no button held
- **THEN** the canvas hears no drag
