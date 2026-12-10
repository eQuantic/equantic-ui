# Design

## Context

The sheet's document (`SheetDocument`, `eQuantic.UI.Sheet`, transpiled into the runtime) keeps one string per cell
in use, and so does everything around it: the history's snapshots, the clipboard's TSV, the status bar's summary,
which reads a cell as a number only when its text parses as a plain number with no group separator
(`NumberStyles.Float`). The `Spreadsheet` component draws each cell as a clipped box holding one line of text
with an ellipsis, at the start of the cell. `SheetController.Fill` tiles the source over the target. The entry is
a code document (`CodeEditorController`), the cell's editor and the formula bar being its two views.

Two facts shape the reading. .NET's own `NumberStyles.Number` reads `7,01` as 701 in `en-US` and `7.01` as 701 in
`pt-BR` (the plan measured it), where Excel reads both as text. And the transpiler refuses a read of
`NumberFormatInfo.NumberGroupSizes` (EQ2004, `transpiler-bcl`), so code that crosses to the browser cannot read
the group sizes it would need to apply Excel's grouping rule directly.

## Goals / Non-Goals

**Goals:**

- One value model and one reader, in the engine, so the web and Photon read every input alike, and .NET is the
  judge (the conformance suite executes both sides).
- The contract #989 builds on: the value a cell holds, and a seam where a calculator answers the inputs it claims.
- Display by kind, spilling text and `###` with no change to the realizers.

**Non-Goals:**

