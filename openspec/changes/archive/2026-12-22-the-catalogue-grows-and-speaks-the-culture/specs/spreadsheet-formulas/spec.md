## MODIFIED Requirements

### Requirement: The function catalogue is a registry an app adds to in C#

The calculator SHALL take its functions from a catalogue, `FormulaCatalog.Standard` when it is given none, and a name
SHALL be found in any case. `FormulaCatalog.Standard` SHALL hold four tiers and no other function. Tier 1, math,
statistics, logic, text and information: `SUM`, `PRODUCT`, `ABS`, `ROUND`, `ROUNDUP`, `ROUNDDOWN`, `INT`, `TRUNC`,
`MOD`, `POWER`, `SQRT`, `SIGN`, `PI`, `AVERAGE`, `COUNT`, `COUNTA`, `COUNTBLANK`, `MIN`, `MAX`, `IF`, `AND`, `OR`,
`NOT`, `IFERROR`, `IFNA`, `TRUE`, `FALSE`, `LEN`, `LEFT`, `RIGHT`, `MID`, `UPPER`, `LOWER`, `TRIM`, `CONCAT`,
`CONCATENATE`, `ISBLANK`, `ISNUMBER`, `ISTEXT`, `ISERROR`, `ISNA` and `NA`. Tier 2, statistics, logic and text: `SUMIF`,
`SUMIFS`, `COUNTIF`, `COUNTIFS`, `AVERAGEIF`, `AVERAGEIFS`, `MAXIFS`, `MINIFS`, `MEDIAN`, `MODE.SNGL`, `STDEV.S`,
`STDEV.P`, `VAR.S`, `VAR.P`, `LARGE`, `SMALL`, `RANK.EQ`, `SUMPRODUCT`, `IFS`, `SWITCH`, `XOR`, `FIND`, `SEARCH`,
`SUBSTITUTE`, `REPLACE`, `REPT`, `EXACT`, `VALUE`, `TEXTJOIN`, `PROPER`, `CEILING.MATH`, `FLOOR.MATH`, `EXP`, `LN`,
`LOG`, `LOG10`, `RAND` and `RANDBETWEEN`. Tier 3, dates over Excel's serials: `DATE`, `TIME`, `YEAR`, `MONTH`, `DAY`,
`HOUR`, `MINUTE`, `SECOND`, `TODAY`, `NOW`, `WEEKDAY`, `WEEKNUM`, `EDATE`, `EOMONTH`, `DATEDIF`, `DAYS`, `NETWORKDAYS`,
`WORKDAY`, `DATEVALUE` and `TIMEVALUE`. Tier 4, lookup and reference: `VLOOKUP`, `HLOOKUP`, `XLOOKUP`, `MATCH`,
`XMATCH`, `INDEX`, `CHOOSE`, `ROW`, `COLUMN`, `ROWS`, `COLUMNS`, `OFFSET` and `INDIRECT`. `RAND`, `RANDBETWEEN`,
`TODAY`, `NOW`, `OFFSET` and `INDIRECT` SHALL be volatile, and no other built-in; a function the catalogue does not hold
SHALL be `#NAME?`. An app SHALL add a function of its own in C# with a name, its parameters and a delegate from its
arguments to a value or to a reference, and the function SHALL compute alike on both targets. Adding a name the
catalogue already holds, or one no formula could call (a name starts with a letter or an underscore and holds letters,
digits, underscores and points), SHALL be refused with an `ArgumentException` naming it, and `Without(name)` SHALL
answer a catalogue without that function, for an app that means to replace it. A parameter SHALL say how its argument is
read: as one value, as many, or as a reference whose cells are not read. A function's arguments SHALL be read as
numbers, text, booleans, values, flattened ranges or references, each evaluated only when the function reads it (a call
computed for each place of an array evaluates every argument read as one value), and the
first error it reads SHALL be the function's result. An app's function that throws SHALL hold `#VALUE!`, and the step
SHALL go on.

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

