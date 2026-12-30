## ADDED Requirements

### Requirement: A cell's list and hint stand whole past the sheet's edge

The list of names and the hint of a call shown while a cell is edited SHALL be drawn over the page and placed in the
window's room, as a code editor's are (`code-editor`), the hint under the cell when the window has room there and above
it otherwise. They SHALL leave with their cell: while it is scrolled out of the cells the sheet shows, under its headers
included, neither SHALL be drawn.

#### Scenario: A formula in the last row the sheet shows

- **WHEN** `=co` is typed in a cell of the last row in view, with 300 of the page under the sheet
- **THEN** the list stands whole under the cell, past the sheet's bottom edge, and each name can be pressed

#### Scenario: The cell scrolled under the headers

- **WHEN** the hint of a call shows and the sheet is scrolled until the cell is under its headers
- **THEN** the hint is not drawn, and it shows again as the cell comes back
