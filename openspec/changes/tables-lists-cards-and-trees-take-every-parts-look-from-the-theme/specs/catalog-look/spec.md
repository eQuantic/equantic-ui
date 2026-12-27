## ADDED Requirements

### Requirement: Tables, lists, cards and trees write no look of their own

`Table`, `DataTable`, `ListItem`, `List`, `Divider`, `Accordion`, `SwipeableRow`, `Card` and `TreeView` SHALL read
no colour of the theme, no variant's colours, no type role, no spacing step and no shape step in their `Build`: each
part's look is its slot's. The census's lines for the nine SHALL be `kept:` ones, each saying why the look is the
component's own, and every member of the three slots SHALL move a cell the census draws.

#### Scenario: A look put back in a component

- **WHEN** `DataTable.Heading` sets a heading in `TypeRole.Caption` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A condition the census did not draw

- **WHEN** the census is run on a sorted, selectable `DataTable` and on a `TreeView` with a node carried over a row
- **THEN** `Sorted`, `Selected`, `DropInto` and `DropLine` each move a tree, and no member of `TableTheme` or
  `ListTheme` is listed as moving nothing
