## ADDED Requirements

### Requirement: A carried item lands on what a press there would reach

The zone an item carried by a pointer is offered to SHALL be found on the path a press at the pointer would take: going
down from what is painted last, the innermost zone of the item's group around each thing under the pointer, until something
that draws or answers there is met. What stands over a zone and draws or answers there SHALL keep the item from it: a box
that paints, a control, an open anchored panel, an opaque listener. What the zone itself holds SHALL NOT, and neither SHALL
a box that paints nothing, the carried item where it stood, nor the copy that follows the pointer.

#### Scenario: A card drawn over the day

- **WHEN** a painted box that is no part of Monday's zone is drawn over it, and the dentist's block is released with the
  pointer over that box
- **THEN** no `OnDropped` runs, and Monday's `OnHovered` received `null` as the pointer reached the box

#### Scenario: A block of the day itself

- **WHEN** the dentist's block is released with the pointer over another block of Monday's zone
- **THEN** Monday's `OnDropped` receives the drop

#### Scenario: A panel that hangs from the day

- **WHEN** an anchored panel of a control inside Monday's zone is open, and the block is released with the pointer over it
- **THEN** no `OnDropped` runs

## MODIFIED Requirements

### Requirement: The place is reported while the block is carried, and the app may refuse it

While an item is carried over a zone, the zone's `OnHovered` SHALL receive the `ZoneDrop` it would make, each time
its place or its zone changes and not otherwise, and `null` when the item leaves the zone or the carry ends. A place of a
pointer's carry SHALL be told from the next by the item's corner snapped to the zone's steps BEFORE it is kept inside the
zone, so each step the item is carried past the zone's edge is a place of its own, whose `Position` is the one kept inside
and whose `Pointer` is where the pointer is; an axis without a step SHALL go on past the edge so only in a zone with no step
on either axis. Before a place is offered, the zone's `Accepts` SHALL be asked, once per place; a place it refuses SHALL be
neither reported nor dropped on.

#### Scenario: A report a half hour, not a pixel

- **WHEN** a zone's step is 24 down and the pointer travels three pixels within the same half hour
- **THEN** `OnHovered` received no new report for those moves

#### Scenario: A closed day

- **WHEN** the zone's `Accepts` refuses every drop whose `To` is "wed", and the person releases the block over
  Wednesday
- **THEN** no `OnDropped` runs, and `OnHovered` received `null` when the block left Tuesday for Wednesday

#### Scenario: A block held at the edge

- **WHEN** a zone's step is 24 down, a block is held at the zone's last place, and the pointer goes on 48 down inside the zone
- **THEN** `Accepts` is asked and `OnHovered` reported once for each 24, with the same `Position` and the pointer's own place
  in `Pointer`
