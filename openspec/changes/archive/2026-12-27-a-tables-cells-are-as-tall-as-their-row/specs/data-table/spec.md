## ADDED Requirements

### Requirement: A cell is as tall as its row

A row of a `DataTable`, one still loading included, SHALL be at least `TableTheme.DataRowHeight` tall, 52 by default, and each of its cells, the selection column's included, SHALL be at least that tall less the border the row draws over and under them, on the web and on Photon. What a cell draws SHALL stand in the cell's middle. A cell that needs more SHALL make its row taller, and in a browser the other cells of that row SHALL be as tall as it. On Photon they keep the least height until #2829. A heading SHALL keep the height of what it draws.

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

- **WHEN** a cell of a row holds a box 80 tall beside a name, in a browser
- **THEN** the row is 98 tall, and the name stands in its middle

#### Scenario: A checkbox under a finger

- **WHEN** a row of the default height holds a `Checkbox` alone in a cell, on a touch screen
- **THEN** the checkbox answers over the whole 48 of its target

## MODIFIED Requirements

### Requirement: What a cell draws stays inside its column

A `DataTable` SHALL cut what each cell draws at its column's edges, a heading and a pending row's cells included, at every width of the table, on the web and on Photon. The cell's inset SHALL be inside the cut, so a column narrower than its inset shows nothing past itself. The cut SHALL hold however a cell's boxes are arranged: a change that takes one of them out of a cell (#2293) keeps the cut. A cell whose content fits SHALL be drawn as it is with no cut. Content wider than its cell SHALL start where the cell's inset ends, whichever `TextAlignment` the column has, so what is cut is its end. In a browser a control the keyboard reaches SHALL show whole in its cell, its focus ring included, one the cell shows a part of as one it hides; one whose cell has no room for the whole ring SHALL stand in the middle of it, and one wider than the cell SHALL show its start; the cell SHALL go back to its start when the focus leaves it or the control is taken away, and where a browser scrolls a cell that does not hold the focus, to follow a selection, the cell SHALL go back at once, as SHALL every box with `Clip`. The selection column's cells SHALL NOT be cut, and their checkboxes SHALL keep their whole touch target inside the table: what the heading's would have above the table's top edge is cut by the view that scrolls it, which leaves it 44 of its 48. The touch target of a control an app draws in a cell SHALL end where the cell does, and a cell of a row of the default height SHALL hold the whole 48 of a `Checkbox` alone in it.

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
