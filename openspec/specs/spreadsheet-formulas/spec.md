# spreadsheet-formulas Specification

## Purpose
The opt-in formula engine of the spreadsheet, `eQuantic.UI.Sheet.Formulas`: how an app opts in and how the package's
write-once C# reaches the browser, the formula's grammar, values computed as Excel computes them, recalculation and
cycles, the catalogue of functions, the stored and the shown form, and the agreement with Excel's own results.

## Requirements

### Requirement: An app opts into formulas with a package and a calculator

An app SHALL calculate when it references the package `eQuantic.UI.Sheet.Formulas` and gives its sheet's controller
a `FormulaCalculator`, and SHALL write nothing else: no property, no item, no script. On the web, the app's build
SHALL compile what its pages reach of the package into modules of its own bundle, and the served `runtime.js` SHALL
be the same with and without the package. On Photon the package SHALL be an ordinary reference. A sheet given no
calculator SHALL hold every input as #987 reads it, `=1+1` as text.

#### Scenario: A page that calculates

- **WHEN** an app's project holds `<PackageReference Include="eQuantic.UI.Sheet.Formulas" />`, its page builds
  `new SheetController(calculator: new FormulaCalculator())`, and `=1+1` is typed into A1
- **THEN** A1 shows `2` in the browser and in a Photon window, and the app's bundle holds the formula engine's modules

#### Scenario: An app that does not calculate

- **WHEN** an app does not reference the package
- **THEN** its bundle holds no module of the formula engine, its served `runtime.js` is byte for byte the one an app
  with the package is served, and `=1+1` typed into A1 shows `=1+1`

#### Scenario: A sheet that must not calculate beside one that does

- **WHEN** a page with the package builds one controller with a `FormulaCalculator` and another without one
- **THEN** `=1+1` shows `2` in the first sheet and `=1+1` in the second

### Requirement: A package of write-once C# reaches the browser as a referenced project does

A package that packs its sources with an `EqSourceLibrary.marker` at their root SHALL be compiled by an app's build
from those sources, by every rule a project the app references is compiled by: only what the browser code reaches,
in the package's own C# scope and with the compile items and constants its own compiler used, which the marker
holds. A type SHALL be provided by the runtime only when its assembly is one the runtime carries, whatever its
namespace. Beside the source tree, a `ProjectReference` to a project whose directory holds the marker SHALL be
compiled the same way, although the project is one of the SDK's.

#### Scenario: A namespace that starts like the engine's

- **WHEN** a page reaches `FormulaCalculator`, declared in the namespace `eQuantic.UI.Sheet.Formulas` by the
  package's assembly
- **THEN** the bundle holds a module `FormulaCalculator` that the page's module imports, and nothing imports it from
  `@equantic/runtime`

#### Scenario: A package written by someone else

- **WHEN** an app references a package, not this repository's, that packs a static class `Tax` with the marker, and a
  page calls `Tax.Of(100)`
- **THEN** the bundle holds a module `Tax` and the page computes in the browser what it computes on the server

#### Scenario: The consumer's path

- **WHEN** the formula package is packed to a local feed and an app restores it from there, as an app restores it
  from nuget.org
- **THEN** the app builds, its bundle holds the engine's modules, and `=1+1` shows `2` in the browser

### Requirement: A formula is read by Excel's grammar

An input the calculator claims SHALL begin with `=` and SHALL be read by Excel's grammar: references (`A1`, `$A$1`,
`A$1`, `$A1`), ranges with each end anchored on its own, whole columns (`A:C`) and whole rows (`1:3`), numbers,
text in double quotes with `""` for a quote, `TRUE` and `FALSE`, the seven error codes, function calls with missing
arguments allowed, parentheses, and the operators in Excel's precedence, highest first: `:`, the intersection (a
space), unary `-` and `+`, `%`, `^`, `*` and `/`, `+` and `-`, `&`, then `=`, `<>`, `<`, `>`, `<=` and `>=`, each
left-associative. A column past `XFD` or a row past 1 048 576 SHALL NOT be a reference. Committed, a formula's
references and names SHALL be upper-cased and a range's ends ordered,
and its numbers written as Excel writes them: fifteen significant digits, the rest of a typed number cut to zeros as
Excel keeps it, written out from 1E-20 to below 1E+21 and with an exponent past them, and no plus before a number. A
name followed directly by `(` SHALL be a function's, even where it is also a cell's, as `LOG10(` is. A typed formula that does not parse SHALL NOT
be committed: the entry SHALL stay open, marked invalid with the page's words for why, until it is corrected or
Escape cancels it; written by an app's loading path, it SHALL hold `#NAME?`.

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

