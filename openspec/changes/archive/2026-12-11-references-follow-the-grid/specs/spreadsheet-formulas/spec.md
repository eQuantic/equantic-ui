## ADDED Requirements

### Requirement: References follow inserted and deleted rows and columns

An insert of rows or columns SHALL move every reference past the inserted band by its size, anchored or not, and SHALL
widen a range the band falls inside; a band inserted at a range's first row or column SHALL move the range, and one
inserted just after its last SHALL leave it. A delete SHALL move every reference past the deleted band back, SHALL
shrink a range that crosses the band, and SHALL turn a reference wholly inside the band into `#REF!` in the formula's
text, its value then being `#REF!`. Every formula SHALL be recalculated where its text or what it reads changed. An
undo SHALL give back each formula's text and value exactly as before the step.

#### Scenario: An insert moves references

- **WHEN** B1 holds `=A5`, C1 holds `=$A$5`, D1 holds `=SUM(A2:A10)`, and two rows are inserted at row 3
- **THEN** B1 holds `=A7`, C1 holds `=$A$7` and D1 holds `=SUM(A2:A12)`

#### Scenario: Inserted at a range's edges

- **WHEN** D1 holds `=SUM(A2:A10)` and a row is inserted at row 2, then the step is undone and a row is inserted at
  row 11
- **THEN** D1 holds `=SUM(A3:A11)` after the first and `=SUM(A2:A10)` after the second

#### Scenario: A deleted cell is #REF!

- **WHEN** B1 holds `=A5+1` and row 5 is deleted
- **THEN** B1 holds `=#REF!+1` and the value `#REF!`

#### Scenario: A range across a delete

- **WHEN** D1 holds `=SUM(A2:A10)` and rows 4 and 5 are deleted, and E1 holds `=SUM(B2:B3)` and rows 2 to 3 are then
  deleted
- **THEN** D1 holds `=SUM(A2:A8)` after the first delete, and E1 holds `=SUM(#REF!)` and `#REF!` after the second

#### Scenario: A formula that moves with its row

- **WHEN** C5 holds `=A5*2` and a row is inserted at row 3
- **THEN** C6 holds `=A6*2`

#### Scenario: The delete undone

- **WHEN** B1 holds `=A5+1`, A5 holds 4, row 5 is deleted and the step is undone
- **THEN** A5 holds 4 and B1 holds `=A5+1` and 5

### Requirement: References follow fills, copies and moves

A fill (the handle, ⌘D, ⌘R), Ctrl+Enter over a selection and a paste of what the sheet itself copied SHALL write each
formula with its relative references shifted by the distance from its source and its anchored row or column held. A
relative reference shifted before the first row or column SHALL become `#REF!`. The fill handle SHALL copy a formula
in this way and never count it as a series. A paste of text that came from elsewhere SHALL be written as typed. A
copy SHALL put on the clipboard what the copied cells show, and SHALL end as Excel's copy mode does: Escape, any edit of
the sheet's cells (an entry committed or cancelled, a clear, a fill, Ctrl+Enter, a paste of other text, an insert, a delete or a
move), an undo, a redo or a new copy, while two pastes of a live copy SHALL both relocate it; a cut SHALL end at its first
paste, and a paste of its text after that SHALL do nothing, as Excel empties its clipboard; a resize of a row or a
column SHALL NOT end a copy. After a copy ends a paste SHALL be text. Moving a range
SHALL leave the moved formulas' text as it was and SHALL make every reference into the moved range follow it, as one
undo step. A reference to a single cell the move overwrites SHALL become `#REF!`, and so SHALL a range every cell of
which is overwritten; a range overwritten in part SHALL keep its text, as Excel's move does.

#### Scenario: Filled down and across

- **WHEN** B1 holds `=A1*2` and is filled down to B3, and C1 holds `=$A$1*A1+A$1+$A1` and is filled right to D1
- **THEN** B2 holds `=A2*2`, B3 holds `=A3*2`, and D1 holds `=$A$1*B1+B$1+$A1`

#### Scenario: Ctrl+Enter

- **WHEN** B1:B3 is selected, `=A1` is typed and Ctrl+Enter is pressed
- **THEN** B1, B2 and B3 hold `=A1`, `=A2` and `=A3`

#### Scenario: Off the grid

- **WHEN** B2 holds `=A1` and is copied and pasted into A1
- **THEN** A1 holds `=#REF!`

#### Scenario: Copied and pasted inside the sheet, and from elsewhere

- **WHEN** C1 holds `=A1` with A1 holding 7, C1 is copied and pasted into C5, and then the text `=A1` from another
  application is pasted into C6
- **THEN** C5 holds `=A5`, C6 holds `=A1`, and the clipboard held `7` after the copy

#### Scenario: The copy ended

- **WHEN** C1 holds `=A1` and shows 0, C1 is copied, Escape is pressed, and the text `0` is pasted into C5
- **THEN** C5 holds `0`

#### Scenario: A move overwrites what it lands on

- **WHEN** D3:D5, G3:G5 and J3:J5 hold 1, 2 and 3, E1 holds `=SUM(D3:D5)`, F1 `=D4`, H1 `=SUM(G3:G5)` and K1
  `=SUM(J3:J5)`, and A1 is moved to D4, A2 to G3 and A5:A7 to J3
- **THEN** F1 holds `=#REF!`, E1 keeps `=SUM(D3:D5)`, H1 keeps `=SUM(G3:G5)`, and K1 holds `=SUM(#REF!)`, as Excel's do

#### Scenario: A moved range takes its references along

- **WHEN** A1 holds 5, B1 holds `=A1`, C1 holds `=A1*2`, and the range A1 is moved to D4, then C1 is moved to C5
- **THEN** B1 holds `=D4` and 5, and C5 holds `=D4*2` and 10
