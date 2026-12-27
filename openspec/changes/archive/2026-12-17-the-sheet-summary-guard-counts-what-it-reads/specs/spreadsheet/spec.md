## MODIFIED Requirements

### Requirement: The status bar sums what is selected

A status bar the app places beside the grid over the same controller SHALL show, while the selection
holds two or more cells in use, the Count of the cells in use it covers and, when one or more of them
hold a number, their Sum and their Average, each counted once however many ranges cover it, written in
the page's language and culture, the Sum and the Average as Excel's General format writes them in its
status bar: in eleven characters, the places that fit after the whole part, and in scientific notation
past them or where it keeps more of the value; no Sum and no Average where the sum passes what a decimal holds. The summary SHALL read the
cells the ranges cover or the cells in use, whichever are fewer, and read them again only when the ranges or the
document change. The controller SHALL count the cells the summary looks at (`SheetController.SummaryReads`), so what
the summary costs is read as a number of cells, the same on a quiet machine and a loaded one. A cell SHALL count as a
number when its value is a number or a date. In add mode the status bar SHALL say so.

#### Scenario: Sums in Portuguese

- **WHEN** the page's culture is `pt-BR`, B2 to B4 hold `7,01`, `14,02` and `texto`, and B2:B4 is
  selected
- **THEN** the status bar shows `Média: 10,515`, `Contagem: 3` and `Soma: 21,03`, on the web as on Photon

#### Scenario: One cell

- **WHEN** B2 holds `7` and B2 is selected
- **THEN** the status bar shows nothing

#### Scenario: A sum of eleven digits

- **WHEN** B2 and B3 hold `123456789,12` and `12345678901` in pt-BR, and B2:B3 is selected
- **THEN** the status bar shows `Soma: 12469135690` and `Média: 6234567845`

#### Scenario: A sum too small for the places

- **WHEN** B2 and B3 hold `0.0000000001` in en-US, and B2:B3 is selected
- **THEN** the status bar shows `Sum: 2E-10` and `Average: 1E-10`, where the places wrote `0`

#### Scenario: An average that does not end

- **WHEN** B2 to B4 hold `1`, `2` and `2`, and B2:B4 is selected
- **THEN** the status bar shows `Average: 1.666666667`, where a decimal's own text has 28 digits

#### Scenario: Ranges that overlap

- **WHEN** B2 and B3 hold `1` and `2`, and B2:B3 and B3:B4 are selected
- **THEN** the status bar shows `Sum: 3`, `Average: 1.5` and `Count: 2`

#### Scenario: A number with a thousands separator

- **WHEN** the page's culture is `en-US`, B2 and B3 hold `1,000` and `7,01`, and B2:B3 is selected
- **THEN** the status bar shows `Count: 2` and `Sum: 1000`, `7,01` being text there

#### Scenario: A whole sheet selected

- **WHEN** a sheet of 1,048,576 rows by 100 columns holds 100,000 cells in use, the whole sheet is selected and its
  summary read, and a key that moves nothing is pressed and the summary read again
- **THEN** the first read counts 100,000 cells read and the second none, on .NET as in the twin