#### Scenario: A branch that is not taken

- **WHEN** the catalogue holds an app's function `COUNTED` that counts its own calls, and
  `=IF(TRUE,1,COUNTED())`, `=IFERROR(2,COUNTED())` and `=CHOOSE(1,3,COUNTED())` are written into cells
- **THEN** they hold 1, 2 and 3, and `COUNTED` was never called

#### Scenario: An app's function that answers a reference

- **WHEN** the catalogue holds an app's function `LASTOF` that answers the last cell of the reference it is given,
  C1:E1 hold 1, 2 and 3, and `=SUM(LASTOF(C1:E1),10)` is written into B1, then 5 into E1
- **THEN** B1 holds 13, then 15, in the browser and on Photon

#### Scenario: A reference no argument names, from a function that is not volatile

- **WHEN** an app's function that is not `Volatile` answers the reference Z9, which none of its arguments reads
- **THEN** its cell holds `#REF!`

### Requirement: A formula is stored in Excel's form and shown in the culture's

A cell SHALL hold a formula in Excel's own form: `.` as the decimal separator, `,` between arguments, `TRUE` and
`FALSE`, English error codes and function names. The cell editor and the formula bar SHALL show it in the culture's
form: the culture's decimal separator (`NumberFormatInfo.NumberDecimalSeparator`), with no grouping; the culture's list
separator (`TextInfo.ListSeparator`) between arguments, or a semicolon where the culture's list separator is its decimal
separator (macOS's data for `en-PT` writes a comma as both); the words for true and false the sheet reads, in capitals;
and each built-in function's name in the language of the interface, read from the package's resources through .NET's
resource lookup (Brazilian Portuguese, Spanish, French and German, and English where no resource names it, in European
Portuguese too). An app's own function SHALL keep its name, and a built-in whose name in the language is the name of
another function of the catalogue SHALL be shown by its English one, so what is shown is always read back as the same
function. References, error codes and the text inside quotes SHALL be shown as they are stored. A formula typed in the
culture's form SHALL be stored in Excel's, a function's English name being read in every culture and a name nothing
holds stored in capitals as it was typed, and one that cannot be read in it SHALL be refused as any formula that does
not parse. A sheet SHALL hold the same formulas and compute the same values whatever culture reads it, and a change of
the sheet's words for true and false SHALL recalculate the formulas whose values are written in them.

#### Scenario: Typed in Portuguese

- **WHEN** the culture is `pt-BR` and `=SOMA(1,5;2)` is typed into A1 and committed
- **THEN** A1 holds the input `=SUM(1.5,2)` and the value 3.5, and the formula bar shows `=SOMA(1,5;2)`

#### Scenario: The same sheet in two cultures

- **WHEN** A1 holds `=IF(TRUE,1.5,0)` and the page's culture is `en-US`, then `de-DE` with `WAHR` and `FALSCH` as the
  sheet's words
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

#### Scenario: An English name in Portuguese

- **WHEN** the culture is `pt-BR` and `=SUM(1;2)`, then `=NADA(1)`, are typed and committed
- **THEN** the cells hold the inputs `=SUM(1,2)` and `=NADA(1)`, shown as `=SOMA(1;2)` and `=NADA(1)`, and the second
  holds `#NAME?`

#### Scenario: An app's function with the name a built-in has in the language

- **WHEN** the catalogue holds an app's `SOMA` beside `SUM`, and A1 holds `=SUM(1,2)` and A2 `=SOMA(1,2)` in `pt-BR`
- **THEN** the formula bar shows `=SUM(1;2)` for A1 and `=SOMA(1;2)` for A2, and each, typed, is stored as it was

#### Scenario: European Portuguese

- **WHEN** the page's culture is `pt-PT` and A1 holds `=COUNTIF(B1:B3,1)`
- **THEN** the formula bar shows `=COUNTIF(B1:B3;1)`

#### Scenario: Names from the installed package

- **WHEN** an app that references `eQuantic.UI.Sheet.Formulas` as a package, and not as a project, is built and opened
  in `pt-BR`
- **THEN** the formula bar shows `=SOMA(1,5;2)` for the stored `=SUM(1.5,2)`

### Requirement: A formula is read by Excel's grammar

An input the calculator claims SHALL begin with `=` and SHALL be read by Excel's grammar: references (`A1`, `$A$1`,
`A$1`, `$A1`), ranges with each end anchored on its own, ranges whose end is a function's reference
(`C1:INDEX(C1:F1,3)`), whole columns (`A:C`) and whole rows (`1:3`), numbers, text in double quotes with `""` for a
quote, `TRUE` and `FALSE`, the seven error codes, function calls with missing arguments allowed, parentheses, and the
operators in Excel's precedence, highest first: `:`, the intersection (a space), unary `-` and `+`, `%`, `^`, `*` and
`/`, `+` and `-`, `&`, then `=`, `<>`, `<`, `>`, `<=` and `>=`, each left-associative. A column past `XFD` or a row past
1 048 576 SHALL NOT be a reference. Committed, a formula's references and names SHALL be upper-cased and a range's ends
ordered, and its numbers written as Excel writes them: fifteen significant digits, the rest of a typed number cut to
zeros as Excel keeps it, written out from 1E-20 to below 1E+21 and with an exponent past them, and no plus before a
number. A name followed directly by `(` SHALL be a function's, even where it is also a cell's, as `LOG10(` is. A typed
formula that does not parse SHALL NOT be committed: the entry SHALL stay open, marked invalid with the page's words for
why, until it is corrected or Escape cancels it; written by an app's loading path, it SHALL hold `#NAME?`.

