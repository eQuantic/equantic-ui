## MODIFIED Requirements

### Requirement: A table's headings and cells take builders

`Table` SHALL take `headerBuilder`, a `Func<int, VisualNode>` over a column's index, and `cellBuilder`, a
`Func<int, int, VisualNode>` over a row's and a column's index, and `DataTable` SHALL take `headerBuilder`. A builder
SHALL draw what a heading or a cell shows in place of its string. The table SHALL keep the grid, the cell's padding
and alignment, the hover, and on a data table the sort press, its chevron, the column's move and its resize handle;
a column's name SHALL stay the name its sort press and its moved column are read by. A content that names no colour
SHALL take the heading's colour, the sorted one for the sorted column. With no builder, the table SHALL draw the
strings, as before.

`Table` SHALL state the look its content takes once, on the box of the row that holds the cells and on the box of
the header that holds the headings, and SHALL place a text a builder returns as the grid's item itself, with no node
between the grid and the text, on the server, in the browser and on Photon, unless the text is cut to two or more lines
or filled with a gradient, whose drawing follows its own box. Those two and any other content SHALL keep their own size
at the start of their cell, whatever the width of the column and the height of the row, so a control is pressed where it
is drawn, a text cut to two lines shows two, and a gradient runs over the lines it fills. A body cell's content that names no
look SHALL be drawn in `BodyM` on one line, and a heading's in `Label` on one line in the heading's colour, as before.
A builder's single line of text wider than its column SHALL end in an ellipsis inside the column, on the web as on Photon,
as the table's own strings do, and every row's cells SHALL stand under the headings of their columns.

#### Scenario: The builder draws, the column's name stays the press's

- **WHEN** a `DataTable` whose "Amount" column sorts is built with `headerBuilder: i => new Text(shown[i])`
- **THEN** the drawn heading is the builder's text and not "AMOUNT", and the press a reader meets is named "Sort by
  Amount", on the web, in the browser and on Photon

#### Scenario: A cell builder draws the cells

- **WHEN** a `Table` of one row is built with `cellBuilder: (r, c) => new Icon(Icons.Check)` for its second column
  and its strings elsewhere
- **THEN** the second cell holds the icon and the others their strings

#### Scenario: The sorted heading's colour reaches the builder's content

- **WHEN** the column a builder draws is the sorted one
- **THEN** the builder's text, which names no colour, is drawn in the sorted heading's colour, and an unsorted
  heading's is not

#### Scenario: A builder's cell is the grid's item

- **WHEN** a `Table` of two columns and one row is built with `cellBuilder: (r, c) => new Text("alpha")` and
  `headerBuilder: c => new Text("Who")`, and lowered on the server and in the browser
- **THEN** each element the row's grid holds is the text's own element, written as `eq-type-bodym` and cut to one
  line, each element the header's grid holds is the heading's text, written as `eq-type-label`, and no element stands
  between a grid and a text, on both lowerings alike

#### Scenario: A control in a cell keeps its place

- **WHEN** a `Table` whose `cellBuilder` returns a `Checkbox` in its first column is served to a browser, and an editor
  opened in another cell of a row makes that row taller
- **THEN** the checkbox is pressed over the square it draws and nowhere else in the cell, and it stands where it stood
  before the editor opened, beside the words of its row, and on Photon its bounds are the same in a tall row as in a
  short one

#### Scenario: A text whose drawing follows its box keeps its height

- **WHEN** a `Table`'s `cellBuilder` returns a text with `maxLines: 2` and more words than two lines hold, and one filled
  with a gradient that runs down, in a row another cell makes 160 tall, and the table is served to a browser
- **THEN** the first is as tall as two of its lines with nothing drawn under them, and the second as tall as its one line,
  so the whole gradient shows in it

#### Scenario: The look a builder's content takes

- **WHEN** the same table is laid out on Photon
- **THEN** each cell's text is measured in `BodyM` on one line and each heading's in `Label` on one line, drawn in
  the heading's colour, and no box stands between a grid and a text

#### Scenario: A long cell stays in its column

- **WHEN** a `Table` of three equal columns, 400 wide, is built with a `cellBuilder` whose first cell of the first row
  is a single line wider than the table, and served to a browser
- **THEN** the three columns of every row are each a third of the width left after the gaps, the first cell's text
  ends in an ellipsis inside its column, every row's cells start where their headings start, and Photon lays the same
  columns at the same widths
