# Proposal

Closes #2776, a Bug of the spreadsheet's formulas (#989).

## Why

Excel is the authority for what a formula answers, and two answers of the engine had never been measured in it. Both were
wrong. `=MOD(1E+20,3)` answered 0, a remainder that is not in a double, where Excel answers `#NUM!` from a quotient of
1.1259E+12. `=TEXTJOIN(C1:C3,TRUE,"a","b","c","d")` with C2 empty used the two other delimiters in turn, where Excel
writes nothing at the empty one's turn.

An array's limit counted its places alone, so a long text joined to every row number of the sheet asked for thirty
billion characters: a browser answered it, and .NET ran out of memory and held `#VALUE!`.

## What Changes

- **`MOD` is `#NUM!`** where |number / divisor| is 1 125 900 000 000 or more, as measured on each side of it.
- **`TEXTJOIN` takes its delimiters place by place**, the empty ones too, a range's and an array's.
- **An array holds up to 67 108 864 characters of computed text**, and past it the answer is `#NUM!`, the same on every
  target.
- Twelve cases of the fixture pin the first two, saved by Excel.

## Impact

- `eQuantic.UI.Sheet.Formulas` alone. No public member changes.
- docs/PRINCIPLES.md: one engine for both targets, and Excel's saved workbook the authority of every answer.
- `openspec/specs/spreadsheet-formulas`
