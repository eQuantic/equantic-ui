# Design

## Context

Measured in Excel for the web on 23 December 2026. `MOD`: 1125899999999 by 1 is 0, 1125899999999.5 by 1 is 0.5 and
1125900000000 by 1 is `#NUM!`, the negatives alike, and 3377699999999 by 3 is 2 where 3377700000000 by 3 is `#NUM!`, so
the quotient decides and not the number. `TEXTJOIN` with `-`, an empty cell and `*` as its delimiters writes `a-bc*d`,
`a-bc*de-f` over a fourth empty cell, and a block of delimiters is read by rows.

## Prior art

Flutter, Blazor and .NET MAUI have no formula engine. Excel is the one this engine follows, and its older documentation
gives `MOD` another limit (134 217 728 times the divisor), which is no longer what it answers.

## Decisions

**The delimiter is read at its place, when it is written.** Its places are not listed first: a whole column of delimiters
has a million of them, and a join writes a few. The held delimiters are still walked once, for the first error among them
and to know whether any writes something.

**The characters are counted where an array's values are made**, in one class that both the operators and the functions of
one value use, and the making stops there. Counting them before is not possible, since a function decides its text's
length. The limit is sixteen characters for each of the most values an array may hold, 128 MB in .NET.

**It is `#NUM!`, as the limit of places is.** Excel answers the formula of the example, since it computes it row by row and
keeps no text. An engine that does the same for every function is a change of another size, and no sheet was seen that
needs it.

## Risks

An array of long texts that .NET held before, between 67 million characters and its memory's end, is `#NUM!` now.
