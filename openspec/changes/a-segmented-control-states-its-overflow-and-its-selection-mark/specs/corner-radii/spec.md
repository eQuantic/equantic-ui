## ADDED Requirements

### Requirement: A corner is stated from the start of the line

`CornerRadii` SHALL name its four corners from the start of the line: top start, top end, bottom end and bottom start.
On the web a corner that differs from the one across SHALL be drawn on the side the reading direction puts it, so a
box rounded at its start is rounded on the left where the text runs left to right and on the right where it runs right
to left, at rest and on the way into a state or a collapsed look. Corners that are alike across SHALL be written as they
were. Photon draws left to right, where the start is the left.

#### Scenario: A box rounded at its start

- **WHEN** a box states `CornerRadii(9, 0, 0, 9)` and is drawn left to right, and then right to left
- **THEN** its left corners are round in the first and its right corners in the second, on the web

#### Scenario: A box rounded alike on both sides

- **WHEN** a box states `CornerRadii(9, 9, 3, 3)`
- **THEN** its `border-radius` is `9px 9px 3px 3px`, with no term for the direction
