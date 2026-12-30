## MODIFIED Requirements

### Requirement: A table's cell stands in the middle of its row

A cell of a `Table` that is shorter than the tallest one of its row, in the header and in the body, SHALL draw with as much room
over it as under it, on the web and on Photon. The `Table` SHALL add no node of a cell's own for it. What a builder returns that
fills its height SHALL be as tall as its row on both, in the header and in the body.

#### Scenario: A line of text beside a picture

- **WHEN** a `Table`'s row holds a cell 80 tall and a cell of one line of 20
- **THEN** the line has 30 over it and 30 under it inside the row's cells

#### Scenario: A coloured cell beside a picture

- **WHEN** a `Table`'s row holds a cell 80 tall and a box with a background whose height is `Fill`
- **THEN** the box is 80 tall, on the web and on Photon
