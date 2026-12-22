## ADDED Requirements

### Requirement: A line that overflows starts at its start

The children of a line SHALL start at its start and run past its end where they overflow it, whichever `MainAlign` the line has, on the web and on Photon, in a row and in a column, in a line that wraps and in one that does not. `MainAlign` SHALL place only what the line has left over, so where the children fit they stand in the middle, at the end or spread as it says. The start is the reading direction's.

#### Scenario: A centred row whose child is wider than it

- **WHEN** a row 400 wide, padded by 16, with `main: MainAlign.Center`, holds a box fixed at 1280
- **THEN** the box starts at 16 on Photon and in a browser, and a scroller around the row reaches all of it

#### Scenario: A line at its end whose child is longer than it

- **WHEN** a column 400 tall, padded by 16, with `main: MainAlign.End`, holds a box 1280 tall
- **THEN** the box starts at 16 on Photon and in a browser

#### Scenario: A child that fits

- **WHEN** the same lines hold a box of 100
- **THEN** it starts at 150 where the line centres it and at 284 where it stands at the end, on Photon and in a browser
