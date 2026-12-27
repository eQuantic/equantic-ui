# data-table Specification

## Purpose
How a `DataTable` draws its columns in the order the app keeps, lets a person move a column by its heading and
resize one by its edge, and reports both to the app; and the separator a reader hears at a column's edge.

## Requirements

### Requirement: A table draws its columns in the order the app keeps

`DataTable` SHALL draw its columns in the order of `ColumnOrder`, a list of positions into `Columns`, and in the order
of `Columns` when it is null. Each row SHALL draw the cell at a column's declared position under that column. A
position out of range or already drawn SHALL be skipped, and a column the order leaves out SHALL be drawn after the
others, in declared order. `SortColumn`, `OnSort` and `OnColumnResized` SHALL keep naming a column by its position in
`Columns`.

#### Scenario: Two columns swapped

- **WHEN** a table declares the columns `Name` and `Size`, a row's cells are `alpha` and `1`, and `ColumnOrder` is
  `[1, 0]`
- **THEN** the header shows `Size` before `Name`, and the row shows `1` before `alpha`

#### Scenario: An order that leaves a column out

- **WHEN** a table declares `Name`, `Size` and `Kind`, and `ColumnOrder` is `[2, 2, 7]`
- **THEN** the header shows `Kind`, `Name` and `Size`, in that order

### Requirement: A person moves a column, and the table reports the new order

While `OnColumnsReordered` is set, the header row SHALL be a horizontal `Sortable` whose items are the column headings,
each named by the column's declared position, the selection cell not among them. A heading dragged by a pointer or
moved by the keyboard SHALL report the order the drop leaves, the column taken out and inserted at the drop's index,
to `OnColumnsReordered`; a drop that leaves the order as it was SHALL report nothing. While a column is carried, a
line in `TableTheme.ColumnDropColor` SHALL show where it lands. The keyboard's steps SHALL be said in the SDK's words,
the list named by the SDK's word for columns. A heading that sorts SHALL still sort on a press that does not travel
and on Enter. Without `OnColumnsReordered` the header SHALL be no sortable.

#### Scenario: A heading dragged past the next one

- **WHEN** a table shows `Name`, `Size` and `Kind`, and a person drags `Name` and releases it past the middle of
  `Size` and before the middle of `Kind`
- **THEN** `OnColumnsReordered` receives `[1, 0, 2]`

#### Scenario: A column moved by the keyboard

- **WHEN** the focus is on the `Kind` heading of a table showing `Name`, `Size` and `Kind`, and the person presses
  Space, ArrowLeft and Space
- **THEN** `OnColumnsReordered` receives `[0, 2, 1]`, and a reader heard `Kind` picked up and dropped at position 2 of
  3 in Columns

### Requirement: A person resizes a column of known width, and the table reports the width

While `OnColumnResized` is set, each column whose track is `GridTrack.Fixed` SHALL have a handle at its heading's end
edge, beside the heading and not part of its sortable item, showing the column-resize cursor. A pointer dragging the
handle SHALL report the column's declared position and its width, the width it started from plus the pointer's travel,
on every move, kept between the column's `MinWidth` (64 dp by default) and `MaxWidth` (1024 dp by default). ArrowRight
and ArrowUp on the focused handle SHALL report the width 16 dp wider and ArrowLeft and ArrowDown 16 dp narrower,
within the same bounds. A column whose track is `Flex` or `Auto`, and every column of a table without
`OnColumnResized`, SHALL have no handle.

#### Scenario: The handle dragged wider

- **WHEN** the `Size` column, declared second, is 120 dp wide, and a person drags its handle 40 dp to the right
- **THEN** `OnColumnResized` last received `(1, 160)`

#### Scenario: Narrowed by the keyboard to its minimum

- **WHEN** the focus is on the handle of a column 72 dp wide whose `MinWidth` is 64, and the person presses ArrowLeft
- **THEN** `OnColumnResized` receives the column's position and `64`

#### Scenario: A fluid column has no handle

- **WHEN** a table with `OnColumnResized` declares `Name` with a `Flex` track and `Size` with `Fixed(120)`
- **THEN** only `Size` has a handle

### Requirement: The handle is a separator a reader hears

