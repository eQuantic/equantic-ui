## MODIFIED Requirements

### Requirement: A box anchored at both edges of a stack spans them as a block does

A positioned child that does not fill, anchored at both the start and the end of a `Stack` whose width is known, SHALL
take the width between its anchors as a block takes its container's width on the web, on both targets. The stretch
SHALL be a block's: an inline boundary (a `Pressable`, a `Link`) SHALL stop it, the height SHALL NOT be stretched
between a top and a bottom anchor, and under a shift the child SHALL keep its own width.

#### Scenario: An hour line

- **WHEN** a `Stack` 128dp wide and 320dp tall holds `Positioned(Box { Height = 1, Background = line }, top: 40, start: 0, end: 0)`
- **THEN** Photon draws the line at (0, 40), 128 x 1, as wide as the web draws it

#### Scenario: An outline inset from both edges

- **WHEN** the same stack holds `Positioned(Box { Height = 60, Border = new Border(2, c) }, top: 80, start: 2, end: 2)`
- **THEN** Photon draws the outline at (2, 80), 124 x 60

#### Scenario: Where the stretch stops

- **WHEN** the child is a `Pressable` around a box with no width, or a box with no width under `ShiftY = -0.5`, or a box
  30dp wide anchored at the top and the bottom
- **THEN** the pressable and the shifted box keep their content's width, and the box between the top and the bottom
  keeps its content's height
