## ADDED Requirements

### Requirement: A grid says where an item shorter than its row stands

A `Grid` SHALL take a `Cross`, with the values a `Row`'s takes. An item shorter than its row SHALL stand at the row's top for
`Start`, in its middle for `Center` and at its foot for `End`, in each row by that row's own height, on the web and on Photon. The
default SHALL be `Stretch`, and the web SHALL write no declaration for it.

#### Scenario: Items in the middle of rows of different heights

- **WHEN** a grid of two columns with `CrossAlign.Center` holds an item 80 tall beside one of 24, and in its next row one of 24
  beside one of 40
- **THEN** the items of 24 stand 28 under the top of the first row and 8 under the top of the second

#### Scenario: Nothing said

- **WHEN** a grid with no `Cross` is lowered for the web
- **THEN** its markup carries no `align-items`