- Number formats, currency and the format an input implies (`R$ 10` and `$10` stay text): slice 6 (#988).
- Formulas, references and recalculation order: slice 7 (#989), behind the seam.
- Error codes in the culture's words: Excel's seven English codes are read in every culture; a calculator writes
  its own.

## Decisions

### 1. A value beside the input, read when it is written

*How Excel and Sheets solve it:* a cell stores its value and its type (OOXML's `n`, `s`, `b`, `e`), a date being a
number of days since 1899-12-30 with a date format; what was typed is read once, in the user's locale, and the
value is kept, so a workbook opened in another locale keeps its numbers.

`SheetValue` is a readonly record struct: a `SheetValueKind` (`Empty`, `Number`, `Text`, `Boolean`, `Date`, `Error`),
a `double` number (a date's being its serial day count, as Excel's, a boolean's 1 or 0), the text and a `SheetError`
(Excel's seven codes). The document keeps the value beside the input, read when `SetCell` writes the input, in the
culture current then and with the reader's words; the history's snapshots carry both, so an undo restores the value
that was read, not one read again in another culture. `GetCell` keeps answering the input; `GetValue` answers the
value. An app loading a sheet writes inputs, as a user types them, or values (`SetValue`), as an import that knows
them does.

*Alternatives:* reading the input again on every draw follows a culture switch but changes what a sheet holds when
a page's culture changes, which neither Excel nor Sheets does; keeping only values loses what was typed, which the
formula bar shows.

### 2. The reader: .NET's parse, Excel's grouping, by formatting back

`SheetValueReader` reads in the current culture only, the one a browser holds besides the invariant (the transpiler
refuses a `CultureInfo` handed around), in this order, the first that takes the input winning: Excel's error codes; the culture's
words for true and false, in any case (the component hands them from `SdkStrings`; English when none are given);
a number; a date and a time; text.

- **A number** is parsed with `double.TryParse` and the culture, allowing a sign, the decimal separator, an exponent
  and group separators, with a trailing `%` dividing by a hundred. The grouping is then checked without reading
  `NumberGroupSizes`: when the input carries a group separator, its whole part SHALL be exactly what the culture's
  own `N0` writes for that number. So `1,000` is accepted in `en-US` (`N0` writes `1,000`), `7,01` is refused there
  (`N0` writes `701`), and `en-IN`'s `1,00,000` is accepted by its own culture, all through .NET's formatter, which
  the runtime already writes as .NET does.
- **A number misgrouped** is text, unless the culture's group separator is also its date separator, as in German,
  where Excel reads `1.5` as the first of May.
- **A date and a time** are read by `DateTime.TryParse` with the culture (`runtime-dates`), the number tried first so
  `1.5` stays a number where a culture would read it as a date, and only for an input written with a date's marks:
  with a letter, or with its numbers separated by the culture's date or time separator, a slash, a hyphen or a colon.
  .NET reads `7,01` as the first of July and `1 2` as the second of January, and Excel reads neither as a date. A
  clock alone is read by `TimeOnly.TryParse`, as its fraction of a day, where `DateTime` would add today. A date's
  value is its days since 1899-12-30, .NET's OLE Automation date and Excel's serial from March 1900.

Each rule is measured in .NET first (`dotnet fsi`), and pinned by a conformance table executed on both sides, per
culture.

### 3. The calculator seam

`ISheetCalculator`, given to the document (`SheetDocument.Calculator`), so a sheet an app loads is computed as one a
person types: `Claims(input)` says whether an input is
one it computes; `Evaluate(cell, input, document)` answers its value; `Dependents(cell)` names, in the order to
evaluate them, the claimed cells whose values follow a cell's. The document asks the calculator when an input is
written, and re-evaluates the dependents of every cell a step changed, in that order. Cycles, references and their
order are the calculator's to answer (#989); the engine only keeps the values. A computed value is shown as Excel's
General format writes it in the culture (the status bar's writer already does, #984).

### 4. Display by kind, spilling over transparent neighbours

The component aligns the cell's text by its value's kind. For spilling, the grid's background moves from every cell
to the table under them: an empty cell draws no background, only its gridlines, so text drawn past its own cell
shows through. The engine says how far a cell's text may run (`SheetController.SpillRun`: the empty cells after it
in its row, up to the first in use); the component measures the text, and when it is wider than its cell draws it
unclipped over as many of those cells as it needs, cut at the run's end, and leaves out the gridlines it crosses
(the source's end side and the neighbours' start sides, `BorderSides`). A number or a date wider than its cell
draws `#` as many times as fit. Each cell stays its own cell to a reader.

*Alternatives:* a span over the empty neighbours makes them one cell to a reader and drops them from their row,
which WebKit then misreads (#1081); drawing the text as a mark over the cells hides it from a reader and draws it
twice.

### 5. Fill series

`SheetController.Fill` reads each line of the source (a column filled down, a row filled across) as Excel does:
numbers by the step of a linear fit, one number copied; dates by their step, one date by a day; a weekday or a month
in the culture's full or abbreviated names (`DateTimeFormatInfo`) by the next names, wrapping; a text ending in a
number by that number; anything else copied. The modifier held at the release switches series and copy. A fill
that reaches back into its source clears the cells it leaves. A double-click on the handle is a fill to the last row
of the block the neighbouring column holds.

### 6. AutoComplete in the entry

On each text the entry takes in Enter mode, the controller looks up the contiguous texts of the active column
above and below the cell, case-insensitively, and when exactly one starts with what was typed, writes the rest
into the entry, selected after the caret: the next character replaces the selection, Backspace removes it, and a
commit takes the whole. Numbers, booleans and dates are never offered.

## Risks / Trade-offs

- [`DateTime.TryParse` accepts more than Excel in some cultures.] → The conformance table pins each case per culture,
  and a disagreement with Excel found there is recorded beside its row.
- [Spilling needs the width of a text and of its neighbours on every build.] → Measured only for text wider than its
  cell, which the measurer caches; the spreadsheet bench holds its ceiling with it.
- [The empty cells no longer draw a background.] → The grid's background is the table's; the pins of every cell are
  regenerated and reviewed.
- [A culture's boolean words come from `SdkStrings`.] → The engine stays free of strings and takes the words it is
  given, English by default.

## Migration Plan

`SheetDocument.GetCell` keeps answering the input, so an app that read a sheet keeps reading what was typed.
`SheetSummary` counts numbers from values: a cell like `1,000` now adds in `en-US`. No member is removed.
