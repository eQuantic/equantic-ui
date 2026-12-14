## MODIFIED Requirements

### Requirement: The function catalogue is a registry an app adds to in C#

The calculator SHALL take its functions from a catalogue, `FormulaCatalog.Standard` when it is given none, and a name
SHALL be found in any case. `FormulaCatalog.Standard` SHALL hold four tiers and no other function. Tier 1, math,
statistics, logic, text and information: `SUM`, `PRODUCT`, `ABS`, `ROUND`, `ROUNDUP`, `ROUNDDOWN`, `INT`, `TRUNC`, `MOD`,
`POWER`, `SQRT`, `SIGN`, `PI`, `AVERAGE`, `COUNT`, `COUNTA`, `COUNTBLANK`, `MIN`, `MAX`, `IF`, `AND`, `OR`, `NOT`,
`IFERROR`, `IFNA`, `TRUE`, `FALSE`, `LEN`, `LEFT`, `RIGHT`, `MID`, `UPPER`, `LOWER`, `TRIM`, `CONCAT`, `CONCATENATE`,
`ISBLANK`, `ISNUMBER`, `ISTEXT`, `ISERROR`, `ISNA` and `NA`. Tier 2, statistics, logic and text: `SUMIF`, `SUMIFS`,
`COUNTIF`, `COUNTIFS`, `AVERAGEIF`, `AVERAGEIFS`, `MAXIFS`, `MINIFS`, `MEDIAN`, `MODE.SNGL`, `STDEV.S`, `STDEV.P`,
`VAR.S`, `VAR.P`, `LARGE`, `SMALL`, `RANK.EQ`, `SUMPRODUCT`, `IFS`, `SWITCH`, `XOR`, `FIND`, `SEARCH`, `SUBSTITUTE`,
`REPLACE`, `REPT`, `EXACT`, `VALUE`, `TEXTJOIN`, `PROPER`, `CEILING.MATH`, `FLOOR.MATH`, `EXP`, `LN`, `LOG`, `LOG10`,
`RAND` and `RANDBETWEEN`. Tier 3, dates over Excel's serials: `DATE`, `TIME`, `YEAR`, `MONTH`, `DAY`, `HOUR`, `MINUTE`,
`SECOND`, `TODAY`, `NOW`, `WEEKDAY`, `WEEKNUM`, `EDATE`, `EOMONTH`, `DATEDIF`, `DAYS`, `NETWORKDAYS`, `WORKDAY`,
`DATEVALUE` and `TIMEVALUE`. Tier 4, lookup and reference: `VLOOKUP`, `HLOOKUP`, `XLOOKUP`, `MATCH`, `XMATCH`, `INDEX`,
`CHOOSE`, `ROW`, `COLUMN`, `ROWS`, `COLUMNS`, `OFFSET` and `INDIRECT`. `RAND`, `RANDBETWEEN`, `TODAY`, `NOW`, `OFFSET`
and `INDIRECT` SHALL be volatile, and no other built-in; a function the catalogue does not hold SHALL be `#NAME?`. An
app SHALL add a function of its own in C# with a name, its parameters and a delegate from its arguments to a value, and
the function SHALL compute alike on both targets. Adding a name the catalogue already holds, or one no formula could
call (a name starts with a letter or an underscore and holds letters, digits, underscores and points), SHALL be refused
with an `ArgumentException` naming it, and `Without(name)` SHALL answer a catalogue without that function, for an app that
means to replace it. A function's arguments SHALL be read as numbers, text, booleans, values or flattened ranges, and
the first error an argument holds SHALL be the function's result. An app's function that throws SHALL hold `#VALUE!`,
and the step SHALL go on.

#### Scenario: Math as Excel rounds

- **WHEN** `=ROUND(2.5,0)`, `=ROUND(-2.5,0)`, `=ROUND(2.675,2)`, `=ROUND(1.005,2)`, `=MOD(-3,2)`, `=INT(-2.5)` and
  `=TRUNC(-2.5)` are written into cells
- **THEN** they hold 3, -3, 2.68, 1.01, 1, -3 and -2

#### Scenario: Aggregates over a range

- **WHEN** A1, A2 and A3 hold `1`, `x` and `TRUE`, and `=SUM(A1:A3)`, `=COUNT(A1:A3)`, `=COUNTA(A1:A3)`,
  `=SUM(1,"2",TRUE)` and `=AVERAGE(A2:A3)` are written into column B
- **THEN** they hold 1, 1, 3, 4 and `#DIV/0!`

#### Scenario: Logic and text

