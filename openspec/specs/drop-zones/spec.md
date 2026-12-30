# drop-zones Specification

## Purpose
How a `DragItem` is carried over a `DropZone` and lands where it is dropped, by a pointer, a finger and the
keyboard, on the web and on Photon: the place a drop reports, snapped to the zone's steps and kept inside it,
the zones of a group that take each other's items, the app's guard, and the words a reader hears at each step.

## Requirements

### Requirement: A block lands where it is dropped in its zone, snapped to the zone's steps

A `DragItem` inside a `DropZone` SHALL be picked up by a mouse that presses it and travels more than 5 px, and by a
finger held still on it for 250 ms. While it is carried, a copy of it SHALL follow the pointer and the item SHALL be
dimmed in place. On release over a zone that takes it, that zone's `OnDropped` SHALL receive a `ZoneDrop` whose `Item`
is the item's id, whose `From` is the id of the zone it was picked up from, whose `To` is the id of the zone it lands
in, and whose `Position` is where the item's top-start corner stands in that zone, measured from the zone's top and
its reading start, snapped to the nearest multiple of the zone's `Step` on each axis whose step is above 0 (to a whole
pixel on an axis whose step is 0), and kept between 0 and the last step at which the item still fits inside the zone.
`Pointer` SHALL be the pointer's place in the same coordinates, unsnapped.

#### Scenario: An event moved later the same day

- **WHEN** Monday's zone has a step of 24 down, the dentist's block stands 48 down and is 48 tall, and the person
  presses it 12 below its top and releases it with the pointer 110 down the zone
- **THEN** Monday's `OnDropped` receives `ZoneDrop("dentist", "mon", "mon", (0, 96))` with `Pointer` 110 down

#### Scenario: A place kept inside the zone

- **WHEN** the person carries the dentist's block below the bottom of Monday's zone, 480 tall
- **THEN** the drop's `Position.Y` is 432, the last step at which a block 48 tall still fits

### Requirement: A block moves across the zones of a group

Zones with the same `Group` SHALL take each other's items; the drop SHALL be reported by the zone it lands in, with
`From` the zone it left. A zone of another group, and with an empty group every zone but the item's own, SHALL offer no
place to the item.

#### Scenario: An event moved to another day

- **WHEN** the person carries the dentist's block from Monday's zone and releases it over Tuesday's zone of the same
  group
- **THEN** Tuesday's `OnDropped` receives a drop with `From` "mon" and `To` "tue"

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

### Requirement: A press that does not travel still activates the block

A press, or a tap, that does not pick the item up SHALL reach the item's own press and start no carry, and the click
that ends a carry SHALL NOT reach it. Escape during a carry SHALL put the item back with no drop.

#### Scenario: A block that is a link

- **WHEN** the person presses the dentist's block and lifts the pointer without travelling
- **THEN** the block's click runs, and no place is reported

### Requirement: The keyboard carries a block by the zone's steps

With the focus on an item, Space SHALL pick it up, dimming it, with its own place reported and asked of no guard.
ArrowDown and ArrowUp SHALL move it one step of its zone down and up, and the arrows toward the reading end and its
start one step across, each from the step its corner stands nearest; on an axis whose step is 0, or where the step
would leave the zone, the arrow SHALL take it to the nearest zone of its group that way, the corner kept and snapped
there. A place the guard refuses SHALL be passed over to the next one that way; when every place that way is refused,
the item SHALL stay. Enter or Space SHALL drop it at the place it holds, reporting the drop as a pointer's, with
`Pointer` the item's centre; Escape, Tab and a press SHALL put it back with no drop. The carried item SHALL keep the
keyboard while it is carried and once Escape puts it back, however the app builds it again at the places the zone
reports, and Tab SHALL move the focus on from it, to the stop after it, as it does when nothing is carried.

#### Scenario: An event moved a half hour later and to the next day

- **WHEN** the person focuses the dentist's block on Monday, presses Space, ArrowDown, the arrow toward the reading
  end and Enter, in a week of one zone a day with a step of 24 down