### Requirement: Values are computed as Excel computes them

A formula's value SHALL be what Excel computes for it: arithmetic on numbers, a result that is not a finite number
being `#NUM!` and a division by zero `#DIV/0!`; text the culture's reader reads as a number or a date taken as that
number in arithmetic, other text `#VALUE!`; `TRUE` as 1 and `FALSE` as 0; an empty cell as 0, or as empty text
where text is expected; text compared without case and by the culture's collation, and numbers before text before `FALSE` before `TRUE`; the first
error an operand or an argument holds as the result, the left operand's, or its failed reading, before the right's; a date plus or minus a number a date, and a date minus a date a
number. A negative number raised to the reciprocal of an odd whole number SHALL be that odd root, as Excel computes
it, and any other fractional power of a negative number `#NUM!`. `INT` and `TRUNC` SHALL take their number at fifteen
significant digits, as `ROUND` does; a number read as a whole number outside 32 bits SHALL be `#VALUE!`; and `LOWER`
and `UPPER` SHALL use the culture's casing. An unknown function or name SHALL be `#NAME?`. A formula's value SHALL be shown as Excel's General format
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

### Requirement: A step recalculates what follows it, once, in order

The engine SHALL recalculate, after each step (a commit, a paste, a fill, a clear, Ctrl+Enter, an insert, a delete,
an undo, a redo, an app's write), every claimed cell whose value follows a cell the step changed, each once, after
everything it reads, and no other cell. A formula written by an app's loading path with the value it is given (a
workbook's cached result) SHALL be followed by later changes as one that was computed. A cell whose formula calls a
volatile function (one whose `FormulaFunction` says `Volatile`) SHALL be recalculated in every step, with what follows
it. A fill over a line that holds a formula SHALL copy the line's formulas and never continue their results as a
series. Recalculation SHALL NOT depend on the depth of the dependency chain. A chain of 100 000 cells whose head
changes SHALL be recalculated within 100 ms in .NET and within 400 ms in the runtime under Bun, measured in the
spreadsheet bench when its record is written, which a test SHALL refuse above either; on every run, on any machine, a
test SHALL fail when a recalculation or a load of the chain costs more than an order of magnitude above its record.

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

### Requirement: A circular reference is reported as Excel reports it

A cell that reads itself, directly or through others, SHALL hold 0, as Excel shows it, and the cells of the cycle SHALL
be evaluated no further in that step. The controller SHALL name a cell of the cycle, the status bar SHALL show the
page's words for a circular reference with that cell's address, and the sheet SHALL announce it once to a screen
reader. Breaking the cycle SHALL recalculate its cells and clear the report.

#### Scenario: Two cells that read each other

- **WHEN** A1 holds `=B1+1` and `=A1+1` is written into B1
- **THEN** A1 and B1 hold 0, the status bar shows the circular reference at a cell of the two, and it is announced once

#### Scenario: The cycle broken

- **WHEN** B1 is then given `5`
- **THEN** A1 holds 6 and the status bar no longer reports a circular reference

### Requirement: The function catalogue is a registry an app adds to in C#

The calculator SHALL take its functions from a catalogue, `FormulaCatalog.Standard` when it is given none, and a name
SHALL be found in any case. `FormulaCatalog.Standard` SHALL hold tier 1, the 42 functions `SUM`, `PRODUCT`, `ABS`,
`ROUND`, `ROUNDUP`, `ROUNDDOWN`, `INT`, `TRUNC`, `MOD`, `POWER`, `SQRT`, `SIGN`, `PI`, `AVERAGE`, `COUNT`, `COUNTA`,
`COUNTBLANK`, `MIN`, `MAX`, `IF`, `AND`, `OR`, `NOT`, `IFERROR`, `IFNA`, `TRUE`, `FALSE`, `LEN`, `LEFT`, `RIGHT`, `MID`,
`UPPER`, `LOWER`, `TRIM`, `CONCAT`, `CONCATENATE`, `ISBLANK`, `ISNUMBER`, `ISTEXT`, `ISERROR`, `ISNA` and `NA`, and no
other, none of them volatile; a function it does not hold SHALL be `#NAME?`. An app SHALL add a function of its own in
C# with a name, its parameters and a delegate from its arguments to a value, and the function SHALL compute alike on
both targets. Adding a name the catalogue already holds, or one no formula could call (a name starts with a letter or an underscore
and holds letters, digits, underscores and points), SHALL be refused with an `ArgumentException` naming it, and
`Without(name)` SHALL answer a catalogue without that function, for an app that means to replace it. A function's
arguments SHALL be read as numbers, text, booleans, values or flattened ranges, and the first error an argument holds
SHALL be the function's result. An app's function that throws SHALL hold `#VALUE!`, and the step SHALL go on.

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

#### Scenario: The standard catalogue

- **WHEN** an app reads `FormulaCatalog.Standard.Functions`, and `=LOG10(100)` and `=DATE(2024,1,31)` are written into
  cells of a sheet whose calculator was given no catalogue
- **THEN** it lists the 42 functions of tier 1, each named in capitals and none volatile, and both cells hold `#NAME?`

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
punctuation: the culture's decimal separator (`NumberFormatInfo.NumberDecimalSeparator`), with no grouping; the
culture's list separator (`TextInfo.ListSeparator`) between arguments, or a semicolon where the culture's list
separator is its decimal separator (macOS's data for `en-PT` writes a comma as both); and the words for true and false the
sheet reads, in capitals. Function names, references, error codes and the text inside quotes SHALL be shown as they
are stored, function names in English. A formula typed in that form SHALL be stored in Excel's, and one that cannot be
read in it SHALL be refused as any formula that does not parse. A sheet SHALL hold the same formulas and compute the
same values whatever culture reads it, and a change of the sheet's words for true and false SHALL recalculate the
formulas whose values are written in them.

#### Scenario: Typed in Portuguese

- **WHEN** the culture is `pt-BR` and `=SUM(1,5;2)` is typed into A1 and committed
- **THEN** A1 holds the input `=SUM(1.5,2)` and the value 3.5, and the formula bar shows `=SUM(1,5;2)`

#### Scenario: The same sheet in two cultures

- **WHEN** A1 holds `=IF(TRUE,1.5,0)` and the page's culture is `en-US`, then `de-DE`
- **THEN** the formula bar shows `=IF(TRUE,1.5,0)`, then `=IF(WAHR;1,5;0)`, and A1 holds 1.5 in both

#### Scenario: The list separator is the culture's own

- **WHEN** `=SUM(1.5,2)&"a;b,c"` is shown in `de-CH`, `ja-JP` and a culture whose decimal and list separators are
  both a comma
- **THEN** it reads `=SUM(1.5;2)&"a;b,c"`, `=SUM(1.5,2)&"a;b,c"` and `=SUM(1,5;2)&"a;b,c"`, and each, typed, is stored
  as `=SUM(1.5,2)&"a;b,c"`

#### Scenario: The words for true and false changed

- **WHEN** A1 holds `=TRUE&""` and the sheet's words become `VERDADEIRO` and `FALSO`
- **THEN** A1 holds the text `VERDADEIRO`

#### Scenario: The same on both targets

- **WHEN** the fixture's formulas run in `en-US`, `pt-BR`, `de-DE` and `fr-FR`
- **THEN** the engine in .NET and its twin in the browser hold the same value for every formula, and show the same text

### Requirement: The results agree with Excel's

The engine's value for every formula of the fixture workbook SHALL equal the value Excel stored for it when the
workbook was saved in Excel, except for the rows listed with their reason in the list of known differences, a list
that SHALL only shrink.

#### Scenario: The fixture workbook

- **WHEN** the test reads each formula and Excel's cached value from `formulas.xlsx` and evaluates the formula
- **THEN** every value equals Excel's, in .NET and in the twin, or the row is in the known differences with its reason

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

### Requirement: Each reference is coloured in the entry and outlined on the grid

While an input the calculator claims is edited, each reference of its text SHALL be drawn, in the cell's editor and
in the formula bar, in a tone of the theme's sheet slot (`SheetTheme.References`), and the range it names SHALL be
outlined on the grid in the same tone, on the web and on Photon. The same range SHALL take the same tone whatever its
anchors, distinct ranges SHALL take the slot's tones in order of first appearance, cycling past the slot's last, and
the marks SHALL follow the text as it is typed, before it is a whole formula. Each range SHALL be outlined solid,
except the range being pointed in Point mode, which SHALL be outlined dashed. A theme that names the slot's tones
SHALL have them taken as they are. A theme that does not SHALL have them derived from its data series
(`IAppTheme.Data.Series`) by one function of the vocabulary: each hue keeps its OKLCH hue and only its lightness moves
until the tone reaches at least 4.5:1 against the surface the entry is drawn on (the slot's cell background, else the
theme's surface), in every leg of the token (light, dark and their higher-contrast pair), a hue that already passes
being kept; and the browser SHALL draw the tones the server derived, computing none.

#### Scenario: Three references

- **WHEN** D5 is active and `=A1+B2:C3+$A$1` is typed
- **THEN** both `A1` and `$A$1` are drawn in the first reference tone and `B2:C3` in the second, A1 is outlined in
  the first and B2:C3 in the second, in the cell's editor, in the formula bar and on the grid, on the web and on Photon

#### Scenario: An unfinished formula

- **WHEN** D5 is active and `=SUM(A1,` is typed
- **THEN** `A1` is drawn and A1 is outlined in the first reference tone

#### Scenario: Past the palette

- **WHEN** a formula names nine distinct cells and the slot holds eight tones
- **THEN** the ninth reference takes the first tone

#### Scenario: A theme's tones

- **WHEN** the app's theme names `SheetTheme.References` as two colours and `=A1+B1` is being typed
- **THEN** A1's text and outline are drawn in the first of them and B1's in the second, unchanged

#### Scenario: The default tones pass

- **WHEN** the tones of the default theme and of every theme the SDK ships are derived
- **THEN** every leg of every tone is at least 4.5:1 against the same leg of its surface, and keeps its hue's OKLCH
  hue; with `PhotonTheme`, the yellow hue `#eda100` becomes `#a16c00` (4.51:1 on `#FFFFFF`) in light mode and stays
  `#c98500` (5.80:1 on `#14181E`) in dark mode

#### Scenario: The browser draws the server's tones

- **WHEN** a page's theme names no sheet slot
- **THEN** the theme the page materializes carries the derived tones, equal to the C# ones, and the twin computes none

#### Scenario: Nothing marked without a formula

- **WHEN** D5 is active and `A1+B1` is typed, with no leading `=`
- **THEN** the text is drawn in the cell's ink and nothing is outlined

### Requirement: Point mode writes a reference from the grid

While an input the calculator claims is edited in Enter mode with the caret where an operand may start (after `=`, an
operator, `(`, the culture's argument separator or the range operator `:`) and no completion list shows, an arrow SHALL write, at the caret,
the reference of the cell one step from the edited cell, and Shift with that first arrow the range from the edited
cell to that cell, and the entry SHALL be in Point mode. Each new point SHALL start from the edited cell. In Point mode an arrow
SHALL move the pointed cell and rewrite its reference, Shift with an arrow SHALL stretch it to a range from its
anchor, and Ctrl (⌘ on a Mac) with an arrow SHALL move it to the data's edge. While a claimed input is edited in any
mode with the caret where an operand may start, a press on a cell outside the editor SHALL write that cell's
reference instead of committing, a drag SHALL write the range it covers, and a press on a column or row header SHALL
write the whole column or row; where the caret is not at such a place, a press SHALL commit as it does for any
entry. Text typed or composed SHALL leave the
reference written and Point mode, in Enter mode; F2 in Point mode SHALL switch to Edit mode. The same rules SHALL hold
whether the cell's editor or the formula bar holds the caret, on the web and on Photon.

#### Scenario: Arrows and Shift

- **WHEN** B1 is active, `=` is typed, ↓ is pressed, then Shift+↓
- **THEN** the entry reads `=B2` in Point mode, then `=B2:B3`, and B2:B3 is outlined

#### Scenario: Shift on the first arrow

- **WHEN** D2 is active, `=` is typed and Shift+↓ is pressed
- **THEN** the entry reads `=D2:D3` in Point mode, and D2:D3 is outlined dashed

#### Scenario: A second point starts from the edited cell

- **WHEN** B2 is active, `=` is typed, ↓ and Shift+↓ are pressed, `+` is typed and ↓ is pressed
- **THEN** the entry reads `=B3:B4+B3` in Point mode, `+` having left Point mode for Enter mode first

#### Scenario: An arrow after a separator

- **WHEN** D2 is active, `=SUM(1,2,3,` is typed and ← is pressed
- **THEN** the entry reads `=SUM(1,2,3,C2` in Point mode

#### Scenario: An arrow after a colon

- **WHEN** B5 is active, `=SUM(A1:` is typed and ↓ is pressed
- **THEN** the entry reads `=SUM(A1:B6` in Point mode

#### Scenario: A press after an operator

- **WHEN** the entry reads `=B2:B3+` and D4 is pressed
- **THEN** the entry reads `=B2:B3+D4`, B1 is still being edited, and Enter commits it into B1

#### Scenario: A drag writes a range

- **WHEN** the entry reads `=SUM(` and the pointer is pressed on C2, dragged to C5 and released
- **THEN** the entry reads `=SUM(C2:C5`

#### Scenario: A press in Edit mode

- **WHEN** the entry reads `=D3+` in Edit mode with the caret at its end and F5 is pressed
- **THEN** the entry reads `=D3+F5`

#### Scenario: A press on a column header

- **WHEN** the entry reads `=` and the header of column F is pressed
- **THEN** the entry reads `=F:F`

#### Scenario: No slot, no point

- **WHEN** B1 is active, `=5` is typed and ↓ is pressed
- **THEN** B1 holds `=5` and B2 is the active cell

#### Scenario: A press with no slot commits

- **WHEN** B1 is active, `=5` is typed and F5 is pressed
- **THEN** B1 holds `=5` and F5 is the active cell

#### Scenario: F2 leaves Point mode

- **WHEN** the entry reads `=D3` in Point mode and F2 is pressed, then ←
- **THEN** the entry is in Edit mode, nothing was written, and its caret stands between `D` and `3`

#### Scenario: A composition inside a formula

- **WHEN** the entry reads `=B2` in Point mode, `&"` is typed, an input method composes `あ` and commits it, and `"` is
  typed
- **THEN** the entry reads `=B2&"あ"` in Enter mode, `B2` still in the first reference tone and the text in the cell's
  ink, through the web's text door and Photon's host

### Requirement: F4 cycles a reference's anchors

F4, and ⌘T on a Mac, SHALL change a cell reference, while a claimed input is edited, from relative to absolute, to
an anchored row, to an anchored column, and back to relative. With nothing selected it SHALL change the one cell
reference the caret is in or stands right after, so only the end of a typed range at the caret changes; with text
selected, every cell reference the selection touches SHALL take the state that follows the first one's; in Point mode
the pointed reference SHALL change whole, both ends of a range together. The references changed SHALL be left
selected. The change SHALL be one step of the entry's own undo, and the keys SHALL claim nothing while no claimed
input is edited.

#### Scenario: The cycle

- **WHEN** the entry reads `=A1` with the caret after it and F4 is pressed four times
- **THEN** it reads `=$A$1`, `=A$1`, `=$A1` and `=A1` in turn, the reference selected each time

#### Scenario: A typed range cycles the end at the caret

- **WHEN** the entry reads `=A1:B2` with the caret after it, in Enter mode and again in Edit mode, and F4 is pressed
  four times
- **THEN** it reads `=A1:$B$2`, `=A1:B$2`, `=A1:$B2` and `=A1:B2` in turn

#### Scenario: A pointed range cycles whole

- **WHEN** C20 is active, `=` is typed, ↓ and Shift+↓ and Shift+→ are pressed, and F4 is pressed
- **THEN** the entry reads `=$C$21:$D$22`, still in Point mode

#### Scenario: Typing replaces what F4 changed

- **WHEN** the entry reads `=A1+B1` in Edit mode with the caret between `A` and `1`, F4 is pressed and `X` is typed
- **THEN** the entry reads `=X+B1`

#### Scenario: The caret inside a reference

- **WHEN** the entry reads `=A1+B2` with the caret between `B` and `2` and F4 is pressed
- **THEN** it reads `=A1+$B$2`

#### Scenario: A selection

- **WHEN** the whole of `=A1+B2` is selected and F4 is pressed
- **THEN** it reads `=$A$1+$B$2`, and one undo of the entry gives `=A1+B2` back

#### Scenario: A selection of mixed states follows the first

- **WHEN** `A1:$B$2` of `=A1:$B$2` is selected and F4 is pressed
- **THEN** it reads `=$A$1:$B$2`

#### Scenario: F4 at rest is not the sheet's

- **WHEN** nothing is being edited and F4 is pressed
- **THEN** the sheet does not claim the key

#### Scenario: A Mac's chord

- **WHEN** the keyboard follows Apple's convention, the entry reads `=A1` and ⌘T is pressed
- **THEN** it reads `=$A$1`

### Requirement: Function names complete and their arguments are hinted

While a claimed input is edited, a name typed where an operand may start SHALL open a list of the catalogue's names
that start with it, case aside, as the entry shows them in the culture (as the calculator's `Display` writes them),
the app's own included, in alphabetical order with the first selected; a name typed that starts no name SHALL open no
list. ↑ and ↓ SHALL move in the list, Tab SHALL
write the selected name and `(`, Escape SHALL close the list and leave the entry open, and a press on a name SHALL
write it as Tab does without committing the entry; a name written with its `(`, by Tab or by a press, SHALL open its hint at
once, as a typed `(` does. Inside a call, a hint SHALL stand below the entry, its left under the name of the call it
explains, and show the function's
parameters separated by the culture's argument separator, an optional parameter in brackets, with the parameter of the
argument the caret is in marked, following the caret as it moves. A repeating parameter SHALL expand, numbered by the
argument: while the caret's argument is a declared parameter the hint SHALL show the declared ones and a trailing
`...`; past them it SHALL show a leading `...`, the current parameter, the next one and a trailing `...`. The list SHALL be
named by the door the keyboard is in with its selected name pointed at, on the web as on Photon, and when the formula
bar holds the caret the list and the hint SHALL stand under the bar, outside its field, each under the text it follows
where the bar shows it, a long entry slid across the field included.

#### Scenario: Completion

- **WHEN** `=co` is typed in `en-US` over the standard catalogue
- **THEN** the list offers `CONCAT`, `CONCATENATE`, `COUNT`, `COUNTA` and `COUNTBLANK` in that order, `CONCAT`
  selected, and Tab makes the entry `=CONCAT(`

#### Scenario: Completion by prefix only

- **WHEN** `=um` is typed in `en-US`
- **THEN** no list opens

#### Scenario: Arrows in the list

- **WHEN** the list for `=co` shows and ↓ is pressed
- **THEN** `CONCATENATE` is selected, the entry still reads `=co`, and no reference was written

#### Scenario: Tab opens the hint of the name it writes

- **WHEN** the list for `=co` shows, ↓ is pressed and then Tab
- **THEN** the entry reads `=CONCATENATE(` and the hint of `CONCATENATE` shows at once, its first parameter marked, and
  typing `B2,` marks the second

#### Scenario: Escape closes only the list

- **WHEN** the list for `=co` shows and Escape is pressed
- **THEN** the list is gone and the entry still reads `=co`

#### Scenario: An app's own function

- **WHEN** the app's catalogue adds `DOUBLE` and `=dou` is typed
- **THEN** the list offers `DOUBLE`

#### Scenario: The hint stands under its call

- **WHEN** `=A1+A2+A3+A4+A5+SUM(1,` is typed in the formula bar
- **THEN** the hint's left stands under `SUM`, not at the field's start

#### Scenario: The bar's list follows a long entry

- **WHEN** a formula longer than the formula bar is typed in it, ending in `+co`
- **THEN** the bar slides the entry to keep the caret in view, and the list stands under `co` where the bar shows it

#### Scenario: The argument hint

- **WHEN** D5 is active and `=SUM(1,` is typed in `en-US`
- **THEN** the hint stands below D5 and reads `SUM(number1, [number2], ...)` with `[number2]` marked

#### Scenario: A repeating parameter expands

- **WHEN** `=SUM(1,2,3,` is typed in `en-US`
- **THEN** the hint reads `SUM(..., [number4], [number5], ...)` with `[number4]` marked

#### Scenario: The hint in the culture

- **WHEN** `=SUM(1;` is typed in `pt-PT`
- **THEN** the hint reads `SUM(number1; [number2]; ...)` with `[number2]` marked

#### Scenario: The hint follows the caret

- **WHEN** the entry reads `=SUM(1,2)` and the caret moves from after `2` to after `1`
- **THEN** the marked parameter moves from `[number2]` to `number1`

#### Scenario: The list is heard

- **WHEN** the list for `=co` shows on the web
- **THEN** the sheet's door says it completes from a list, names the list, and points at the option for `CONCAT`

#### Scenario: The formula bar's list opens over the grid

- **WHEN** the formula bar holds the caret and `=co` is typed into it
- **THEN** the list stands under the bar, outside its field and over the grid, whole, its rows aligned under `co`;
  the bar's door says it completes from a list, names the list and points at `CONCAT`, on the web, keeping the textbox
  role a textarea has, and Photon announces `CONCAT` selected

#### Scenario: A press on the formula bar's list

- **WHEN** the formula bar's list for `=co` lies over cell B3 and its row for `COUNTA` is pressed
- **THEN** the entry reads `=COUNTA(`, it is still being edited with the bar holding the keyboard, and the grid's
  selection has not moved, on the web and on Photon

#### Scenario: The formula bar's hint

- **WHEN** the formula bar holds the caret and `=SUM(1,` is typed into it
- **THEN** the hint stands under the bar, outside its field, reading `SUM(number1, [number2], ...)` with `[number2]`
  marked

### Requirement: The formula bar's hint survives only a press that points

When the formula bar holds the entry and shows the hint of a call, a press on the grid that points a reference into
that call SHALL keep the hint, on the web and on Photon, though the press takes the keyboard from the bar's field. The
bar's field losing the keyboard to anything else, a page's control, the name box, another window, SHALL close the hint,
as the cell's editor closes its own, and a later press that points SHALL NOT bring it back: the hint survives only the
press that took the keyboard from the bar.

#### Scenario: A press that points from the bar

- **WHEN** the formula bar holds `=SUM(` with its hint showing, and B2 is pressed
- **THEN** the bar reads `=SUM(B2` and the hint still shows, marking the first argument

#### Scenario: The bar's field loses the keyboard

- **WHEN** the formula bar holds `=SUM(` with its hint showing, and a page's button is pressed
- **THEN** the hint closes

#### Scenario: A press that points after the keyboard went elsewhere

- **WHEN** the formula bar holds `=SUM(` with its hint closed by the keyboard leaving the bar for a page's field, and B2
  is pressed
- **THEN** the bar reads `=SUM(B2` and the hint stays closed, as the cell's does
