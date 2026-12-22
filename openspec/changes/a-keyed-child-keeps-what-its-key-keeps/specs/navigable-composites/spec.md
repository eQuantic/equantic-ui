# Spec delta

## ADDED Requirements

### Requirement: A keyed row of a grid keeps its cells across a reorder

The element the web lowers a grid's row inside SHALL carry the row's key, on the server and in the browser alike, so a
rebuild that reorders a grid's keyed rows SHALL keep each row's element, and its cells' with it. A key that a row
component's build gives its own root SHALL stay on that root.

#### Scenario: A grid's rows rotate

- **WHEN** a navigable of three keyed rows, each of one cell, is rebuilt with its rows rotated
- **THEN** each cell is the element it was, in the rows' new order

#### Scenario: A row that keys its own root renders alone

- **WHEN** a row component of no key changes the key its build gives its own root, in a render of its own, and the page
  then renders again with nothing changed
- **THEN** the row's cells are the elements they were before the page's render

### Requirement: What a composite wrote into a row outlives a render of the row's own

A composite gives the cells of its rows the ids its active descendant names, and a header row's cells their
`columnheader` role. Where the row is a component, or a component stands between the row and its cells, those SHALL be
there after that component renders alone. A component that is a cell, or stands inside one, SHALL still be lowered alone.

#### Scenario: A row that is a component renders alone

- **WHEN** a row component of a grid, of a grid's header or of a tree changes a state of its own, and nothing above it
  renders
- **THEN** its cells carry the ids, or the role, the composite gave them

#### Scenario: A component inside a cell renders alone

- **WHEN** a component inside a grid's cell, or one that is the cell, changes a state of its own
- **THEN** it is the one component lowered again, and the cell keeps its id
