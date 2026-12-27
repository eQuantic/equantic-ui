# navigable-composites Specification

## Purpose
How a composite that keeps the focus on its one stop (a `Navigable`: a tree, a grid) lives beside a field
inside it: the field keeps the keys typed into it, and the composite takes the keyboard back when the field
closes, on the web as on Photon.

## Requirements

### Requirement: A key typed into a field inside a composite is the field's

A key typed into a text field inside a `Navigable` (an arrow, Home, End, a letter) SHALL reach the field alone: the
composite SHALL neither move nor search on it, on the web as on Photon. A press inside such a field SHALL put the
caret where it pressed and leave the keyboard in the field.

#### Scenario: Typing in a tree's rename field

- **WHEN** a text field inside a tree has the keyboard and the person types `a` and presses ArrowLeft
- **THEN** the field holds the `a` with its caret moved left, and the tree's active item did not move

### Requirement: A composite takes the keyboard back on request

A `Navigable` wrapped in a `Focus` whose node is asked with `RequestFocus()` SHALL take the keyboard to its one
stop after the next write, on the web as on Photon. A composite mounted with a node nobody asked SHALL take
nothing. The composite's own version counter is gone: the request is the node's.

#### Scenario: A field inside the tree closes by Enter

- **WHEN** a field inside a tree has the keyboard, and the tree is built again without the field after its
  handler called `RequestFocus()` on the node of the `Focus` around the tree's `Navigable`
- **THEN** the tree's one stop has the keyboard

#### Scenario: A tree mounted

- **WHEN** a tree is built for the first time, its `Focus` holding a node nobody asked
- **THEN** the keyboard stays where it was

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
there after that component renders alone. A component that is a cell, or stands inside one, SHALL still be lowered alone,
unless it was a cell and draws none: the composite's cells are then counted again.

#### Scenario: A row that is a component renders alone

- **WHEN** a row component of a grid, of a grid's header or of a tree changes a state of its own, and nothing above it
  renders
- **THEN** its cells carry the ids, or the role, the composite gave them

#### Scenario: A component inside a cell renders alone

- **WHEN** a component inside a grid's cell, or one that is the cell, changes a state of its own
- **THEN** it is the one component lowered again, and the cell keeps its id

#### Scenario: A cell that stops being one

- **WHEN** a component that is a grid's cell draws something that is no cell, in a render of its own
- **THEN** what it drew carries no id of the grid's, and the cells after it are counted as a whole render counts them

### Requirement: A composite inside a cell keeps the ids of its cells

A grid or a tree that stands inside a cell of another composite SHALL keep the ids it gave its own cells, and the outer
composite SHALL count its cells without them, in the server's markup, in the browser's, and where Photon looks for the
active cell a key asks the menu or the lift of.

#### Scenario: A calendar open in a grid's cell

- **WHEN** a cell of a grid holds a date field whose calendar is open
- **THEN** the calendar's active descendant is its own active day, and the grid's is the cell its position says

#### Scenario: The menu key over the cell after a grid

- **WHEN** a grid on Photon has the focus, its second cell holds a grid of two days, its active cell is the third, and the
  person presses the menu key
- **THEN** the third cell's target hears the request, and no day's does
