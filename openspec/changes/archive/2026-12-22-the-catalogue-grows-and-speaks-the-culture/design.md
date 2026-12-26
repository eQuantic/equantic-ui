# Design

The archived design of #989 (`a-sheet-calculates-its-formulas`) stays the design of the whole slice, and this one
decides what it left open.

What is marked **measured** was run for this design, in .NET 10 (`dotnet fsi`, a console program) or in Bun and Node 24,
outside the worktree. The measurements of the walk, the scans and the arrays are prototypes of the shape, not the
engine: the engine's own bench decides. Nothing was built or tested in the worktree. A claim about Excel with no fixture
row behind it says so.

## Prior art

Flutter, Blazor and .NET MAUI have no formula engine, so there is nothing of theirs to read. The nearest row of
`docs/FLUTTER-PARITY.md` is still the one the archived design used, `TextEditingController`: the calculator is an object
the app hands to a controller. That does not change here.

The engine in C# that met question 2 is ClosedXML, read in its source (`XLCalcEngine.cs`, branch `develop`). Its
calculation follows Excel's: cells stand in a chain, a formula that reads a cell not yet calculated throws
`GettingDataException` naming it, the chain moves that cell ahead of the current one (`MoveToCurrent`) and tries again,
and a cell met again while it waits is a cycle (`IsCurrentInCycle`), which is an exception to the caller. It is right for
any reference, however it was computed, because it never trusts an order it guessed. It costs an exception for each cell
found not ready, on every formula, and a formula is evaluated again from the start each time.

Here the order is already known for every reference a formula writes, so only a reference a formula COMPUTES needs that
answer. Decision 2 takes the idea (evaluate, find out, wait, evaluate again) for those cells alone, with no exception.

## Context

PR 1 to PR 3 shipped the grammar, the graph, 42 functions, references that follow the grid, and the entry's help. Tiers 2
to 4 are 71 functions, and some of them do what no function of tier 1 did:

- **They answer a reference.** `FormulaFunction.Evaluate` answers a `SheetValue`; `SUM(OFFSET(C1,0,0,1,3))` needs cells.
- **They read cells no reference names**, so the graph has no edge for them, and the document evaluates a list the
  calculator ordered before anything was evaluated (`Dependents`, then `Evaluate` one by one).
- **They read an argument as an array** (`SUMPRODUCT((A1:A9="a")*B1:B9)`), and the evaluator intersects it to one value.
- **They read a clock**, and the calculator belongs to a document, which has none.
- **Their names are localised**, and a resx of a source package is not packed today: `EqPackSourceLibrary`
  (`Directory.Build.targets`) packs the Compile items and nothing else.

`SUM(C1:INDEX(C1:F1,3))`, a range whose end is computed, is refused by the parser: `:` is read only between two cells.

## Goals / Non-Goals

**Goals:** every function of tiers 2 to 4 answers what Excel's saved workbook holds; an app's own function can do what a
built-in does; no reader ever sees a value from before the step; the budget of the chain holds with a volatile cell in
it; the names in pt-BR, es, fr and de reach the browser for an app that installed the package.

