## Context

A line of code is drawn on a grid the engine counts (`CodeLineCells`), and the font answers with its own advances. In Menlo at
13 dp a column is 7.83 wide, so two are 15.65, and the ideographs come from a fallback whose advance is 13. Something has to
give each of them the other 2.65.

## Prior art

- **Flutter** has no code editor and no grid of cells. Its `TextStyle.letterSpacing` is the space after each character, which is
  what `TypeStyle.Tracking` is here.
- **.NET MAUI** and **Blazor** draw no code either.
- **xterm.js** has the same grid and the same fallback fonts. Its DOM renderer measures each character once (`WidthCache`) and
  writes the difference to its cells as the span's `letter-spacing`, and characters of one spacing share a span
  (`DomRendererRowFactory`). The idea is taken from there.
- **VS Code** gives up the grid: it asks the browser where a character was drawn. The caret, the bands and the marks here are
  placed by the engine before anything is drawn, on three systems, so the drawing follows the grid and not the other way.

## Decisions

**One text for the letters that follow each other, spaced by its `Tracking`.** The box around it stays, so whatever the text
measures, what follows it on the line stands on its cells. The space is a whole number of hundredths of a dp, which is what a
page is written with, and rounded down: a text a hair wider than its box ends in an ellipsis.

**At most 32 letters a text.** A rounded space puts each letter up to a hundredth further from its cells than the one before
it, so the last of 32 is a third of a dp off at most, and the next text starts on its cells again.

**The text is measured as it will be drawn, and the answer decides.** A text that takes its cells is drawn. One that does not
is cut where the advance of its letters changes, and each stretch is measured the same way. On a Mac a browser takes kanji from
one font, 13.26 wide at 13 px, and kana from another, 13 wide, so a line of Japanese is a text for each stretch, and one space
for all of it would walk the letters off their cells. What still does not fit is drawn as the boxes it was. There is no list of
fonts, scripts or targets to keep.

**Whether the target spaces letters is asked first, once a build.** Two characters measured with a space and without it answer
it. Where nothing is spaced no text can fit, and asking that of every run would measure each letter of a view at every build,
for the boxes that are drawn anyway. No shell of Photon spaces letters yet, so today that is every native window.

**Letters only.** A browser sets wide punctuation closer to what is beside it (`text-spacing-trim`), a canvas may not, and an
emoji comes from another font. Each keeps its box. So does a letter written in more than one character.

**Without a measured column there is no grid.** The server's page draws the run at the font's own advance, and the first build
in the browser, which measures, puts it on its cells.

### What was not chosen

- **Building only the columns in view.** It bounds a line of any length, and leaves the 1,750 characters of a page in view as
  they are: 13 ms a frame. It would also leave the page a server writes with a box for each. Lines longer than the view cost
  what a line of Latin letters does now, a text a token.
- **A property of `Text` for the advance of each element.** It would be a second way to say what `Tracking` says, and each
  realizer would have to place the glyphs itself.

## Risks

- The space goes after the last letter too, inside the box, where nothing shows it.
- Two measures a build, two a text, and one more a letter where a text mixes advances. They are the measures the layout of a
  frame makes for the same text on Photon, and a canvas answers one in microseconds.
