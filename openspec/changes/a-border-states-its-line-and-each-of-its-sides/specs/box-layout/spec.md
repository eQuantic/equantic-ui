## MODIFIED Requirements

### Requirement: A box keeps its child inside its border

A box SHALL lay its child inside its padding and the room its border takes, on both targets, and a box that hugs
its child SHALL count both in its size. A side's room SHALL be the part of it inside the box's edge: its width when
the border is inside, half of it when centred, none when outside. An overlaid border SHALL take no room. The room
SHALL be the resting border's: a state's border SHALL NOT move the box's content or change its size.

#### Scenario: A border on every side

- **WHEN** a box with a 4dp padding and a 2dp border hugs a 10dp square
- **THEN** the square stands 6dp in from the box's top and start, and the box is 22dp square

#### Scenario: A border on one side

- **WHEN** a box with a 4dp padding and a 3dp border drawn on its start alone hugs a 10dp square
- **THEN** the square stands 7dp in from the start and 4dp from the top, and the box is 21 by 18

#### Scenario: An overlay

- **WHEN** a box with a 4dp padding and `Border = new Border(2, c) { Overlay = true }` hugs a 10dp square
- **THEN** the square stands 4dp in and the box is 18dp square, on both targets

#### Scenario: A centred border

- **WHEN** a box with a 4dp padding and `Border = new Border(2, c) { Align = BorderAlign.Center }` hugs a 10dp square
- **THEN** the square stands 5dp in and the box is 20dp square, on both targets

#### Scenario: A state that widens the border

- **WHEN** a box with a 4dp padding and a 1dp border declares `Hover = new StyleDiff { Border = new Border(3, c) }`
  and is hovered
- **THEN** its content stands where it stood and the box keeps its size, on the web and on Photon, the border
  drawn 3dp wide from the box's edge
