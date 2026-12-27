# Catalog customization

## ADDED Requirements

### Requirement: A table is told what its rows are

A `Table` SHALL know a row by what `rowKey` answers for its index, so rows handed in another order are the same rows moved,
with what they hold. It SHALL keep a row as it was drawn while what `rowValue` answers for its index, the number of columns
and the table's style are equal to the ones before. Told neither, it SHALL draw every row each time it builds, and what it
draws SHALL be the same either way.

#### Scenario: An edit of one cell

- **WHEN** a table told its rows' keys and values builds again with one row's value changed
- **THEN** the cells of that row alone are drawn, on every target

#### Scenario: A sort

- **WHEN** the same table builds again with its rows in another order
- **THEN** no cell is drawn, and the keyboard stays in the row it was in
