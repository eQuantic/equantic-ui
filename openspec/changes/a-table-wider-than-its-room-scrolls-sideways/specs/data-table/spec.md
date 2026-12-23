# data-table Delta

## ADDED Requirements

### Requirement: A table wider than its room scrolls sideways

A `DataTable` SHALL have a least width: the widths of its fixed columns, of its selection column and of its border, and the `MinWidth` of each of its other columns. In a room at least that wide it SHALL fill the room, with nothing to scroll. In a narrower one it SHALL be its least width and scroll sideways, its headings, its rows and its pending rows together, on the web and on Photon, so that every column is reached. What it shows instead of rows when it has none SHALL keep the room's width while the headings scroll. It SHALL start at the start edge. The table SHALL be as tall as its rows, whatever height the room around it has.

#### Scenario: The payments table on a phone

- **WHEN** a table with a flexible column whose `MinWidth` is 64, fixed columns of 120, 120, 120 and 140, a selection column of 44 and a border of 1 is laid out 314 wide
- **THEN** it is 610 wide inside its view, it scrolls sideways by 296, and at that end its last column ends at the view's edge

#### Scenario: The headings go with the rows

- **WHEN** that table is scrolled sideways by any distance
- **THEN** each heading starts and ends where its column's cells do

#### Scenario: A table that fits

- **WHEN** the same table is laid out 980 wide
- **THEN** its flexible column is 434 wide, as with no scroll, and there is nothing to scroll

#### Scenario: A table with no rows

- **WHEN** that table has no row, and shows a message of its own, 314 wide
- **THEN** its headings scroll sideways by 296 and the message is 314 wide, whole in the room

#### Scenario: A table that fits in a taller room

- **WHEN** a table of ten rows stands in a column whose height is fixed, once at more than the rows take and once at less
- **THEN** the table is as tall as its rows in both, and none of them is hidden by the table

#### Scenario: Right to left

- **WHEN** a table wider than its room is drawn in a browser on a page that reads right to left
- **THEN** its first column is at the right edge of its view, and it scrolls toward the left

### Requirement: What takes the focus past the table's edge is brought into view

When the keyboard's focus reaches a heading, a control in a cell or a resize handle that stands past the edge of a table that scrolls sideways, the table SHALL scroll until it is in view, on the web and on Photon.

#### Scenario: A control in the last column

- **WHEN** a table 314 wide has a button in its last column, and the keyboard walks to it
- **THEN** the whole button is inside the table's view

#### Scenario: Back to the first heading

- **WHEN** the focus then goes back to the first heading that sorts
- **THEN** the table scrolls back until that heading is in view

### Requirement: A flexible column is never narrower than its minimum

A `DataTable` column whose track is flexible SHALL be at least its `MinWidth` wide, 64 by default, and SHALL share the rest of the table's width by its weight above that.

#### Scenario: Two flexible columns and little room

- **WHEN** a table 300 wide, with no border, has a flexible column whose `MinWidth` is 200 and another of the same weight whose `MinWidth` is 64
- **THEN** they are 200 and 100 wide

#### Scenario: A minimum of nothing

- **WHEN** a flexible column states `MinWidth: 0` beside fixed columns that take the whole table
- **THEN** it has no width, and the table does not scroll for it