The handle SHALL be an `Adjustable` with `Role = AdjustableRole.Separator`, named "Resize" and the column's heading in
the SDK's words, its value the column's width between its bounds. On the web, an adjustable with the separator role and
a value SHALL be announced as a focusable `separator` with `aria-valuenow`, `aria-valuemin` and `aria-valuemax`, and
with no value as a `group`. Its orientation SHALL be the line across the axis it moves on: a separator moved
horizontally SHALL be `aria-orientation="vertical"`, a slider moved vertically SHALL be `vertical`, and a slider
moved horizontally SHALL write no orientation. On Photon it SHALL be a node of role `Splitter` carrying the value and
range, which AppKit announces as a splitter and iOS and Android as an adjustable element.

#### Scenario: The handle on the web

- **WHEN** a table lowers the `Size` column, 120 dp wide between 64 and 1024, with `OnColumnResized` set
- **THEN** its handle has `role="separator"`, `aria-orientation="vertical"`, `aria-valuenow="120"`,
  `aria-valuemin="64"`, `aria-valuemax="1024"` and the label "Resize Size"

#### Scenario: The handle on Photon

- **WHEN** the same table is laid out on Photon
- **THEN** the semantics tree has a `Splitter` node named "Resize Size" whose range is 120 between 64 and 1024

### Requirement: The selection column's checkboxes are named for what they select

A table that selects rows SHALL name each checkbox of its selection column for what it does, in the culture's own words,
since no words are drawn beside them: the header's selects every row ("Select all rows"), and a row's selects that row by
its place among the rows ("Select row 2"). A `Checkbox` SHALL take a `Label`, its accessible name when no words are
drawn beside it, as a `Switch` does.

#### Scenario: A table of two rows that selects

- **WHEN** a table of two rows with a selection is drawn, in English
- **THEN** its checkboxes read "Select all rows", "Select row 1" and "Select row 2", on the web and on Photon

#### Scenario: The culture's words

- **WHEN** the same table is drawn in pt-BR
- **THEN** its checkboxes read "Selecionar todas as linhas", "Selecionar a linha 1" and "Selecionar a linha 2"

### Requirement: What a cell draws stays inside its column

A `DataTable` SHALL cut what each cell draws at its column's edges, a heading and a pending row's cells included, at every width of the table, on the web and on Photon. The cell's inset SHALL be inside the cut, so a column narrower than its inset shows nothing past itself. The cut SHALL hold however a cell's boxes are arranged: a change that takes one of them out of a cell (#2293) keeps the cut. A cell whose content fits SHALL be drawn as it is with no cut. Content wider than its cell SHALL start where the cell's inset ends, whichever `TextAlignment` the column has, so what is cut is its end. In a browser a control the keyboard reaches SHALL show whole in its cell, its focus ring included, one the cell shows a part of as one it hides; one whose cell has no room for the whole ring SHALL stand in the middle of it, and one wider than the cell SHALL show its start; the cell SHALL go back to its start when the focus leaves it or the control is taken away, and where a browser scrolls a cell that does not hold the focus, to follow a selection, the cell SHALL go back at once, as SHALL every box with `Clip`. The selection column's cells SHALL NOT be cut, and their checkboxes SHALL keep their whole touch target inside the table: what the heading's would have above the table's top edge is cut by the view that scrolls it, which leaves it 44 of its 48. The touch target of a control an app draws in a cell SHALL end where the cell does, and a cell of a row of the default height SHALL hold the whole 48 of a `Checkbox` alone in it.

#### Scenario: A flexible column the others leave no room

- **WHEN** a table 314 wide holds a flexible column of names whose `MinWidth` is 0, and fixed columns that ask for more than 314 together
- **THEN** the flexible column has no width, nothing of its names or of its heading is drawn, and the next column's content is drawn alone, on Photon and in a browser, with script and without

#### Scenario: A flexible column narrower than its content

- **WHEN** a table of payments is 624 wide, and its customer column 80
- **THEN** the names are cut at the column's edge, and no fixed column's content is cut

#### Scenario: An amount wider than its column

- **WHEN** a column 48 wide, aligned to its end, holds `$12,480.00` in a box 90 wide
- **THEN** the amount starts 12 from the column's start, the cell's inset, and is cut at the column's end

#### Scenario: An amount as a text of several lines

- **WHEN** the same column holds `$12,480.00` as a text, with no box around it
- **THEN** it breaks inside the cell, as any word wider than its text does, and no part of it is cut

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
