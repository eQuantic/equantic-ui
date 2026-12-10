## ADDED Requirements

### Requirement: A typed input is read as the value it means

A cell SHALL hold, beside the input that was written into it, the value the input means, read when it is
written, in the culture the app runs in, by .NET's own rules and as Excel reads it, on every target: a number
written with the culture's digits, sign, decimal separator and exponent, its group separator accepted only where
it separates whole groups as the culture writes them, and a trailing percent sign dividing it by a hundred; a
date, a time or both, as the culture's own reading of a date and a time takes them; a boolean, when the input
is the culture's word for true or for false in any case; an error, when the input is one of Excel's seven error
codes; text otherwise. An empty input SHALL hold no value. The value SHALL stay what it was read as when the
culture changes later, as Excel keeps it.

#### Scenario: Numbers in English

- **WHEN** the culture is `en-US` and `1234567`, `1,000`, `7,01`, `-1.5e3` and `50%` are written into cells
- **THEN** they hold the numbers 1234567, 1000 and -1500, the text `7,01`, and the number 0.5

#### Scenario: Numbers in Portuguese

- **WHEN** the culture is `pt-BR` and `7,01`, `7.01`, `1.000,5` and `1.00,5` are written into cells
- **THEN** they hold the number 7.01, the text `7.01`, the number 1000.5 and the text `1.00,5`

#### Scenario: Dates, booleans and errors

- **WHEN** the culture is `pt-BR` and `10/12/2026`, `14:30`, `verdadeiro`, `FALSO` and `#N/A` are written into cells
- **THEN** they hold the date 10 December 2026, the time 14:30, the booleans true and false, and the error `#N/A`

#### Scenario: The same reading on both targets

- **WHEN** the conformance table of inputs runs in `en-US`, `pt-BR`, `de-DE` and `fr-FR`
- **THEN** the engine in .NET and its transpiled twin in the browser read every input as the same value

### Requirement: A cell shows its value's kind

A cell SHALL show its input, standing at the end of the cell when its value is a number or a date, at its start
when it is text, and in its middle when it is a boolean or an error. Text wider than its cell SHALL run over the
empty cells after it in its row, as far as it needs, with no gridline drawn through it, and SHALL stop at the
first cell that holds something, cut there. A number or a date wider than its cell SHALL show `#` repeated to fill
the cell instead. Each cell SHALL still be read by a screen reader as what it shows.

#### Scenario: Alignment by kind

- **WHEN** B2, B3, B4 and B5 hold `1234567`, `hello`, `TRUE` and `#DIV/0!` in `en-US`
- **THEN** B2 stands at the end of its cell, B3 at its start, and B4 and B5 in its middle, on the web and on Photon

#### Scenario: Text spills over empty neighbours

- **WHEN** B2 holds sixty characters of text, C2 and D2 are empty and E2 holds `7`
- **THEN** B2's text runs over C2 and D2 with no gridline through it, stops at E2, and C2 and D2 still read as blank

#### Scenario: A number too wide for its column

- **WHEN** B2 holds `123456789012345678` in a column 96 points wide
- **THEN** B2 shows `#` repeated across its width, and widening the column shows the number again

### Requirement: A calculator computes the inputs it claims

The engine SHALL let an app give the controller a calculator. An input the calculator claims SHALL hold the value
the calculator answers for it, computed again when the calculator says the cells it reads changed, and SHALL show
that value as Excel's General format writes it in the culture, by its kind. Without a calculator, every input
SHALL be read as the previous requirement says.

#### Scenario: No calculator

- **WHEN** no calculator is given and `=7*6` is written into B2
- **THEN** B2 holds the text `=7*6` and shows it at the start of its cell

#### Scenario: A calculator that multiplies

- **WHEN** a calculator claims inputs that start with `=` and answers 42 for `=7*6`, and `=7*6` is written into B2
- **THEN** B2 holds the number 42 and shows `42` at the end of its cell, and its input is still `=7*6` in the formula bar

