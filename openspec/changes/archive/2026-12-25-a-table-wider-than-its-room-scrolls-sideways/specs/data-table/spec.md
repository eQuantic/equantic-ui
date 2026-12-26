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

## MODIFIED Requirements

### Requirement: What a cell draws stays inside its column

A `DataTable` SHALL cut what each cell draws at its column's edges, a heading and a pending row's cells included, at every width of the table, on the web and on Photon. The cell's inset SHALL be inside the cut, so a column narrower than its inset shows nothing past itself. The cut SHALL hold however a cell's boxes are arranged: a change that takes one of them out of a cell (#2293) keeps the cut. A cell whose content fits SHALL be drawn as it is with no cut. Content wider than its cell SHALL start where the cell's inset ends, whichever `TextAlignment` the column has, so what is cut is its end. In a browser a control the keyboard reaches SHALL show whole in its cell, its focus ring included, one the cell shows a part of as one it hides; one whose cell has no room for the whole ring SHALL stand in the middle of it, and one wider than the cell SHALL show its start; the cell SHALL go back to its start when the focus leaves it or the control is taken away, and where a browser scrolls a cell that does not hold the focus, to follow a selection, the cell SHALL go back at once, as SHALL every box with `Clip`. The selection column's cells SHALL NOT be cut, and their checkboxes SHALL keep their whole touch target inside the table: what the heading's would have above the table's top edge is cut by the view that scrolls it, which leaves it 44 of its 48. The touch target of a control an app draws in a cell ends where the cell does: a `Checkbox` alone in a row has 40 of its 48, since a cell is shorter than its row until #2824.

#### Scenario: A flexible column the others leave no room

- **WHEN** a table 314 wide holds a flexible column of names whose `MinWidth` is 0, and fixed columns that ask for more than 314 together
- **THEN** the flexible column has no width, nothing of its names or of its heading is drawn, and the next column's content is drawn alone, on Photon and in a browser, with script and without

#### Scenario: A flexible column narrower than its content

- **WHEN** a table of payments is 624 wide, and its customer column 80
- **THEN** the names are cut at the column's edge, and no fixed column's content is cut

#### Scenario: An amount wider than its column

- **WHEN** a column 48 wide, aligned to its end, holds `$12,480.00` drawn wider than it
- **THEN** the amount starts 12 from the column's start, the cell's inset, and is cut at the column's end

#### Scenario: A name of one line

- **WHEN** a cell holds a text of one line, wider than the cell
- **THEN** the text is shortened to the cell and ends in an ellipsis, where the cell's inset starts

#### Scenario: A row of buttons wider than its cell

- **WHEN** the keyboard walks to the last of three buttons in a cell with room for one, in a browser, and then to the next cell
- **THEN** the last button shows while it has the focus, and the first shows again once the focus has left the cell

#### Scenario: A button its cell cuts a part of

- **WHEN** the keyboard reaches a button its cell shows a part of, in a browser
- **THEN** the whole button shows while it has the focus, and its focus ring with it, but for the side where what the cell
  holds ends with that button, past which the cell has nothing to scroll to

#### Scenario: A selection taken past a cell's edge

- **WHEN** a person selects a part of an amount wider than its cell, and more of it with the keyboard, in a browser
- **THEN** the cell shows the amount's start still

#### Scenario: A focused button in a cell

- **WHEN** the keyboard focuses a button in a cell of its size
- **THEN** its focus ring is drawn whole
