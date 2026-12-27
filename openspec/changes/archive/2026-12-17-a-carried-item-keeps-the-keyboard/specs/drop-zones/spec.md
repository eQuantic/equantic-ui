## MODIFIED Requirements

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
