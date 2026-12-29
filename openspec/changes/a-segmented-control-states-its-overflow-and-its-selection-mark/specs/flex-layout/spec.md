## ADDED Requirements

### Requirement: A gap below zero overlaps a flex's children

A `Row` or a `Column` whose `Gap` is below zero SHALL start each child after the first that much before the end of
the one before it, on its main axis, and SHALL draw a later child over an earlier one, on the web and on Photon. Its
own size SHALL be the sum of its children's less the overlaps. A wrapped flex SHALL apply it within each line.

#### Scenario: Three boxes that share their edges

- **WHEN** a `Row(gap: -1)` holds three boxes 100 wide, each with a border of 1
- **THEN** the row is 298 wide, the boxes start at 0, 99 and 198, and the line between two boxes is 1 wide, on both
  targets

#### Scenario: Children that share the width

- **WHEN** the same row is 298 wide and its three children are `Flexible(…, 1)`
- **THEN** each is 100 wide and they start at 0, 99 and 198

#### Scenario: Right to left

- **WHEN** the row is drawn right to left
- **THEN** the boxes start at 198, 99 and 0