- **THEN** Tuesday's `OnDropped` receives `ZoneDrop("dentist", "mon", "tue", (0, 72))`

#### Scenario: A week that builds the carried item again at every report

- **WHEN** a week draws where the carried item would land before the items of its day, and the person picks the
  dentist up with Space, moves it with ArrowDown and presses Tab
- **THEN** the dentist holds the keyboard after Space and after ArrowDown, and Tab puts it back and moves the focus to
  the stop after it

### Requirement: A reader hears each step in the app's words

Each step of a keyboard's carry SHALL be said through one polite live region in the words of the zone the item was
picked up from (`ZoneAnnouncements`), `{0}` filled with the item's `Name` or what its subtree says, and `{1}` with the
place in the app's words, from the zone's `Describes`, or the zone's `Label` when it describes none. The focused item
SHALL be described by the zone's `Instructions`. A zone with no words SHALL say nothing.

#### Scenario: The steps said

- **WHEN** a zone describes a place as its id and its corner's y, gives the SDK's English words, and the person picks
  the dentist's block up on Monday at 48 and moves it one step down
- **THEN** the reader hears "Picked up dentist, mon 48." and then "dentist, mon 72."

### Requirement: Photon carries a block as the web does

On Photon, the host SHALL pick a block up by mouse past 5 px and by touch after a hold of 250 ms, draw its copy over
the frame and dim it in place, report each place to the zone with its guard asked first, and the drop on release, by
the arithmetic the web runs (`ZonePlacement`); and it SHALL carry a block by the keyboard with the same keys, steps,
neighbours and words.

#### Scenario: The same drop on both targets

- **WHEN** the dentist's block is carried as in the first scenario on Photon
- **THEN** Monday's `OnDropped` receives `ZoneDrop("dentist", "mon", "mon", (0, 96))`

### Requirement: On Photon a block's stops say how to carry it

On Photon every keyboard stop inside an enabled `DragItem` of an enabled `DropZone`, the stop of a `Pressable`, a `Link`
or an `Adjustable`, SHALL be described by the `Instructions` of the nearest zone's `Announcements`, after the words that
describe it already, as the web appends them to the focused control's `aria-describedby`. A text field inside a block
SHALL take none, and neither SHALL a block outside every zone, a disabled block, a block of a zone that is off, or a
block of a zone with no words. The zone's words SHALL describe nothing past the zone.

#### Scenario: The SDK's instructions on a block

- **WHEN** a zone built with the SDK's words holds a block whose child is a pressable named `a`
- **THEN** the semantics tree's node for `a` is described as "Press Space to pick it up, the arrow keys to move it, and
  Enter to drop it."

#### Scenario: Nothing more where nothing carries

- **WHEN** a pressable stands in a block outside every zone, in a disabled block, in a block of a zone that is off, or
  after the zone
- **THEN** its node is not described

### Requirement: A carried item lands on what a press there would reach

The zone an item carried by a pointer is offered to SHALL be found on the path a press at the pointer would take: going
down from what is painted last, the innermost zone of the item's group around each thing under the pointer, until
something that draws or answers there is met. What stands over a zone and draws or answers there SHALL keep the item
from it: a box that paints, a control, an open anchored panel, an opaque listener, and a dialog or another layer over
the page though it is declared inside the zone. What the zone itself holds SHALL NOT, and neither SHALL a box that
paints nothing, the scrim that closes an open panel when it paints nothing, the carried item where it stood with all it
holds, a panel it opened included, a tooltip, nor the copy that follows the pointer. What the zone holds SHALL take the
item for it wherever it is drawn: a header it holds fixed to the window does past the zone's box, and over what is
written after the zone, and the part of that header that draws and answers nothing does not. A box a transform turned stands over what is under its shape, and not under the empty corners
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

#### Scenario: The empty end of a header the day holds

- **WHEN** Monday's zone holds a header fixed to the window's top that is drawn over Monday and empty over Tuesday's zone
  beside it, and the dentist's block is released with the pointer over that empty end
- **THEN** Tuesday's `OnDropped` receives the drop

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
