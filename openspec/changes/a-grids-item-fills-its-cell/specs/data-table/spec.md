## MODIFIED Requirements

### Requirement: A cell is as tall as its row

A row of a `DataTable`, one still loading included, SHALL be at least `TableTheme.DataRowHeight` tall, 52 by default, and each of its cells, the selection column's included, SHALL be at least that tall less the border the row draws over and under them, on the web and on Photon. What a cell draws SHALL stand in the cell's middle. A cell that needs more SHALL make its row taller, and the other cells of that row SHALL be as tall as it. A heading SHALL keep the height of what it draws.

#### Scenario: A row of words and one of a checkbox

- **WHEN** a table with the default style draws a row of words alone, and a row of a name and a `Checkbox`
- **THEN** each row is 52 tall, each cell starts and ends at its row's border, and the words and the checkbox stand in the row's middle, on the web and on Photon

#### Scenario: A row still loading

- **WHEN** a table that selects draws a pending row
- **THEN** its placeholders stand in the row's middle, the selection column's too

#### Scenario: The height and the border an app states

- **WHEN** a table's style states `DataRowHeight = 72` and `BorderWidth = 3`
- **THEN** its rows are 72 tall and their cells 66

#### Scenario: A cell taller than the least height

- **WHEN** a cell of a row holds a box 80 tall beside a name
- **THEN** the row is 98 tall, and the name stands in its middle, on the web and on Photon

#### Scenario: A checkbox under a finger

- **WHEN** a row of the default height holds a `Checkbox` alone in a cell, on a touch screen
- **THEN** the checkbox answers over the whole 48 of its target
