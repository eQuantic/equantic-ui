# Design

## Prior art

- **Flutter.** A paragraph of many colours is one `RichText`, a tree of `TextSpan`s that inherit the style above them and say
  what differs. `EditableText` builds the same through `buildTextSpan`, which is where an app colours its code.
- **.NET MAUI.** `Label.FormattedText` holds `Span`s for the same reason: a label each would measure and lay out each word.
- **Blazor** has no text of its own, and its apps write `span`s in a `pre`.
- **The two editors of #3081** draw a line as one element whose children are spans, with a class for the colour.

The vocabulary has the idea already, `Text.Spans`, which the web writes as spans in one element and Photon lays out and
draws run by run on one line (`MeasureRuns`). The code block was written before it and never moved to it.

## Decisions

1. **`CodeLineText` gathers a line and puts it in its row.** The walk over the tokens, the selection's ink, a diff's changed
   words and the wide letters stays as it was, and says what to write and what to place. The runs are joined in one place,
   so a rule about them is one rule.
2. **A space takes no run of its own.** It shows no colour. It goes with the run before it, and at the start of a line, or
   after a box, with the one that follows.
3. **A row is as wide as its text: the lines' column stands its rows at the start.** The rows of a stretched column are as wide
   as the column, which is the code's width, and a text in a row that has no room for it is cut with an ellipsis. A server measures nothing, so its
   column is a few pixels wide and every line was cut in the first version of this change. A face whose runs do not add up to
   a whole count of cells would lose its last letters the same way.
4. **The text says the whole line in `Content` too**, which is what a reader is given on Photon: a line, where it was a word
   at a time.
5. **A gutter nobody measured takes its width from its longest number, laid out.** A server has no fonts. It could guess the
   advance of the face, 0.6 of its size, and be wrong by a pixel a digit in Consolas and by more in an app's own. The digits
   themselves, in a box of no height that a reader is not told of, give the column the width the browser draws them with. They
   are zeros and not the number, since the metrics are in the value each row is kept by and a line more would build every row.
6. **What is as wide as the code takes the room it has, and what stands on columns waits.** On that page a changed line of a
   comparison had a wash as wide as its margins, and a hint's dots stood at the start of its line. A width of 100 percent is what a
   page means by filling a scroll view, which Photon cannot say, and Photon always measures.
7. **The gutter's spare room is a marker's.** It was one digit, 7 or 8 pixels, for a marker and a gap of 11, so the number of a
   marked line as long as the file's last was cut (#3160).

## What it does not do

It does not make a key or a jump much faster. In Chromium a prototype took 2 to 8 percent less time a gesture. What it buys
is the document, its first draw and the memory of the page.
