## Prior art

- **Flutter** has the nearest shape in `WidgetSpan`, a placeholder inside a paragraph that its text measures and its
  caret passes as one character. It takes a character of the text (U+FFFC), which a copy then has to leave out.
  **Blazor** and **MAUI** have nothing inside a line of text. None knows a language service.
- **VS Code** is the model, as in every slice of the editor. A hint is injected text: the line's projection counts it
  and the document does not. It asks about the lines in view and 30 more on each side, again on a scroll and after an
  edit, joins every provider's answer, keeps the old hints moving with the text meanwhile, and cuts a line's hints at 43
  characters. The caret never rests inside one, and where it stands at its place comes from how the hint was glued to a
  word. Only the ideas are here.
- **The Language Server Protocol** answers a position, a label (a string, or parts that carry a link and a tooltip
  each), a kind of two (a type, a parameter), room on either side, edits that accept the hint and a tooltip.
- What differs: the caret stands by the text the hint is about, read off the characters on either side, where VS Code's
  side comes of the word the hint was anchored to. The label is a string: its parts, its tooltip and its edits are what
  a pointer does with a hint, and wait for a slice of their own.

## Context

`CodeLineCells` is the one map from a document column to the cell it is drawn on. The engine places the caret, the
bands and a press through it, and the block draws the cells it names, so what enters the map is everywhere at once. The
other services are sessions on the controller over `ProviderQuestion`, which hears every edit as one `CodeEdit`.

## Goals / Non-Goals

**Goals:**

- One place knows a hint takes room. No caller adds an offset of its own.
- A line with no hint costs what it did, in time and in memory.
- A keystroke moves nothing under the person's eyes but the text they type.

**Non-Goals:**

- Parts of a label, a tooltip, a link and accepting a hint with a double press.
- Holding a chord to show or hide them. `ShowInlayHints` is a value an app sets from a key of its own.
- Hints in a diff, in a cell or in a formula bar, whose grid is measured in a proportional face.

## Decisions

- **A hint is cells between two columns.** The map keeps, for each boundary, the cell where what is before it ends and
  the one where what is after it begins, and with no hint they are one number. The document's columns do not change, so
  the edits, the history, the search and the clipboard know nothing of it.
- **It takes whole cells**: its label at nine tenths of the code's size, a cell of room inside its wash, and one more on
  either side when the provider asks. What follows it stays on the grid, on both targets, whatever a font does with a
  smaller size.
- **A tab after a hint keeps the stop it had.** The stops are the text's, and the line moves along by the hint's cells.
  Counted on what is drawn, a hint would shift a column of comments by a different amount on each line.
- **The caret stands by the text the hint is about**, which is also where what is typed appears. A parameter's name is
  about what follows it, so the caret at its column stands after it. The kind alone does not say it for a type: one
  after a name (`total: int`) is about the name before it, and C# writes a lambda's before the name (`(int x) =>`). So a
  type is about the text it stands against: what precedes it, unless that is white space, or a bracket with a name after
  the hint. Several at one place are drawn in the order they were answered, and the caret stands after the last one that
  is about what follows.
- **A range covers its text and no hint at its ends.** A band or a mark runs from the cell where its first character
  begins to the one where its last ends, so the box around a bracket is not stretched over the name beside it. A hint
  inside the range is covered.
- **A press on a hint lands on its column, and nothing is under a pointer there**: no hover, no link.
- **Every provider is asked, and their hints are joined**, in the providers' order where two stand at one place. One may
  know types and another parameters. A provider that throws leaves the others' standing.
- **They are asked about the lines in view and a page on each side, 30 lines at the least**, and only the hints of those
  lines are held: an answer replaces them all. Kept from before, the ones out of view would grow with the file and be
  about a text nobody asked of since. A view that goes past what was asked asks again, once it has rested 50 ms, and so
  does a document that opens, for the editor to say how much of it shows. With no view reported the whole document is
  asked.
- **An edit is answered 300 ms after the last one**, and each key starts the wait again. A hint that arrives moves the
  line, so none arrives under somebody typing, where a colour may.
- **The hints are carried through every edit.** At a hint about what precedes it, what is typed goes before it while it
  could be more of that name, and after it otherwise. At one about what follows, it goes after the hint, and white space
  alone before it, since that moves the text along. One inside what is replaced goes.
- **The label is in the theme's secondary ink over a wash of that ink.** The muted ink, which a line number has, read at
  4.34:1 over the wash in Photon's light theme and at 3.2:1 in Material's, under the 4.5:1 text of this size needs.
- **A label is one line of at most 43 characters**, cut with an ellipsis on a whole text element. One with nothing to
  show is left out.
- **Only an editor turns them on** (`InlayHints.Enabled`), as it does the occurrences. A controller is also a diff's
  side and a cell.

## Risks / Trade-offs

- [The hints of a line arrive after it is drawn, and move it] → The page asked around the view has them there before a
  scroll shows the line, and an edit's wait for a pause.
- [The widest line grows as hints arrive, and with it the sideways scroll] → It grows by what is drawn. Kept at the
  text's width, the end of the widest line could not be reached.