#### Scenario: Precedence as Excel's

- **WHEN** `=1+2*3`, `=(1+2)*3`, `=-2^2`, `=2^3^2`, `=0-2^2`, `=2*50%` and `=1+2&3` are written into cells
- **THEN** they hold 7, 9, 4, 64, -4, 1 and the text `33`

#### Scenario: Literals and anchors

- **WHEN** `="say ""hi"""`, `=TRUE`, `=#N/A`, `=$A$1+A$1+$A1` (A1 holding 2) and `=SUM(A:A)` (A1 holding 2, A2 holding
  3) are written into cells of column B
- **THEN** they hold the text `say "hi"`, the boolean true, the error `#N/A`, the number 6 and the number 5

#### Scenario: Normalised on commit

- **WHEN** `=sum(b2:a1)` is typed into C1 and committed
- **THEN** C1 holds the input `=SUM(A1:B2)`

#### Scenario: Not a reference

- **WHEN** `=XFE1` and `=A1048577` are written into cells
- **THEN** both hold `#NAME?`

#### Scenario: A formula that does not parse

- **WHEN** `=1+(2` is typed and Enter is pressed
- **THEN** the entry stays open with `=1+(2`, marked invalid with the page's words, and Escape leaves the cell as it was

#### Scenario: Numbers as Excel writes them

- **WHEN** `=+5`, `=123456789012345678`, `=1E+20` and `=1E+30` are committed
- **THEN** the cells hold `=5`, `=123456789012345000`, `=100000000000000000000` and `=1E+30`

#### Scenario: A range whose end is computed

- **WHEN** C1:F1 hold 1, 2, 3 and 4, and `=SUM(C1:INDEX(C1:F1,3))` is written into B1, then 20 into D1
- **THEN** B1 holds 6, then 24

### Requirement: A step recalculates what follows it, once, in order