- **WHEN** `=IF(FALSE,1)`, `=IFERROR(1/0,"none")`, `=LEN("héllo")`, `=MID("Excel",2,3)`, `=TRIM("  a   b ")` and
  `=CONCAT("a",1,TRUE)` are written into cells
- **THEN** they hold `FALSE`, `none`, 5, `xce`, `a b` and `a1TRUE`

#### Scenario: An app's own function

- **WHEN** the calculator is built with `FormulaCatalog.Standard.With(new FormulaFunction("COMMISSION",
  [new FormulaParameter("amount")], args => SheetValue.FromNumber(args.Number(0) * 0.05)))`, and
  `=COMMISSION(200)` and `=COMMISSION("x")` are written into cells
- **THEN** they hold 10 and `#VALUE!`, in the browser and on Photon

#### Scenario: A name already taken

- **WHEN** an app adds a function named `SUM` to `FormulaCatalog.Standard`
- **THEN** the call throws an `ArgumentException` naming `SUM`

#### Scenario: A name replaced on purpose

- **WHEN** an app builds `FormulaCatalog.Standard.Without("Sum").With(new FormulaFunction("SUM", …))`
- **THEN** the catalogue holds the app's `SUM`, and `FormulaCatalog.Standard` still holds its own

#### Scenario: Statistics, logic and text

- **WHEN** A1:A3 hold 1, 2 and 3, B1:B3 hold `a`, `b` and `a`, and `=SUMIF(B1:B3,"a",A1:A3)`, `=COUNTIF(A1:A3,">1")`,
  `=MEDIAN(A1:A3)`, `=XOR(TRUE,TRUE)`, `=SUBSTITUTE("a-b-c","-","+")`, `=PROPER("hello world")`,
  `=TEXTJOIN("-",TRUE,"a","","b")` and `=LOG10(100)` are written into column C
- **THEN** they hold 4, 2, 2, `FALSE`, `a+b+c`, `Hello World`, `a-b` and 2

#### Scenario: Dates

- **WHEN** `=DATE(2024,1,31)`, `=DATE(2024,1,31)+1`, `=DATE(2024,3,1)-DATE(2024,1,31)`, `=EDATE(DATE(2024,1,31),1)` and
  `=WEEKDAY(DATE(2024,1,31))` are written into cells
