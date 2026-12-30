## ADDED Requirements

### Requirement: A press lands on the cell drawn under it, whatever scale the sheet is drawn at

A `Spreadsheet` drawn at another size than it is laid out at SHALL take a press, a drag and a release at the cell, the header
and the fill handle drawn under the point, on both targets.

#### Scenario: A sheet drawn at half its size

- **WHEN** a sheet stands under a scale of a half, and a person presses on its cell D3
- **THEN** D3 is the active cell
