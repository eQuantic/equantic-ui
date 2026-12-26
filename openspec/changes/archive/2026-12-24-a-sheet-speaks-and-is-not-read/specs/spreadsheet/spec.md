## MODIFIED Requirements

### Requirement: The grid announces each move and each growing range

The grid SHALL announce, politely and without moving the reader's focus, what changed when the active
cell or the active range changes: when the active range changes and covers more than one cell (Shift
stretching it, a drag drawing it, a header selecting a band), the range's address and its size in rows
and columns; otherwise, when the active cell moves, its address and its value as the cell shows it, or
the word for blank when it is empty. The words SHALL be in the page's culture, as every string of the
SDK is. Nothing SHALL be announced when neither changed, and the grid SHALL announce nothing of its own
while an entry is open in a cell. On Photon an announcement made within a second of the last one SHALL be
said when that second ends, with the grid's state at that time. A sheet that has just appeared SHALL announce nothing
until it moves. The surface's field SHALL hold what the grid says now and SHALL be read before the grid's cells, on every
target, and what was announced SHALL be found nowhere else on the page: on the web the region it is said through SHALL be
drawn empty and SHALL be emptied again half a second after it speaks.

#### Scenario: An arrow

- **WHEN** the active cell is B2 and the user presses ↓, B3 holding `14,02`
- **THEN** the grid announces `B3, 14,02`

#### Scenario: A blank cell

- **WHEN** the active cell moves to an empty C3
- **THEN** the grid announces `C3, blank`

#### Scenario: A growing range in Portuguese

- **WHEN** the page's culture is pt-BR, the active cell is B3, and the user presses Shift+→ and then
  Shift+↓ twice
- **THEN** the grid's last announcement is `B3:C5, 3 linhas por 2 colunas`

#### Scenario: A header

- **WHEN** the sheet has 50 rows and the user presses the header of column C
- **THEN** the grid announces `C1:C50, 50 rows by 1 column`

#### Scenario: Quick arrows on Photon

- **WHEN** the user presses → three times within half a second on Photon
- **THEN** the first move is announced at once, the cell the third one reached is announced when the
  second after the first announcement ends, and the second move is never announced

#### Scenario: A move said once

- **WHEN** the active cell moves to B3 holding `14,02` in a browser, and half a second passes
- **THEN** a reader heard `B3, 14,02`, the surface's field holds it, and the page holds it in no other place but the cell

#### Scenario: A sheet reached by navigating

- **WHEN** a screen with a spreadsheet replaces another one
- **THEN** nothing is announced, and the first arrow after it announces the cell it reached
