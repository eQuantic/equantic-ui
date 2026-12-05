## ADDED Requirements

### Requirement: Lists and tables take their family's style

`Accordion`, `Divider`, `List`, `ListDetail`, `ListItem`, `SwipeableRow`, `Card`, `Table` and `DataTable` SHALL each
take a constructor parameter `style` and a property `Style` of their family's slot record (`ListTheme` for the first
six, `CardTheme` for the card, `TableTheme` for the tables), and the factories that mirror their constructors SHALL
take it too. Each SHALL resolve its slot as the record's `Merge` of the theme's slot under its own `Style`, on the
web, in the browser's twin and on Photon alike: a member the instance names wins, and a member it leaves null is the
slot's. An `Accordion` or a `DataTable` retained across its parent's builds SHALL adopt the style its parent hands it.
A `List` and a `ListDetail` SHALL lay their style over the theme's `List` slot for everything they hold, and a row's
own style SHALL win over its list's.

#### Scenario: The instance's member wins over the slot's

- **WHEN** a theme's `List` slot names a one-line row of 53 and a `ListItem` is built with
  `style: new ListTheme { ItemHeight = 61 }`
- **THEN** the row is 61 tall on the web and on Photon, and nothing of it is 53

#### Scenario: A member the instance leaves null is the slot's

- **WHEN** a theme's `Table` slot names a row of at least 47 and a `Table` is built with a style that names only its
  cell padding
- **THEN** the table's rows are at least 47 tall and padded as its style says

#### Scenario: A list's style reaches the rows it holds

- **WHEN** a `List` of two rows is built with `style: new ListTheme { ItemHeight = 61 }`, one row naming no style and
  the other `style: new ListTheme { ItemHeight = 71 }`
- **THEN** the first row is 61 tall and the second 71, and the divider between them takes the list's style

#### Scenario: A retained data table adopts a new style

- **WHEN** a `DataTable`, kept across its parent's rebuild, is handed a configuration whose style names a header
  fill the slot does not
- **THEN** its header is drawn in that fill after the rebuild

### Requirement: A table's headings and cells take builders

`Table` SHALL take `headerBuilder`, a `Func<int, VisualNode>` over a column's index, and `cellBuilder`, a
`Func<int, int, VisualNode>` over a row's and a column's index, and `DataTable` SHALL take `headerBuilder`. A builder
SHALL draw what a heading or a cell shows in place of its string. The table SHALL keep the grid, the cell's padding
and alignment, the hover, and on a data table the sort press, its chevron, the column's move and its resize handle;
a column's name SHALL stay the name its sort press and its moved column are read by. A content that names no colour
SHALL take the heading's colour, the sorted one for the sorted column. With no builder, the table SHALL draw the
strings, as before.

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