### Requirement: The fill handle fills series

A fill SHALL continue what its source holds, as Excel does: two or more numbers by their step, one date by a day
and two or more dates by their step, a weekday or a month written as the culture writes it in full or short by the
next ones, a text ending in a number by that number counting on, and anything else by copying it; one number SHALL
be copied. Holding Ctrl (⌥ on a Mac) while the fill is dragged SHALL switch between the series and a copy. A fill
up or to the left SHALL count back.

#### Scenario: Two numbers

- **WHEN** B2 and B3 hold `1` and `3`, B2:B3 is selected and its handle is dragged to B6
- **THEN** B4, B5 and B6 hold `5`, `7` and `9`

#### Scenario: One number, and the copy switched

- **WHEN** B2 holds `7`, B2 is selected and its handle is dragged to B4, then the same is done holding Ctrl
- **THEN** the first fill puts `7` in B3 and B4, and the second puts `8` and `9`

#### Scenario: Names and dates

- **WHEN** in `en-US`, B2, C2, D2 and E2 hold `Mon`, `January`, `12/10/2026` and `Item 1`, and each is filled down two cells
- **THEN** B3:B4 hold `Tue` and `Wed`, C3:C4 `February` and `March`, D3:D4 `12/11/2026` and `12/12/2026`, and E3:E4 `Item 2` and `Item 3`

### Requirement: A double-clicked fill handle fills down to the data beside it

A double-click on the fill handle SHALL fill the selection down to the last row of the block of data that the
column to its left holds from the selection's first row, or the column to its right when the left one is empty
there, as a drag of the handle to that row would.

#### Scenario: A column of names beside it

- **WHEN** A2:A10 hold names, B2 holds `1`, B3 holds `2`, B2:B3 is selected and its fill handle is double-clicked
- **THEN** B4 to B10 hold `3` to `10`, and B11 is empty

### Requirement: The fill handle dragged back clears what it leaves

Dragging the fill handle back into the selection SHALL shade the cells it leaves and, on release, SHALL clear them,
as one step that undo takes back.

#### Scenario: Dragged back two rows

- **WHEN** B2:B5 hold `1` to `4`, B2:B5 is selected, and its handle is dragged up to B3 and released
- **THEN** B4 and B5 are empty, B2:B3 is selected, and one undo puts `3` and `4` back

### Requirement: AutoComplete offers the column's own text

While a cell is being entered, when what was typed is the start of exactly one text that the column holds in the
cells above and below it without a gap, the entry SHALL show the rest of that text, selected after the caret;
typing on SHALL replace it, Backspace SHALL take it away, and Enter or Tab SHALL commit the whole text. A start
that matches several texts, or a number, SHALL offer nothing.

#### Scenario: One name in the column

- **WHEN** B2:B4 hold `Lisbon`, `Porto` and `Braga`, B5 is active and `Po` is typed
- **THEN** the entry shows `Porto` with `rto` selected, and Enter writes `Porto` into B5

#### Scenario: Two names that start alike

- **WHEN** B2:B3 hold `Paris` and `Porto`, B4 is active and `P` is typed
- **THEN** the entry shows `P` and offers nothing

## MODIFIED Requirements

### Requirement: The status bar sums what is selected

A status bar the app places beside the grid over the same controller SHALL show, while the selection
holds two or more cells in use, the Count of the cells in use it covers and, when one or more of them
hold a number, their Sum and their Average, each counted once however many ranges cover it, written in
the page's language and culture, the Sum and the Average as Excel's General format writes them in its
status bar: in eleven characters, the places that fit after the whole part, and in scientific notation
past them or where it keeps more of the value; no Sum and no Average where the sum passes what a decimal holds. The summary SHALL read the
cells the ranges cover or the cells in use, whichever are fewer. A cell SHALL count as a number when its value is a number or a date. In add mode the status bar SHALL say so.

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