The engine SHALL recalculate, after each step (a commit, a paste, a fill, a clear, Ctrl+Enter, an insert, a delete, an
undo, a redo, an app's write), every claimed cell whose value follows a cell the step changed, each holding one value a
step, computed after everything it reads, and no other cell; a cell whose function computes the reference it reads
(`OFFSET`, `INDIRECT`) SHALL wait for the cells of that reference that the step recalculates too. A formula written by
an app's loading path with the value it is given (a workbook's cached result) SHALL be followed by later changes as one
that was computed. A cell whose formula calls a volatile function (one whose `FormulaFunction` says `Volatile`) SHALL be
recalculated in every step, with what follows it, and so SHALL one that reads cells no argument names, as a range whose
end is computed does, or a `SUMIF` one of whose two ranges is computed. A fill over a line that holds a formula SHALL copy the line's formulas
and never continue their results as a series. Recalculation SHALL NOT depend on the depth of the dependency chain. A
chain of 100 000 cells whose head changes SHALL be recalculated within 100 ms in .NET and within 400 ms in the runtime
under Bun, measured in the spreadsheet bench when its record is written, which a test SHALL refuse above either; on
every run, on any machine, a test SHALL fail when a recalculation or a load of the chain costs more than an order of
magnitude above its record.

#### Scenario: Only what follows

- **WHEN** A1 holds 1, B1 holds `=A1*2`, C1 holds `=B1+1`, D1 holds `=5*5`, and 3 is written into A1
- **THEN** B1 holds 6 and C1 holds 7, each evaluated once, and D1 is not evaluated

#### Scenario: One step, one recalculation

- **WHEN** C1 holds `=SUM(A1:A1000)` and a paste writes a thousand numbers into A1:A1000
- **THEN** C1 is evaluated once, after the paste, and holds their sum

#### Scenario: A loaded value is followed

- **WHEN** an app loads B1 as `=A1*2` with the cached value 10 and A1 as 5, then 6 is written into A1
- **THEN** B1 holds 12

#### Scenario: A chain of 100 000 cells

- **WHEN** A1 holds 1, each A(n) from A2 to A100000 holds `=A(n-1)+1`, and 2 is written into A1
- **THEN** A100000 holds 100001, with no stack overflow, within the budget on both targets

#### Scenario: A volatile function

- **WHEN** the calculator's catalogue holds an app's function `TICK` declared `Volatile`, B1 holds `=TICK()`, C1 holds
  `=B1*100`, D1 holds a formula that reads neither, and a step writes `unrelated` into Z9
- **THEN** B1 and C1 are evaluated again in that step, and D1 is not

#### Scenario: A fill over formulas

- **WHEN** B2 holds `=1+1` and B3 holds `=2+2`, and the fill handle drags B2:B3 down to B5
- **THEN** B4 holds `=1+1` and B5 holds `=2+2` and the value 4, never a series continuing 2 and 4

### Requirement: Values are computed as Excel computes them

A formula's value SHALL be what Excel computes for it: arithmetic on numbers, a result that is not a finite number
being `#NUM!` and a division by zero `#DIV/0!`; text the culture's reader reads as a number or a date taken as that
number in arithmetic, other text `#VALUE!`; `TRUE` as 1 and `FALSE` as 0; an empty cell as 0, or as empty text
where text is expected; text compared without case and by the culture's collation, and numbers before text before `FALSE` before `TRUE`; the first
error an operand or an argument holds as the result, the left operand's, or its failed reading, before the right's; a date plus or minus a number a date, and a date minus a date a
number. A negative number raised to the reciprocal of an odd whole number SHALL be that odd root, as Excel computes
it, and any other fractional power of a negative number `#NUM!`. `INT` and `TRUNC` SHALL take their number at fifteen
significant digits, as `ROUND` does; a number read as a whole number outside 32 bits SHALL be `#VALUE!`; and `LOWER`
and `UPPER` SHALL use the culture's casing. A text longer than the 32 767 characters a cell holds SHALL be cut there by
`&` and `CONCATENATE`, and be `#VALUE!` from every other function. An unknown function or name SHALL be `#NAME?`. A formula's value SHALL be shown as Excel's General format
writes it in the culture.

