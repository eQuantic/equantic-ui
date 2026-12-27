## ADDED Requirements

### Requirement: A grid says where an item shorter than its row stands

A `Grid` SHALL take a `Cross`, with the values a `Row`'s takes. An item shorter than its row SHALL stand at the row's top for
`Start`, in its middle for `Center` and at its foot for `End`, in each row by that row's own height, on the web and on Photon. The
default SHALL be `Stretch`, and the web SHALL write no declaration for it. An item that states no height and whose content fills
its height SHALL be as tall as its row in a browser, whatever the grid's `Cross`. A grid whose height is known before its rows,
because it states it, fills one that is known or is stretched to one, SHALL share what its rows and their gaps leave of it equally
among its rows, on the web and on Photon.

#### Scenario: Items in the middle of rows of different heights

- **WHEN** a grid of two columns with `CrossAlign.Center` holds an item 80 tall beside one of 24, and in its next row one of 24
  beside one of 40
- **THEN** the items of 24 stand 28 under the top of the first row and 8 under the top of the second

#### Scenario: A grid taller than its rows

- **WHEN** a grid 200 tall with a gap of 10 and `CrossAlign.Center` holds two rows, each an item of 24
- **THEN** each row is 95 tall, and the items stand 35.5 and 140.5 under the grid's top, on the web and on Photon

#### Scenario: A layer of a stack

- **WHEN** an item of a grid with `CrossAlign.Center` is a `Stack` that holds a box 24 tall, beside an item 80 tall
- **THEN** the stack is 24 tall in the row's middle, since no layer of it was asked to fill

#### Scenario: Nothing said

- **WHEN** a grid with no `Cross` is lowered for the web
- **THEN** its markup carries no `align-items`
