## ADDED Requirements

### Requirement: A carried item lands on what a press there would reach

The zone an item carried by a pointer is offered to SHALL be found on the path a press at the pointer would take: going
down from what is painted last, the innermost zone of the item's group around each thing under the pointer, until
something that draws or answers there is met. What stands over a zone and draws or answers there SHALL keep the item
from it: a box that paints, a control, an open anchored panel, an opaque listener, and a dialog or another layer over
the page though it is declared inside the zone. What the zone itself holds SHALL NOT, and neither SHALL a box that
paints nothing, the scrim that closes an open panel when it paints nothing, the carried item where it stood with all it
holds, a panel it opened included, a tooltip, nor the copy that follows the pointer. What the zone holds SHALL take the
item for it wherever it is drawn: a header it holds fixed to the window does past the zone's box, and over what is
written after the zone. A box a transform turned stands over what is under its shape, and not under the empty corners
around it. The pointer that carries an item SHALL be the carry's until its release, over an embedded page and over a
drawing too. A zone that paints nothing SHALL be found over the whole of its box while an item is carried, and SHALL
take no press from the page behind it. A zone given another id where it stands SHALL be another place: its guard is
asked and its callbacks hear it, though the item is over the same corner of it.

#### Scenario: A card drawn over the day

- **WHEN** a painted box that is no part of Monday's zone is drawn over it, and the dentist's block is released with the
  pointer over that box
- **THEN** no `OnDropped` runs, and Monday's `OnHovered` received `null` as the pointer reached the box

#### Scenario: A block of the day itself

- **WHEN** the dentist's block is released with the pointer over another block of Monday's zone
- **THEN** Monday's `OnDropped` receives the drop

#### Scenario: A day with nothing in it

- **WHEN** Tuesday's zone is a column that paints nothing and holds no block, and the dentist's block is released with the
  pointer over it
- **THEN** Tuesday's `OnDropped` receives the drop

#### Scenario: A header the day holds

- **WHEN** Monday's zone holds a header fixed to the window's top that reaches past the zone, over a card written after it, and
  the dentist's block is released with the pointer over the header, there or over the zone
- **THEN** Monday's `OnDropped` receives the drop, and a block released on the card under the header does not reach Monday

#### Scenario: The day turns under the block

- **WHEN** a zone whose id was `day1` is given the id `day2` under a held block, its guard refuses `day2`, and the block is
  moved and released there
- **THEN** the guard was asked for `day2`, `OnHovered` received `null`, and no `OnDropped` runs

#### Scenario: A panel that hangs from the day

- **WHEN** an anchored panel of a control inside Monday's zone is open, and the block is released with the pointer over it
- **THEN** no `OnDropped` runs

#### Scenario: A block taken out of an open panel

- **WHEN** a panel closed by a press outside it lists a block, its scrim draws nothing, and the block is released with the
  pointer over Monday's zone beside the panel
- **THEN** Monday's `OnDropped` receives the drop, and the panel's `OnDismiss` does not run

## MODIFIED Requirements

### Requirement: The place is reported while the block is carried, and the app may refuse it

While an item is carried over a zone, the zone's `OnHovered` SHALL receive the `ZoneDrop` it would make, each time
its place or its zone changes and not otherwise, and `null` when the item leaves the zone or the carry ends. A place of a
pointer's carry SHALL be told from the next by the item's corner snapped to the zone's steps BEFORE it is kept inside the
zone, so each step the item is carried past the zone's edge is a place of its own, whose `Position` is the one kept inside
and whose `Pointer` is where the pointer is; an axis without a step on which the zone has no room for a second such item
SHALL be kept inside the zone there too, where the zone has a step on the other axis. Before a place is offered, the zone's
`Accepts` SHALL be asked, once per place; a place it refuses SHALL be neither reported nor dropped on.

#### Scenario: A report a half hour, not a pixel

- **WHEN** a zone's step is 24 down and the pointer travels three pixels within the same half hour
- **THEN** `OnHovered` received no new report for those moves

#### Scenario: A block narrower than its day by a gutter

- **WHEN** a day 100 wide has a step of 24 down and none across, and a block 96 wide held against its end is carried on across
  the day within the same half hour
- **THEN** `Accepts` is not asked and `OnHovered` receives no new report

#### Scenario: A closed day

- **WHEN** the zone's `Accepts` refuses every drop whose `To` is "wed", and the person releases the block over
  Wednesday
- **THEN** no `OnDropped` runs, and `OnHovered` received `null` when the block left Tuesday for Wednesday

#### Scenario: A block held at the edge

- **WHEN** a zone's step is 24 down, a block is held at the zone's last place, and the pointer goes on 48 down inside the zone
- **THEN** `Accepts` is asked and `OnHovered` reported once for each 24, with the same `Position` and the pointer's own place
  in `Pointer`
