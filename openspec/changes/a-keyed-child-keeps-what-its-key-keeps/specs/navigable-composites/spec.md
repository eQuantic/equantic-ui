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