**Non-Goals:** spilling, `LAMBDA`, `LET`, R1C1, other sheets (#992), number formats (#988), localised error codes, a
circular reference that depends on which branch is taken, an index by value for conditional sums (decision 5).

## Decisions

### 1. A function answers an operand, which is a value or a reference, and says how it reads each argument

**Chosen.** `FormulaOperand` becomes public and is what a function answers. A `SheetValue` converts to it implicitly, so
the lambda an app writes does not change:

```csharp
public sealed record FormulaFunction(string Name, IReadOnlyList<FormulaParameter> Parameters,
    Func<FormulaArguments, FormulaOperand> Evaluate, FormulaCategory Category = FormulaCategory.Custom, bool Volatile = false);

public sealed record FormulaParameter(string Name, bool Optional = false, bool Repeating = false,
    FormulaReading Reading = FormulaReading.Value);

/// How a function reads an argument.
public enum FormulaReading
{
    Value,      // one value: a range is the cell on the formula's own row or column (LEN, ROUND's digits, a criteria)
    Values,     // as many as it holds: a range, or an expression over ranges computed cell by cell (SUM, SUMPRODUCT, MATCH's array)
    Reference,  // where the cells are and never what they hold (ROW, ROWS, OFFSET's first argument)
}

public sealed class FormulaOperand
{
    public static FormulaOperand FromReference(SheetRange cells);
    public static implicit operator FormulaOperand(SheetValue value);
}
```

`FormulaArguments` gains `FormulaOperand Argument(int index)` (the argument as it is, which is what `IF`, `IFS`, `SWITCH`
and `CHOOSE` answer), `SheetRange? Reference(int index)`, `bool IsMissing(int index)` (not there, or left out as in
`=OFFSET(C1,,1)`, which an empty cell is not), `DateTime Now` and `double NextRandom()` (decision 7). What it reads today
stays. The array kind of decision 3 is not public: `Numbers`, `Values`, `Texts` and `Size` read it as they read a range.

- **Who answers a reference:** `OFFSET`, `INDIRECT`, `INDEX`, `CHOOSE`, `XLOOKUP`, `IF`, `IFS`, `SWITCH`. `IFERROR` and
  `IFNA` answer a value, as they do now. An app's function can, with `FormulaOperand.FromReference(range)`.
- **A function that computes a reference nobody wrote must be `Volatile`.** Its cells have no edge, so nothing would
  recalculate it. The evaluator checks it: a reference answered by a function that is not volatile, and that lies
  outside every reference its own arguments hold (a `Reference` argument does not count, since its cells are not read),
  is `#REF!`. `INDEX`, `CHOOSE`, `IF`, `IFS`, `SWITCH` and `XLOOKUP` always answer a part of an argument.
- **A `Reference` argument makes no edge** for the cells it names directly. `=ROW(A1)` does not follow A1's value, and
  `=OFFSET(B1,0,1)` written in B1 reads C1 and is no cycle. A nested call in the argument is walked as usual. `ROWS` and
  `COLUMNS` also measure what a formula computes, `=ROWS(A1:A3*1)` being 3 and `=ROWS(5)` 1, which `ROW`, `COLUMN` and
  `OFFSET` refuse with `#VALUE!`: an internal flag of the two functions (`MeasuresArrays`) says so.
- **`SUMIF` and `AVERAGEIF` read the sum range in the shape of the criteria's**, `=SUMIF(A1:A5,"x",B1)` being B1:B5. Where
  both are written that is one more range the formula reads. Where either is computed, no edge can name the cells, so the
  formula is computed in every step.
- **`ROW()` and `COLUMN()` depend on where the formula stands.** They carry an internal `Placed` flag, and the walk
  recalculates a formula that calls one when a step moved it, although its text did not change: today an insert above
  would leave `=ROW()` at its old number. A range read as the one cell of the formula's own row needs no flag. An insert
  or a delete moves the range's lines together with the formula's, so it meets the same cell, and every other move (a
  fill, a paste, a cut) writes the formula again, which computes it.
- **The grammar's `:`** joins any two references, not only two cells: `SUM(C1:INDEX(C1:F1,3))`, `C1:OFFSET(C1,0,2)`. Two
  written cells stay a `FormulaRange`; anything else is a `FormulaBinary` with a new `Range` operator, at the highest
  precedence. The range covers cells neither end names, so a formula that holds one is treated as volatile.

Two things to write out in the change: a METHOD GROUP that returns `SheetValue` no longer converts to the delegate (C#
converts a method group's return by identity or reference only), so the 42 built-ins change their return type, and so does
an app's function written as a method. A lambda does not change. And eqc must lower the implicit conversion at a lambda's
return: NOT measured, and a gap there is fixed in the transpiler (principle 14).

*Rejected: a second delegate on the record (`Func<FormulaArguments, SheetRange?>`).* `IF` and `CHOOSE` answer one or the
other by what they are given, so two delegates would each run half of the function.

*Rejected: a reference as a `SheetValueKind`.* `SheetValue` is what a cell holds, and a cell holds no reference; every
reader of a cell's value in the engine and the family would gain a case that never happens.

*Rejected: the arguments recording the answer (`args.Answer(range); return SheetValue.Empty;`).* It follows how errors
are recorded, but the returned value would be ignored, and a function that forgot the return would still work.

*Rejected: two booleans on the parameter (`ByReference`, `AsArray`).* They exclude each other.

### 2. The walk evaluates as it orders, and a cell that reads one not yet settled waits for it

**Chosen.** The calculator runs the recalculation, one cell at a time, in Kahn's order; a cell is settled when its value
is held, and only then does it release what follows it. For a VOLATILE cell the evaluator asks, before it reads any cell,
whether this walk still owes that cell. If it does, the evaluation is abandoned, the volatile cell is put behind the
owed ones for this walk (all those of a range at once), and the walk goes on. When they settle, it is evaluated again
from the start.

Why this is right without a second pass:

- Every cell the step will change is marked before the first evaluation: the closure of what follows the written cells
  and the volatile ones, over the written references. A computed reference only ever adds an edge that ENDS at a volatile
  cell, which is already in it. So "owed" is a fact when it is asked.
- A wait is a real dependency, never a guess. A cell is first evaluated when all it names is settled, and everything it
  read before the wait was settled too, so what chose the reference is final. `=INDIRECT(B1)` cannot wait for the cell
  B1 used to name.
- Each evaluation of a cell ends in a value or in a wait on a cell that will settle, so a cell is evaluated at most once
  more than the references it computes.
- An unread argument is not evaluated (decision 4), so it makes no wait.

**Cycles.** Only what a formula READS makes a cycle, as in Excel: `=IF(TRUE,1,B1)` in B1 is 1, and `=CHOOSE(2,B1,3)` is 3
(measured in the saved workbook, `if.names.itself` and the `*.names.itself` rows). When the queue is empty and cells are
left, some of them name each other in a ring, which may be a cycle or not. `FormulaCycles` groups the cells left (Tarjan,
with a stack of its own), and the groups are looked at in order, each once every cell before it holds its value. The cells
of a ring are let go: evaluated without waiting for the cells they name, each cell they read asked of the walk, and waiting
only for those it reads and the walk still owes. They are grouped again, and a ring all of whose cells were let go and still
wait for each other is a cycle: its cells hold 0, are named by `Circular`, and release the others. A volatile cell that comes
to wait for a cell of another group leaves what follows it for the next round, which sees the larger ring. `A1: =OFFSET(A1,0,0)`
waits for itself alone, so the evaluation that finds it settles it. A volatile cell is in every walk, so its cycle is found
again, or gone, in each step.

What a sheet holds does not depend on the order it was written in. Settling a cycle as soon as one is found broke that
twice: `A1: =A1`, `C1: =C1+B1`, `B1: =INDIRECT("C1")+A1+7` held 0 in B1 when typed and 7 when loaded, and a cell that a
ring only names held another value when an earlier cycle was settled before the ring was looked at. A test writes two
thousand small sheets of such formulas in five orders each and compares them.

**The seam** (`eQuantic.UI.Sheet`, a break): `ISheetCalculator.Dependents` and `Evaluate` go, and one member replaces them.

```csharp
void Recalculate(SheetRecalculation step);

public sealed class SheetRecalculation   // built by the document, one a step
{
    public SheetDocument Document { get; }
    public IReadOnlyList<CellRef> Written { get; }   // the cells the step wrote, moved or took out, each once
    public bool Owed(CellRef cell);                  // written with no value: the calculator owes it one
    public DateTime Now { get; }                     // the document's clock, read once (decision 7)
    public void Hold(CellRef cell, SheetValue value);
}
```

The document stays the one writer of its values (`Hold` is today's `Put`), and `SheetDocument.Recalculate` becomes the
construction of this object and one call. `Circular` stays as it is. Today's rule that a cell loaded WITH its value is
computed only if it follows another written cell stays, in the walk.

**What it costs.** Measured in the prototype, a chain of 100 000 cells whose head changes:

| | .NET 10 | Bun | Node 24 |
|---|---:|---:|---:|
| ordered first, then evaluated from the list (today's shape) | not run | 32.1 ms | 33.1 ms |
| evaluated while it is ordered | 6.0 ms | 19.1 ms | 16.7 ms |
| the same, cell 50 000 volatile and waiting for the 49 999 before it | 6.0 ms | 18.7 ms | 13.8 ms |

The new shape reads fewer keys: the vertex is in hand, where the document looks each cell up again. The engine's record
today is 59 ms and 227 ms against 100 and 400. The bench gains two chains: a volatile cell in the middle, and one whose
computed reference must wait.

*Rejected: edges learnt from the last evaluation, and a second pass.* The edges of the last step are a guess about this
one. `A2: =INDIRECT(B1)` read C1 last step; this step writes `=A2` into C1 and `D1` into B1. The kept edge and the new
formula look like a cycle that does not exist, and telling the two apart is the algorithm chosen above, added on top.

*Rejected: evaluating the owed cell on demand, by recursion.* A chain of 100 000 cells is 100 000 frames, and a browser
holds about 10 000 (measured in the archived design).

*Rejected: the document asking for one cell at a time (`IEnumerable<CellRef>`, lazily).* It reads well and breaks for
anyone who calls `ToList()` on it.

*Rejected: asking whether each cell read is owed on EVERY formula, as ClosedXML does.* It costs a lookup a cell for a
question the written edges already answered.

*Rejected: a cycle through written references alone, whether or not the branch is read.* It was the first version, and it
is what Kahn's order finds by itself. Excel answers 1 to `=IF(TRUE,1,B1)` in B1, so a guard written to stop a formula from
reading itself was reported as the mistake it prevents.

*Rejected: evaluating every formula without its written edges, and waiting for what it reads.* One rule in place of two,
and each cell of a chain written from its end would be evaluated twice. The written edges order nearly every sheet at no
cost; only a ring pays for the question.

### 3. An operand may be an array, computed wherever a function reads many values

**Chosen.** `FormulaOperand` gains an internal array kind. An argument whose parameter reads `Values` is evaluated as an
array: a reference stays a reference, and an operator or a one-value function over a range is computed cell by cell.
Everywhere else (`Value` arguments, the top of a formula) a range is still the one cell of the formula's row or column.

- **Which functions lift:** every one, over its `Value` arguments, from the parameters' own declaration and never from a
  list. `MONTH`, `LEN`, `ISNUMBER`, `SEARCH`, `ROUND`, the criteria of `COUNTIF`, and `IF`'s three arguments. `AND`, `OR`
  and `SUM` read `Values` and do not lift. An app's function lifts too.
- **`ROW` and `COLUMN` of a range** answer an array of numbers, so `SUMPRODUCT((MOD(ROW(A1:A9),2)=0)*A1:A9)` works. Read
  as one value, an array is its first element.
- **Shapes:** a length of 1 on an axis repeats along it; otherwise the result is as long as the longer, and an element
  past the shorter is `#N/A`. `SUMPRODUCT` itself wants equal shapes (`#VALUE!`), and counts a text, a boolean or an
  empty element as 0. An operator applied to an element is the operator applied to a cell: `"x"*1` is `#VALUE!`.
- **`SUM`, `COUNT`, `MAX`, `AVERAGE`, `MATCH` and the rest that read many values get it as well.** Excel has computed
  `=SUM((A1:A9="a")*B1:B9)` this way since dynamic arrays. Intersecting there would answer `#VALUE!`, or one product, in
  silence. No fixture row outside `sumproduct.*` puts an operator over a range inside such a function (searched).

**Cost.** A whole column costs what it holds. An array keeps, on each axis, the lines up to the last one held and one
more that stands for all the empty ones after it, and `SUMPRODUCT` counts that line as many times as it stands for, so
`SUMPRODUCT(--(A:A=""))` counts the million without holding them. `ROW(A:A)` is the exception: a million different
numbers. An array that keeps more than 4 194 304 elements is `#NUM!` (our limit; Excel runs out of memory), and so are the
arguments of `SUMPRODUCT` whose places together are more, and an argument whose places are read one by one,
`MEDIAN(B:Z*1)`, past the same count, whatever it holds. Measured in the
prototype: `(A="a")*B` over 100 000 rows, two arrays of value objects, 5.9 ms in Bun and 6.7 ms in Node.

**What the saved workbook says.** A plain formula of a file is read by the rules from before dynamic arrays, where `IF`
inside `SUMPRODUCT`, and an operator over a range inside `SUM`, are one value. The rows that ask for those are stored as
array formulas, which Excel computes as it computes one typed today. **No row of `sumproduct.array.*` is excluded.**

*Rejected: evaluating the argument once per element, with a cursor.* No array to hold, but `B1:B9/SUM(B1:B9)` would sum
nine times, and a thousand rows a thousand times.

*Rejected: only `SUMPRODUCT` reads arrays.* It is the smaller change and the silent wrong answer above.

### 4. Arguments are evaluated when they are read, and once

**Chosen.** `FormulaArguments` holds the call's nodes and evaluates an argument the first time something reads it, then
keeps it. `IF`, `IFERROR`, `IFNA`, `CHOOSE`, `IFS`, `SWITCH` and `XLOOKUP`'s not-found are lazy because they read what they
need; none of them is a special case.

Today every argument is evaluated before the call. The answer is already right, since an error in an unread branch is
never read (`if.lazy.*` pass), and `IF(cheap, x, expensive)` pays for `expensive`: a `SUMIFS` over a column, for each row
of the sheet. It stops being only a cost with decision 2: an unread `OFFSET` would make a wait, and `A1:
=IF(TRUE,1,OFFSET(A1,0,0))` a cycle Excel does not have. Lazy costs a null check a read and saves the list of operands.
Inside an array argument, `IF` over an array test evaluates both branches.

*Rejected: a list of lazy functions in the evaluator.* An app's own `IF`-like function would not be on it.

### 5. One reader of a criteria, one of a wildcard, and a range's cells read once a step

**`FormulaPattern`** (`Evaluation/`): the wildcards `*`, `?` and `~`, case aside, over a whole text (`Matches`) or from a
position (`IndexIn`). It walks the text with two positions and no recursion, never through a `Regex`. Used by the
criteria, by `MATCH`, `XMATCH`, `XLOOKUP`, `VLOOKUP` and `HLOOKUP` where they take wildcards, and by `SEARCH`.

**`FormulaCriterion`** (`Evaluation/`): built from a criteria's value, once a call. An operator (`=`, `<>`, `<`, `<=`, `>`,
`>=`), then an operand read by the sheet's `SheetValueReader` (a number, a percent, a date in the culture, a boolean, an
error) or a pattern. `Matches(value)`, and `MatchesEmpty`. A criteria with an empty operand, an empty cell as a criteria,
and more than 255 characters (`#VALUE!`) follow the rows `sumif.empty.*`, `sumif.equals.blank`, `sumif.ne.blank`,
`countif.zero.empty` and `countif.long.criteria`.

**`FormulaCells`** (`Evaluation/`): the held cells of a range, row by row, each with its place in the range. It walks the
fewer of the range's cells and the sheet's, so a whole column costs what the sheet holds. The conditional functions walk
the held cells of the range they SUM, average or compare, beside those of the criteria ranges, all in one order, and never
the range's extent: an empty cell adds nothing to a sum. `COUNTIF` and `COUNTIFS` count the places held in any of their
ranges, and add the rest as a number where every criteria matches an empty cell.

**Kept for the step.** The first function that reads a range this way leaves its `FormulaCells` for the others, keyed by
the range. It is right by construction: a cell is settled before anything reads it (decision 2) and does not change again
in the step. It is dropped with the step, and past 1 000 000 cells kept no more are. `SUM` and the plain aggregates do
not use it, so a column of running totals keeps nothing.

**The honest cost.** Nothing is indexed by value in this pull request. *n* lookups or conditional sums over *n* rows read
*n²* cells. Measured in the prototype, exact lookups that read half of the range each:

| | Bun | Node 24 |
|---|---:|---:|
| 5 000 over 5 000 rows, a key per cell read (what `Held` does today) | 1 321 ms | 1 214 ms |
| the same, the range's cells read once a step | 23 ms | 37 ms |
| the same, through an index by value | 0.4 ms | 0.6 ms |

At 100 000 conditional sums over 100 000 rows, one a row, the second line is 400 times larger: about ten seconds in Bun
for each step that changes the column, extrapolated and not measured. It is not usable, and the wiki says so. An index by
value (equality only: `>`, `<` and wildcards still scan) is a follow-up issue, with the same argument for why it is right
for a step. The bench records 5 000 over 5 000 beside the running totals.

*Rejected: the index now.* It is worth its own bench and its own review, after every row agrees.

### 6. Excel's calendar, in one class, and in the engine's own serials

**Chosen: 1 January 1900 is serial 1, as Excel's.** The rule sits where a date becomes a serial, in `SheetValue`:
`FromDate` counts one less for a date before 1 March 1900, and `Date` one more for a serial below 60, so a typed
`1/1/1900` holds 1 and a `=DATE(1900,1,1)` shows it. Serial 60, 29 February 1900, is no day of .NET's; `Date` answers 28
February for it, as today. Reproduced only inside the functions, `=DATE(1900,1,1)` would hold 1 and the cell would show
31 December 1899. A typed date before 1 January 1900 is text, as I understand Excel; #987 made it a negative serial.

This turns over what #987 recorded and the archived design repeated ("Excel's fictitious 29 February 1900 is not
reproduced"). It changes the value of the 59 days from 1 January to 28 February 1900 and of what is typed before them.
With it **no fixture row is a difference for its calendar**. Keeping #987's rule would put these on the list for good:
`date.year.zero`, `date.year.1900*`, `date.feb29.1900.minus`, `year|month|day.serial.zero` to `.60`, `*.text.time`,
`*.bool`, `weekday.serial.*` below 61, `weeknum.serial.0` and `.1`, `edate.serial.*`, `eomonth.serial.*`,
`datedif.serial.*`, `days.serial.60`, `networkdays.serial.*`, `workday.serial.*`, `datevalue.year.1900*`: 70 rows match these names, and most of them would differ.

**`FormulaCalendar`** (`Evaluation/`) holds the rule for the functions: serial to year, month and day, with day 0 of
January 1900 and 29 February 1900; year, month and day to serial, months and days rolling over; `#NUM!` below 0 and past
31 December 9999 (2 958 465). It uses `DateOnly` for every other day (`DayNumber`, `FromDayNumber`, `DateTime.DaysInMonth`),
whose twin holds a day as a plain number, where `DateTime`'s holds `BigInt` ticks. `WEEKDAY` is arithmetic on the serial.

**Dates:** `DATE`, `TIME`, `TODAY`, `NOW`, `EDATE`, `EOMONTH`, `WORKDAY`, `DATEVALUE` and `TIMEVALUE` answer
`SheetValue.FromSerial`. Excel leaves some of them as a bare number until the cell is formatted; there is no format to
apply here until slice 6 (#988), and 45351 tells nobody the date. The number is the same. Every other function answers a
number: `YEAR`, `WEEKDAY`, `DAYS`, `DATEDIF`, `NETWORKDAYS`…

**Text.** `DATEVALUE`, `TIMEVALUE` and `VALUE` read through the sheet's reader, in the page's culture: `31/1/2024` is a date
in pt-BR and `#VALUE!` in en-US. The fixture is Excel's in en-US; in the other three cultures the twin is compared with
.NET, as for every row. `VALUE` is what arithmetic already does to a text, except that a boolean and an empty text are
`#VALUE!`. Both gain what `NumberStyles.Currency` reads after the reader says text (`$1,234`, `-$5`, `(5)`: measured in
.NET, 1234, -5 and -5), in `FormulaCoercion.ToNumber`, so `="$5"+1` is 6. A cell's own `$5` stays slice 6's.

**A typed date is read as Excel reads one**, by the sheet's own reader (`SheetMomentReader`, `SheetClock`), over what #987
decided ("dates are read by .NET"). .NET's reading differs from Excel's in both directions, measured row by row in the saved
workbook: it takes `January 31 2024`, `Wednesday, January 31, 2024` and `1:30PM`, which are text in Excel, refuses `25:00`
and `Sept 5, 2024`, which Excel reads, and puts `1/31/30` in 2030, which Excel puts in 1930. A cell, a criterion, `DATEVALUE`
and text in arithmetic all read through it. The culture still says the order of the numbers, the marks, the months' names and
the words for the morning and the afternoon, each taken from a date the culture writes, which is all a browser holds of
them. What is written in none of those shapes, a date with the language's own words in it (`31 de janeiro de 2024`), is
still .NET's to read.

*Rejected: `DateTime.TryParse` first, and its answer corrected.* It cannot be corrected: it answers a date, not what it read
to get there, so `January 31 2024` and `January 31, 2024` come back alike.

### 7. The clock is the document's, read once a step; the dice are the calculator's

**`SheetDocument.Now`**, a `Func<DateTime>`, `() => DateTime.Now` until set. `SheetController.Now` goes: the entry's
Ctrl+; reads `Document.Now`, and an app or a test that set the controller's writes `controller.Document.Now = …`. Like
`Reader`, it is what the document needs to know what a cell means, and a sheet filled on a server with no controller has a
clock too. `SheetRecalculation.Now` reads it the first time it is asked and keeps it, so two `=NOW()` of one step agree on
both targets, and `INT(NOW())=TODAY()` holds across midnight. A sheet left open does not tick: the clock is read in a
step, as Excel's. Setting it recalculates nothing by itself.

**`FormulaCalculator(FormulaCatalog? catalog = null, Func<double>? random = null)`**: a number from 0 up to and without 1,
`Random.Shared.NextDouble` when none is given. A test hands a sequence. `RAND` and `RANDBETWEEN` take their numbers from it
through `args.NextRandom()`, and nothing else makes any. eqc refuses `System.Random` whole today (EQ2004), which is the
transpiler's gap: `Random.Shared` (`NextDouble`, `Next` in its three forms) crosses to `Math.random()`. It is honest for
the shared source, which promises no sequence; `new Random(seed)` promises one and stays refused.

An app's function reads the same two (`args.Now`, `args.NextRandom()`), and says it is `Volatile`.

*Rejected: `TimeProvider`.* It is .NET's clock, it does not cross (only the server uses it here), and every clock of the
engine is already a `Func<DateTime>`.

*Rejected: both `SheetController.Now` and `SheetDocument.Now`.* One clock, two doors (principle 13).

### 8. Names: a function knows its own, the stored name always wins, and nothing is cached

**Who is localised.** `FormulaFunction` gains an INTERNAL `Func<string>? LocalName`, set by each built-in:
`LocalName = () => FormulaNames.SUM`. The record carries it, so there is no list to consult: an app that takes `SUM` out
and adds its own has a function with no local name, shown as `SUM` in every culture.

**The rule, both ways** (on `FormulaDialect`, which gains the catalogue):

- *Shown:* a function's local name, unless another function of the catalogue is STORED under that name; then its own name.
- *Stored:* the function stored under the typed name; otherwise the one whose local name it is; otherwise the typed name.

Both give the stored name to its owner, so what is shown is always read back as the same function. An app's `SOMA` is
`SOMA` everywhere, and in that app the built-in shows `SUM` in pt-BR. No two of the 113 built-ins share a name in a
language, and none carries another's English name (checked over the table; a test keeps it so).

- **An English name typed in pt-BR is read** (`=SUM(1;2)` is stored and shown as `=SOMA(1;2)`). Excel answers `#NAME?`; we
  prefer that a formula pasted from a page works, and no formula Excel accepts reads differently.
- **A name nothing knows** is stored in capitals as typed, shown so in every culture, and is `#NAME?`. `FILTRO`, Brazil's
  name for a function we do not hold, is stored as `FILTRO`: the engine cannot know what it is.
- `TRUE` and `FALSE` without parentheses are the sheet's words (#987), and the formula also reads the culture's name of
  the function `TRUE` and the English word. The SDK has no French or German strings, so there the sheet's words are `TRUE`
  and `FALSE` unless the app sets them: `=WENN(WAHR;1;0)` is read, and written back `=WENN(TRUE;1;0)`, as its cells show.
- **Error codes** stay English, shown and typed, as the spec says.

**No dictionary per culture.** Shown needs none: a lookup in the catalogue and a resource read. Stored needs the reverse
map only for a typed name that is no stored one, and the dialect builds it then and is dropped after the reading it was
made for. Building it for 113 names is 3.6 µs in .NET, measured with the names in memory. A cache by culture would need
the culture's name, which eqc does not carry to the browser (EQ2004), and would go stale when a page's strings arrive
after the page (`addStrings`).

**The language is the interface's.** A resx answers for `CurrentUICulture` and the separators for `CurrentCulture`, which
is .NET's split and Excel's: a German Excel on a Swiss system writes `=SUMME(1.5;2)`.

**The resx reaches the browser with one change, in the pack.** `FormulaNames.resx` and its four cultures sit beside
`FormulaNames.Designer.cs` at the project's root, as `SdkResources` does. In the source tree eqc finds them there. In the
package it looks beside the Designer under `tools/source`, and `EqPackSourceLibrary` packs no resx: it will pack every
`.resx` of the project at its own path. They are NOT lines of the marker, whose lines eqc parses as C#. The rest works
for any source package as it does for a referenced project (`StringCatalogs`: the keys the pages read, by culture, the
catalogue told apart by its class). .NET reads the satellite assemblies `dotnet pack` already places. The page that
reaches the calculator carries 113 strings, 3.6 KB raw and about 1 KB gzipped (measured from the table).

**The files:** neutral (English), `pt-BR`, `es`, `fr`, `de`. **`pt-PT` shows English names**: .NET asks `pt-PT`, then
`pt`, then the neutral, never `pt-BR`, and Portugal's Excel names functions differently (`CONTAR.SE` where Brazil's is
`CONT.SE`). An English name is true and is accepted; a Brazilian one would be wrong. A `pt` file needs the same reading of
Microsoft's pages, in a follow-up issue. `es` answers for every Spanish-speaking country, not confirmed for Mexico's.

**The tokenizer needs no change:** it reads letters of any script, digits, `_` and `.` (measured: `Ñ` and `Ú` are letters,
and `é.não.disp` upper-cases as `É.NÃO.DISP`), and a word directly before `(` is a name even where it is a cell or a
column: `E(`, `Y(`, `O(`, `SE(`, `COL(`, `LOG10(`. In the four languages the list separator is a semicolon and no name
holds one. The completion lists the shown names and the hint writes them; both go through the two rules above. The
parameters' names in the hint stay English.

*Rejected: a public `LocalName`.* The spec says an app's function keeps its name. Opening it later is one keyword.

*Rejected: shipping `pt-BR` as `pt`.* It would show Brazil's names in Lisbon.

### 9. Order of work, and what it costs

The groups and their files are under "Tasks changes". One engineer lands the seam and the walk while another lands the
operand; from there the functions split by file. The names' resx and Designer come first of all, so every function is
born with its `LocalName` and no file is opened twice.

**Weight.** Today, recorded: 134 modules, 1 317 ms of a cold eqc build, 63 ms of a save, and 288 KB bundled in a Debug
save of the dashboard's sheet (`formulas-package-cost.json`). After: about 215 modules and, at the same cost a module,
about 2.1 s cold, extrapolated; a save should not move, since only the page is compiled (#2224). `TheFormulaPackageHasACostTests`
measures it and its record is regenerated once, at the end. The weight a person downloads is the gzipped shared chunk
that holds the catalogue, in CI's step "The page modules' sizes, reported", read from `main`'s last run and from this
pull request's; both numbers go in `docs/SPREADSHEET-PLAN.md`. The served `runtime.js` moves by the seam alone.

**Deferring a tier is not worth it.** An evaluation is synchronous, so a tier loaded later is a sheet that shows `#NAME?`
until it arrives, and the catalogue is one chunk that only a page with a calculator loads.

## Risks / Trade-offs

- [The implicit conversion at a lambda's return, an enum as a record's default, `Random.Shared`: not measured through
  eqc] → the first task of the operand's group runs an app's function on both sides before the 42 are edited.
- [Excel's binary search over unsorted keys, `DATEDIF`'s `MD`, `CEILING.MATH`'s signs] → the saved workbook answers; a row
  we do not reproduce is recorded with its reason, never guessed. All of them are reproduced.
- [The save is not in the tree, so the agreement test is red until the tiers land] → the save is committed with the group
  that makes it pass; 2 500 lines of "not written yet" are never written in the differences file.
- [An array over a big range allocates] → the compressed axis and the limit of decision 3, and the bench.
- [An app's function that computes a reference and is not `Volatile`] → `#REF!`, documented on `Volatile`.

## What the fixture asks Excel for these decisions

The rows are in `formulas.fixture.tsv` before the workbook is saved. `range.op.*` settle a range whose end is computed;
`sumproduct.array.*`, `sum.array.*` and their like settle the arrays; `row.names.itself`, `offset.names.itself`,
`index.names.itself` and `if.names.itself` say when a formula that names its own cell is circular. A formula between
braces in the table is stored as an array formula: Excel reads a plain formula of a file by the rules from before
dynamic arrays, and an array formula as it reads one typed today, which is what decision 3 follows.

Rows expected as known differences, written by hand with their reason once the save confirms Excel's side:
`indirect.r1c1`, `indirect.r1c1.relative`, `indirect.r1c1.relative.left`, `indirect.r1c1.range` (R1C1 is a non-goal, so
every text read as R1C1 is `#REF!`); `indirect.sheet.name`, `indirect.sheet.quoted` (one sheet until #992).

## What Excel's answers changed

Excel for the web calculated the table twice: 2,975 rows, 88 of which differed, then 3,473, with 498 rows written to tell
apart the rules the first pass left open. The engine agrees with all but the 14 rows of `formulas.differences.txt`, each with
its reason. The rules no documentation says, read from the rows:

- **Exact and shown numbers.** `VLOOKUP`, `HLOOKUP`, `MATCH`, `XLOOKUP`, `XMATCH` and `RANK.EQ` compare numbers bit by bit.
  `=`, `SWITCH` and the criteria compare fifteen significant digits.
- **Searches by halving** stop at the first equal value they meet and then walk to the last of the equal ones beside it, and
  look only at values of the lookup's kind.
- **`~`** makes any character after it that character, and is nothing at the pattern's end.
- **A joined text past 32,767 characters** is cut by `&` and `CONCATENATE`, inside a formula, and is `#VALUE!` in `CONCAT`,
  `TEXTJOIN`, `REPT`, `SUBSTITUTE` and `REPLACE`.
- **A time of day** is read to the nearest second by `HOUR`, `MINUTE` and `SECOND`, half a second before midnight being the
  next day.
- **The functions that came from the analysis pack** (`EDATE`, `EOMONTH`, `WORKDAY`, `NETWORKDAYS`, `WEEKNUM`,
  `RANDBETWEEN`) refuse a boolean, and a range where they read one value.

## Decided when this design was adopted

- **The 1900 calendar is Excel's** (decision 6), over what #987 recorded: Excel is the authority on what a sheet holds.
- **Every function that reads many values computes arrays** (decision 3). Nothing spills, so dynamic arrays stay a non-goal.
- **pt-BR `XOR` is `XOR`**: its article's syntax, its examples and the page's title say so against the heading alone.

## Open questions

For the engineer: does `NumberStyles.Currency` cross with the culture's symbol in all four cultures (the grammar is in
`number-grammar.ts`; not run)?

Follow-up issues: an index by value for exact lookups and equality criteria; `FormulaNames.pt.resx`; the SDK's strings in
French and German.
