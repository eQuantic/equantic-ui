## ADDED Requirements

### Requirement: Each reference is coloured in the entry and outlined on the grid

While a claimed input is edited, each reference in the cell editor and in the formula bar SHALL be drawn in a colour
of the theme's sheet slot, the same reference in the same colour, distinct references in the slot's colours in order
of first appearance, and the range each names SHALL be outlined on the grid in the same colour, on both targets. The
slot's colours SHALL default to the theme's data series.

#### Scenario: Three references

- **WHEN** `=A1+B2:C3+A1` is being typed into D5
- **THEN** both `A1` are drawn in the first reference colour and `B2:C3` in the second, A1 is outlined in the first and
  B2:C3 in the second, in the cell editor, in the formula bar and on the grid, on the web and on Photon

#### Scenario: A theme's colours

- **WHEN** the app's theme names its sheet slot's reference colours
- **THEN** the references and their outlines are drawn in those colours

### Requirement: Point mode writes a reference from the grid

While a claimed input is edited in Enter mode with the caret where an operand may start (after `=`, an operator, `(`
or the argument separator), an arrow SHALL write the reference of the cell it moves a point cursor to, Shift with an
arrow SHALL extend it to a range, a press on a cell SHALL write that cell's reference and a drag the range it covers,
and the next character typed SHALL leave the reference written and Point mode. F2 SHALL switch between Point mode and
Edit mode.

#### Scenario: Arrows and Shift

- **WHEN** B1 is active, `=` is typed, ↓ is pressed, then Shift+↓
- **THEN** the entry reads `=B2`, then `=B2:B3`

#### Scenario: A press after an operator

- **WHEN** the entry reads `=B2:B3+` and D4 is pressed
- **THEN** the entry reads `=B2:B3+D4`, and Enter commits it

### Requirement: F4 cycles a reference's anchors

F4 (⌘T on a Mac, as Excel's) SHALL change the reference at or before the caret from relative to absolute, to an
anchored row, to an anchored column, and back to relative, a range's two ends together.

#### Scenario: The cycle

- **WHEN** the entry reads `=A1` with the caret after it and F4 is pressed four times
- **THEN** it reads `=$A$1`, `=A$1`, `=$A1` and `=A1` in turn

### Requirement: Function names complete and their arguments are hinted

While a claimed input is edited, a name being typed SHALL be completed from the catalogue's names as the entry shows
them in the culture (as the calculator's `Display` writes them), the app's own included, and accepting one SHALL write
the name and `(`. Inside a call, a hint SHALL show the function's parameters with the culture's argument separator and
the parameter the caret is in marked.

#### Scenario: Completion

- **WHEN** `=sum` is typed in `en-US`
- **THEN** the list offers the catalogue's names that start with `SUM` in alphabetical order, `SUM` first and selected,
  and Tab writes `=SUM(`

#### Scenario: The argument hint

- **WHEN** `=SUM(1,` is typed in `en-US`
- **THEN** the hint shows `SUM(number1, [number2], …)` with `[number2]` marked