- **THEN** they hold the date serial 45322, the date of 1 February 2024, the number 30, the serial 45351 (29 February
  2024, the month's last day) and 4

#### Scenario: Lookup and reference

- **WHEN** A1:A3 hold `a`, `b` and `c`, B1:B3 hold 1, 2 and 3, and `=VLOOKUP("b",A1:B3,2,FALSE)`,
  `=VLOOKUP("z",A1:B3,2,FALSE)`, `=MATCH("c",A1:A3,0)`, `=INDEX(B1:B3,2)` and `=ROWS(A1:B3)` are written into column C
- **THEN** they hold 2, `#N/A`, 3, 2 and 3

#### Scenario: The standard catalogue

- **WHEN** an app reads `FormulaCatalog.Standard.Functions`, and `=LOG10(100)` and `=DATE(2024,1,31)` are written into
  cells of a sheet whose calculator was given no catalogue
- **THEN** it lists the 113 functions of the four tiers, each named in capitals, `RAND`, `RANDBETWEEN`, `TODAY`, `NOW`,
  `OFFSET` and `INDIRECT` the only volatile ones, and the cells hold 2 and the date serial 45322

#### Scenario: A function the catalogue does not hold

- **WHEN** `=FILTER(A1:A3,B1:B3>1)` and `=foo(1)` are written into cells
- **THEN** both hold `#NAME?`

#### Scenario: An app's function that throws

- **WHEN** an app's function `BOOM` throws for the argument `"a"`, A1 holds 2, B1 holds `=A1*10`, and `=BOOM("a")` is
  written into A1
- **THEN** A1 and B1 hold `#VALUE!`, and an undo gives back 2 and 20

#### Scenario: A name no formula could call

- **WHEN** an app adds a function named `TAX-2026`, then one named `TAX2026`
- **THEN** the first is refused with an `ArgumentException` naming it, and `=TAX2026(A1)` calls the second

### Requirement: A formula is stored in Excel's form and shown in the culture's

A cell SHALL hold a formula in Excel's own form: `.` as the decimal separator, `,` between arguments, `TRUE` and
`FALSE`, English error codes and function names. The cell editor and the formula bar SHALL show it in the culture's
form: the culture's decimal separator (`NumberFormatInfo.NumberDecimalSeparator`), with no grouping; the culture's
list separator (`TextInfo.ListSeparator`) between arguments, or a semicolon where the culture's list separator is its
decimal separator (macOS's data for `en-PT` writes a comma as both); the words for true and false the sheet reads, in
capitals; and each built-in function's name in the culture's language, read from the package's resources through
.NET's resource lookup (Portuguese, Spanish, French and German, and English where no resource names it), an app's own
function keeping its name. References, error codes and the text inside quotes SHALL be shown as they are stored. A
formula typed in the culture's form SHALL be stored in Excel's, and one that cannot be read in it SHALL be refused as
any formula that does not parse. A sheet SHALL hold the same formulas and compute the same values whatever culture
reads it, and a change of the sheet's words for true and false SHALL recalculate the formulas whose values are written
in them.

#### Scenario: Typed in Portuguese

- **WHEN** the culture is `pt-BR` and `=SOMA(1,5;2)` is typed into A1 and committed
- **THEN** A1 holds the input `=SUM(1.5,2)` and the value 3.5, and the formula bar shows `=SOMA(1,5;2)`

#### Scenario: The same sheet in two cultures

- **WHEN** A1 holds `=IF(TRUE,1.5,0)` and the page's culture is `en-US`, then `de-DE`
- **THEN** the formula bar shows `=IF(TRUE,1.5,0)`, then `=WENN(WAHR;1,5;0)`, and A1 holds 1.5 in both

#### Scenario: The list separator is the culture's own

- **WHEN** `=SUM(1.5,2)&"a;b,c"` is shown in `de-CH`, `ja-JP` and a culture whose decimal and list separators are
  both a comma
- **THEN** it reads `=SUMME(1.5;2)&"a;b,c"`, `=SUM(1.5,2)&"a;b,c"` and `=SUM(1,5;2)&"a;b,c"`, and each, typed, is
  stored as `=SUM(1.5,2)&"a;b,c"`

#### Scenario: Names in each language

- **WHEN** A1 holds `=SUM(1.5,2)` and the page's culture is `es-ES`, then `fr-FR`
- **THEN** the formula bar shows `=SUMA(1,5;2)`, then `=SOMME(1,5;2)`, and each, typed, is stored as `=SUM(1.5,2)`

#### Scenario: An app's own function keeps its name

- **WHEN** the catalogue holds the app's `COMMISSION` and A1 holds `=COMMISSION(200)` in `pt-BR`
- **THEN** the formula bar shows `=COMMISSION(200)`

#### Scenario: The words for true and false changed

- **WHEN** A1 holds `=TRUE&""` and the sheet's words become `VERDADEIRO` and `FALSO`
- **THEN** A1 holds the text `VERDADEIRO`

#### Scenario: The same on both targets

- **WHEN** the fixture's formulas run in `en-US`, `pt-BR`, `de-DE` and `fr-FR`
- **THEN** the engine in .NET and its twin in the browser hold the same value for every formula, and show the same text

## ADDED Requirements

### Requirement: Volatile built-ins read the sheet's clock and are recalculated in every step

`TODAY` and `NOW` SHALL read the date and the time from the sheet controller's clock (`SheetController.Now`), which an
app or a test may set, and answer them as Excel's serials. `RAND`, `RANDBETWEEN`, `TODAY`, `NOW`, `OFFSET` and
`INDIRECT` SHALL be recalculated in every step, with what follows them. `INDIRECT` SHALL read its text by the formula
grammar, in Excel's form, and a text that names no reference SHALL be `#REF!`. A chain of 100 000 cells holding a
volatile cell SHALL be recalculated within the same budget as one that holds none.

#### Scenario: The clock

- **WHEN** the controller's clock reads 31 January 2024 at 12:00, A1 holds `=TODAY()` and A2 holds `=NOW()`, then the
  clock reads 1 February 2024 at 12:00 and a step writes an unrelated cell
- **THEN** A1 and A2 hold 45322 and 45322.5, then 45323 and 45323.5

#### Scenario: A reference read from text

- **WHEN** A1 holds 5, B1 holds `A1`, C1 holds `=INDIRECT(B1)` and C2 holds `=INDIRECT("nowhere")`, then 7 is written
  into A1
- **THEN** C1 holds 5, then 7, and C2 holds `#REF!`

#### Scenario: Dice in every step

- **WHEN** A1 holds `=RANDBETWEEN(1,6)` and a step writes an unrelated cell
- **THEN** A1 is evaluated again in that step and holds a whole number from 1 to 6
