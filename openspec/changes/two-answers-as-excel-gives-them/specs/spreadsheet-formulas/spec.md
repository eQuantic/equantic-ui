# Spreadsheet formulas

## ADDED Requirements

### Requirement: MOD and TEXTJOIN answer what Excel answers at their edges

`MOD` SHALL be `#NUM!` where its number divided by its divisor is 1 125 900 000 000 or more on either side of zero,
whatever the size of the number. `TEXTJOIN` SHALL take the cells of a range of delimiters in turn, row by row, an empty
one among them writing nothing in its turn.

#### Scenario: The largest quotient MOD divides

- **WHEN** `=MOD(1125899999999,1)`, `=MOD(1125900000000,1)`, `=MOD(-1125900000000,1)`, `=MOD(1E+20,3)` and
  `=MOD(1E+16,1E+10)` are written into cells
- **THEN** they hold 0, `#NUM!`, `#NUM!`, `#NUM!` and 0

#### Scenario: An empty delimiter

- **WHEN** C1 holds `-`, C2 is empty, C3 holds `*`, and `=TEXTJOIN(C1:C3,TRUE,"a","b","c","d")` and
  `=TEXTJOIN(C2:C3,TRUE,"a","b","c")` are written into cells
- **THEN** they hold `a-bc*d` and `ab*c`

## MODIFIED Requirements

### Requirement: An argument that reads many values is computed cell by cell

Where a function reads an argument as many values, an operator or a function of one value over a range SHALL be computed
for each cell of it: a single row, column or value repeating along the other's, and a place past the shorter of two
other shapes being `#N/A`. `SUMPRODUCT` SHALL answer `#VALUE!` for arguments of different shapes and count a text, a
boolean or an empty place as 0. An argument over a whole column SHALL cost what the sheet holds. An argument of
more than 4 194 304 places, counted up to the last row and the last column that hold something, SHALL be `#NUM!`, and so
SHALL be the arguments of `SUMPRODUCT` whose places together are more. An argument whose computed texts hold more than
67 108 864 characters together SHALL be `#NUM!` on every target. The array a lookup
searches and the numbers `LARGE`, `SMALL` and `RANK.EQ` rank SHALL be read once, however many places are asked of them.
Nothing SHALL be written into a cell but the formula's own.

#### Scenario: A condition times a column

- **WHEN** A1:A3 hold `a`, `b` and `a`, B1:B3 hold 1, 2 and 3, and `=SUMPRODUCT((A1:A3="a")*B1:B3)`,
  `=SUMPRODUCT(--(A1:A3="a"),B1:B3)`, `=SUM((A1:A3="a")*B1:B3)`, `=SUMPRODUCT(1/COUNTIF(A1:A3,A1:A3))` and
  `=SUMPRODUCT(--(A:A=""))` are written into column C
- **THEN** they hold 4, 4, 4, 2 and 1048573

#### Scenario: Two arguments that are large together

- **WHEN** A1048576 and CZ1 alone hold a number and `=SUMPRODUCT(A1:Z1048576,CA1:CZ1048576)` is written into another cell
- **THEN** it holds `#NUM!`

#### Scenario: Outside such an argument

- **WHEN** the same sheet holds `=LEN(A1:A3)` in D2
- **THEN** D2 holds 1, the length of A2, and D3 stays empty

#### Scenario: Texts that are large together

- **WHEN** A1 holds a text of 30 000 characters and `=SUM(LEN(A1&ROW(1:99)))` and `=SUM(LEN(A1&ROW(1:1048576)))` are
  written into column E, in .NET and in a browser
- **THEN** they hold 2970189 and `#NUM!` in both