#### Scenario: Coercion and errors

- **WHEN** `="1"+1`, `="x"+1`, `=TRUE+1`, `=1/0`, `=SQRT(-1)`, `=FOO(1)`, `=NA()` and `=1+#DIV/0!` are written into cells
  in `en-US`
- **THEN** they hold 2, `#VALUE!`, 2, `#DIV/0!`, `#NUM!`, `#NAME?`, `#N/A` and `#DIV/0!`

#### Scenario: Comparison across kinds

- **WHEN** `="A"="a"`, `="a"<"B"`, `=1<"a"`, `="a"<FALSE` and `=FALSE<TRUE` are written into cells
- **THEN** each holds the boolean true

#### Scenario: Empty cells

- **WHEN** A1 is empty and `=A1`, `=A1+1` and `=A1&"x"` are written into B1, B2 and B3
- **THEN** they hold 0, 1 and the text `x`

#### Scenario: The General format in the culture

- **WHEN** `=0.1+0.2` and `=1/4` are written into cells in `pt-BR`
- **THEN** they show `0,3` and `0,25`

#### Scenario: Dates

- **WHEN** in `en-US`, A1 holds `1/31/2024` and A2 holds `3/1/2024`, and `=A1+30`, `=A2-A1` and `=A1<A2` are written
  into B1, B2 and B3
- **THEN** B1 holds the date of 1 March 2024, B2 the number 30 and B3 the boolean true

#### Scenario: Text read as a number in the culture

- **WHEN** `="1,5"+1` is written into a cell in `pt-BR`, then in `en-US`
- **THEN** it holds 2.5 in `pt-BR` and `#VALUE!` in `en-US`

#### Scenario: Where Excel's arithmetic is its own

- **WHEN** `=INT(0.29*100)`, `=(-8)^(1/3)`, `="x"+NA()`, `="é"<"f"`, `=MID("abc",1E+300,1)` and `=LOWER("İ")` are written
  into cells in `en-US`
- **THEN** they hold 29, -1.9999999999999998, `#VALUE!`, `TRUE`, `#VALUE!` and `i`, as Excel's saved workbook does

#### Scenario: More text than a cell holds

- **WHEN** `=LEN(REPT("x",32767)&"y")`, `=CONCAT(REPT("x",32767),"x")` and `=LEN(REPT("x",32766)&"x")` are written into
  cells
- **THEN** they hold 32767, `#VALUE!` and 32767

### Requirement: A circular reference is reported as Excel reports it

A cell that reads itself, directly or through others, SHALL hold 0, as Excel shows it, and the cells of the cycle SHALL
be evaluated no further in that step. A cell a formula names and does not read, in a branch not taken or an argument no
function asks for, SHALL make no cycle. The controller SHALL name a cell of the cycle, the status bar SHALL show the
page's words for a circular reference with that cell's address, and the sheet SHALL announce it once to a screen
reader. Breaking the cycle SHALL recalculate its cells and clear the report. Which cells are on a cycle, and what each
cell holds, SHALL NOT depend on the order the cells were written in, a cycle through a computed reference included.

#### Scenario: Two cells that read each other

- **WHEN** A1 holds `=B1+1` and `=A1+1` is written into B1
- **THEN** A1 and B1 hold 0, the status bar shows the circular reference at a cell of the two, and it is announced once

#### Scenario: The cycle broken

- **WHEN** B1 is then given `5`
- **THEN** A1 holds 6 and the status bar no longer reports a circular reference

#### Scenario: A cycle through a computed reference

- **WHEN** A1 holds `=A1`, C1 `=C1+B1` and B1 `=INDIRECT("C1")+A1+7`, typed one by one in any order, or loaded in one step
- **THEN** the three hold 0 and are the circular cells

#### Scenario: A cell named and not read

