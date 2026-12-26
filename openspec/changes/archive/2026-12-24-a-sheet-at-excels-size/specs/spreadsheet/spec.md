# Spreadsheet

## ADDED Requirements

### Requirement: An insert keeps every cell on the sheet

An insert of rows or columns that would move a cell holding something past the sheet's last row or column SHALL be
refused, as Excel refuses it: no cell, size or line of the sheet SHALL change, no undo step SHALL be recorded, a copy the
sheet remembers SHALL stay, and the command SHALL answer that it did nothing. A sheet SHALL have at most Excel's
1 048 576 rows and 16 384 columns, whoever sets its size, and an insert on a full sheet SHALL leave it at that size. A
delete SHALL take the lines the sheet has from the one it names, and SHALL answer that it did nothing where there is
none. The undo of an insert or a delete SHALL give back the sheet's lines and the sizes its lines had, the undo of a paste
that made the sheet longer or wider SHALL give back the size it had, and a redo SHALL write no cell outside the sheet.
What an undo step keeps for this SHALL cross with it to the browser, and the undo or the redo of a step that says no size
of the sheet, as one an app pushes onto the history may, SHALL leave the sheet the size the step makes it.

#### Scenario: A column inserted with XFD in use

- **WHEN** a sheet of Excel's size holds 5 in XFD1 and 7 in A2, and a column is inserted at A
- **THEN** the insert answers `false`, XFD1 holds 5, A2 holds 7, and there is nothing to undo

#### Scenario: A row inserted with the last row in use

- **WHEN** a sheet of Excel's size holds `z` in B1048576 and a row is inserted at row 1
- **THEN** the insert answers `false` and B1048576 holds `z`

#### Scenario: An insert and its undo on a full sheet

- **WHEN** a sheet of Excel's size has XFD 150 wide and empty, a column is inserted at A, and the insert is undone
- **THEN** the sheet has 16 384 columns after each, and XFD is 150 wide again

#### Scenario: A band past the last column

- **WHEN** a sheet of 12 columns deletes 9 columns from the eleventh, and then one from the eleventh
- **THEN** the sheet has 10 columns, and the second delete answers `false`

#### Scenario: A paste past the last row, undone and done again

- **WHEN** a sheet of 100 rows takes an inserted row and then 50 lines pasted in row 100, both are undone and both done again
- **THEN** the sheet has 100 rows after the undos and 149 after the redos, and holds every pasted line

#### Scenario: A step the server loaded, undone in the browser

- **WHEN** a page loads the step of a column deleted with its width of 150, and the browser undoes it
- **THEN** the sheet has the column back, 150 wide

#### Scenario: A step an app pushed with no size

- **WHEN** an app pushes a step that changes a cell of a sheet of 100 rows by 26 columns, and it is undone and done again
- **THEN** the sheet has 100 rows and 26 columns after each

### Requirement: A copy costs what the selection holds

A copy, a cut and a paste of what the sheet copied SHALL read the cells the selection and its destination hold, and
never each cell they span. The text of a selection that reaches the sheet's last row SHALL end at the last of its rows
that holds something, and the text of one that reaches the last column at the last of its columns that does; any other
selection SHALL be written whole. A text that ends before its selection does SHALL end with a line break, as Excel's does,
and so SHALL one whose last line is empty, since what reads it takes the last line break for the end; the same words with
no line break after them SHALL NOT be taken for that copy. A paste of what the sheet itself copied SHALL span the copied
selection, emptying the cells its empty ones land on, wherever its text ended. A selection that holds nothing SHALL copy as
an empty line at least, which pastes as an empty cell. A selection whose text would be longer than 536 870 888 characters SHALL copy
nothing, a cut of it SHALL empty nothing, and the copy before it SHALL stay.

#### Scenario: The whole sheet

- **WHEN** a sheet of Excel's size holds `x` in B2 alone, and is selected whole and copied
- **THEN** the clipboard's text is an empty line and then an empty cell, `x` and a line break

#### Scenario: A whole column pasted

- **WHEN** a sheet of 100 rows holds `a1` in A1 and `goes` in B51, column A is selected and copied, and pasted in B1
- **THEN** the text is `a1` and a line break, B1 holds `a1`, B51 is empty, and B1:B100 is selected

#### Scenario: The same word from another program

- **WHEN** column A holds `Total` alone and is copied, another program then copies the word `Total`, and it is pasted in B1
- **THEN** B1 holds `Total` and no other cell of column B changes

#### Scenario: A range inside the sheet

- **WHEN** B1 holds `b1`, A3 holds `a3`, and A1:C4 is copied from a sheet of 100 rows and 26 columns
- **THEN** the text has four lines of three cells

#### Scenario: A column that ends in an empty cell

- **WHEN** A1 holds `x`, A2 holds nothing, and A1:A2 is copied and pasted in A1 of another sheet that holds a value in A2
- **THEN** A1 of that sheet holds `x`, its A2 is empty, and A1:A2 is selected

#### Scenario: An empty cell copied over a full one

- **WHEN** an empty cell is copied, on Photon or in the browser, and pasted over a cell that holds `goes`
- **THEN** the cell is empty

#### Scenario: More than a text holds

- **WHEN** a sheet of Excel's size holds `x` in B2 and `y` in XFD1048576, and is selected whole and cut
- **THEN** nothing is copied, and both cells hold what they held
