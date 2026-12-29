## ADDED Requirements

### Requirement: The arrows reach every segment of a wrapped control

A `SegmentedControl` SHALL stay one tab stop named as a radio group, each segment a radio that says whether it is
selected, whatever its theme's `Overflow`. The arrow that moves forward SHALL move the choice to the next segment in
the order the segments were given, from the last segment of a line to the first of the next, and from the last
segment to the first; the arrow that moves back, the other way. Under a right to left direction the two horizontal
arrows SHALL swap, as on one line.

#### Scenario: Across a line's end

- **WHEN** a control of five segments wrapped as three and two has its third selected, and the forward arrow is
  pressed
- **THEN** its handler is called with the fourth, which is the first of the second line, on the web and on Photon

#### Scenario: From the last to the first

- **WHEN** the fifth is selected and the forward arrow is pressed
- **THEN** its handler is called with the first

#### Scenario: The tree does not change

- **WHEN** the accessibility tree of the control is read under `Truncate` and under `Wrap`
- **THEN** it is one radio group of five radios in the same order in both, on each target
