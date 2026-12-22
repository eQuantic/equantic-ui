## MODIFIED Requirements

### Requirement: An entry is in Enter mode or Edit mode

An entry begun by typing into a cell, by a composition, by Backspace or by a date or time chord SHALL
be in Enter mode, where ←, →, ↑ and ↓, with or without Shift, SHALL commit the entry and move the active
cell (Shift stretching the selection). An entry begun with F2, with a double click or with a press in
the formula bar SHALL be in Edit mode, where those keys SHALL move the entry's caret. An entry a calculator
assists SHALL also be in Point mode while an arrow or a press points a reference into it (`spreadsheet-formulas`,
"Point mode writes a reference from the grid"). F2 while editing SHALL switch Enter mode to Edit mode, Edit mode to
Enter mode, and Point mode to Edit mode, and a press inside the editor SHALL switch to Edit mode. The mode
SHALL be readable by the app, so a status line can show it, and `SheetEditMode` SHALL keep the values it had,
`Point` appended after them.

#### Scenario: An arrow in Enter mode

- **WHEN** B2 is active, `7` is typed and → is pressed
- **THEN** B2 holds `7` and C2 is the active cell

#### Scenario: An arrow in Edit mode

- **WHEN** B2 holds `78`, F2 is pressed and ← is pressed
- **THEN** B2 is still being edited and the caret stands between `7` and `8`

#### Scenario: F2 toggles

- **WHEN** B2 is active, `7` is typed, F2 is pressed and ← is pressed
- **THEN** B2 is still being edited in Edit mode, with the caret before `7`

#### Scenario: The modes keep their numbers

- **WHEN** the enum's values are read
- **THEN** `Enter` is 0, `Edit` is 1 and `Point` is 2

## ADDED Requirements

### Requirement: The sheet's surface offers and explains over its grid

The sheet's surface SHALL carry what it offers at the entry's caret (a list of options at a point of its own
coordinates, with the option the keyboard is on) and what it explains there (notes at points of its own coordinates),
with the meaning a code surface gives them: the door SHALL name the list and point at its highlighted option, a press
on the list or on a note SHALL be theirs and never the grid's, and both SHALL be drawn over the grid and the caret, on
the web and on Photon, by the same lowering the code surface's are drawn with.

#### Scenario: A press on an option is not a press on the grid

- **WHEN** a list of options shows over the grid while a cell is edited, and its second option is pressed
- **THEN** the option's action runs, the cell is still being edited, and the grid's selection has not moved

#### Scenario: The door points at the highlighted option

- **WHEN** a list of options shows over the grid with its first option highlighted, on the web
- **THEN** the sheet's door carries `aria-autocomplete="list"`, `aria-controls` naming the list, and
  `aria-activedescendant` naming the first option

#### Scenario: Photon reads the highlighted option

- **WHEN** a list of options shows over the grid with its first option highlighted, on Photon
- **THEN** the semantics tree holds the list's options with the first one selected
