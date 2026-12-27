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

- **WHEN** the row is drawn right to left on the web, Photon drawing no right to left
- **THEN** the boxes start at 198, 99 and 0

### Requirement: A Flexible can keep its content

A `Flexible` whose `KeepsContent` is set SHALL never be narrower (or, in a column, shorter) than its content on one
line, on the web and on Photon: the flex holds it at its content and shares what is left among the others. Its default
is false, which keeps today's `min-width: 0`.

#### Scenario: A share smaller than a label

- **WHEN** a row 300 wide holds two `Flexible(…, 1, keepsContent: true)` whose contents are 200 and 40 wide
- **THEN** the first is 200 and the second 100, on both targets

#### Scenario: A wrapped line

- **WHEN** a wrapped row holds items that keep their content, which do not fit one line together
- **THEN** they break onto lines by their content's width, and the items of a line share what that line has left