- **WHEN** `=IF(TRUE,1,B1)` is written into B1, and `=IF(C1,B2,2)` into B2, C1 being empty, then `TRUE` into C1
- **THEN** B1 holds 1 and B2 holds 2 and no circular reference is reported, then B2 holds 0 and is reported as circular

## ADDED Requirements

### Requirement: Volatile built-ins read the sheet's clock and are recalculated in every step

`TODAY` and `NOW` SHALL read the date and the time from the document's clock (`SheetDocument.Now`), which an app or a
test may set, read once a step, and answer them as Excel's serials. `RAND` and `RANDBETWEEN` SHALL take their numbers
from the source the calculator was given, or .NET's shared one. `RAND`, `RANDBETWEEN`, `TODAY`, `NOW`, `OFFSET` and
`INDIRECT` SHALL be recalculated in every step, with what follows them. `INDIRECT` SHALL read its text by the formula
grammar, in Excel's form, and a text that names no reference SHALL be `#REF!`. No cell SHALL hold a value computed from
one the same step changed afterwards, and a cell that reaches itself through a computed reference SHALL be a circular
reference. A chain of 100 000 cells holding a volatile cell SHALL be recalculated within the same budget as one that
holds none.

#### Scenario: The clock

- **WHEN** the document's clock reads 31 January 2024 at 12:00, A1 holds `=TODAY()` and A2 holds `=NOW()`, then the
  clock reads 1 February 2024 at 12:00 and a step writes an unrelated cell
- **THEN** A1 and A2 hold 45322 and 45322.5, then 45323 and 45323.5

#### Scenario: One step reads the clock once

- **WHEN** the document's clock answers a later moment each time it is read, and A1 and A2 hold `=NOW()`
- **THEN** after any step A1 and A2 hold the same serial

#### Scenario: A reference read from text

- **WHEN** A1 holds 5, B1 holds `A1`, C1 holds `=INDIRECT(B1)` and C2 holds `=INDIRECT("nowhere")`, then 7 is written
  into A1
- **THEN** C1 holds 5, then 7, and C2 holds `#REF!`

#### Scenario: A computed reference to a cell recalculated in the same step

- **WHEN** Z1 holds 1, A1 holds `=A2*10`, A2 holds `=A3*10`, A3 holds `=Z1`, C1 holds `=INDIRECT("A1")`, D1 holds
  `=C1+1`, and 2 is written into Z1
- **THEN** C1 holds 200 and D1 201, D1 evaluated once

#### Scenario: A circular reference through a computed one

- **WHEN** `=OFFSET(A1,0,0)` is written into A1, then `=OFFSET(A1,0,1)` into A1, B1 holding 5
- **THEN** A1 holds 0 and is reported as circular, then holds 5 and nothing is reported

#### Scenario: The reference changes with the step

- **WHEN** A2 holds `=INDIRECT(B1)`, B1 holds `C1`, and one step writes `=A2` into C1 and `D1` into B1, D1 holding 4
- **THEN** A2 and C1 hold 4, and no circular reference is reported

#### Scenario: Dice in every step

- **WHEN** the calculator is given a source that answers 0, then 0.999, A1 holds `=RANDBETWEEN(1,6)` and a step
  writes an unrelated cell
- **THEN** A1 holds 1, then 6

### Requirement: An argument that reads many values is computed cell by cell

Where a function reads an argument as many values, an operator or a function of one value over a range SHALL be computed
for each cell of it: a single row, column or value repeating along the other's, and a place past the shorter of two
other shapes being `#N/A`. `SUMPRODUCT` SHALL answer `#VALUE!` for arguments of different shapes and count a text, a
boolean or an empty place as 0. An argument over a whole column SHALL cost what the sheet holds. An argument of
more than 4 194 304 places, counted up to the last row and the last column that hold something, SHALL be `#NUM!`, and so
SHALL be the arguments of `SUMPRODUCT` whose places together are more. The array a lookup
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
