# Design

## The contract between a shell and the engine

A `TextRaster` was one A8 page, tinted by the draw command. The colour version of a text could replace that page with an RGBA
one or stand beside it.

Replacing it bakes the ink into the pixels. The raster cache is keyed by everything but the colour, on purpose: a theme change,
a hover and a transition of colour redraw a text and rasterize nothing. A baked ink would lose that for every text with an
emoji, and would cost four bytes a pixel for a paragraph that holds one.

So the letters stay coverage and the coloured glyphs go beside them, in pages cut to what they hold. Emoji closer than a
line's height share one page, since a texture each costs a draw each, and ones further apart do not, since the room between
them would be held empty.

## Telling the ink from the colours

Three ways were weighed.

- **A list of characters.** Which character is drawn in colour depends on the platform, on its version and on the font. The
  list would be wrong the day after it was written.
- **The font's own answer.** Core Text says whether a run's font has colour glyphs. Android's `StaticLayout` says nothing about the
  fonts it fell back to, and a font with colour glyphs holds some with none.
- **The pixels.** A text drawn in white and again in black, over nothing, differs only where the ink is. With premultiplied
  pixels the ink's coverage is `white − black` in any channel, and what is left, `alpha − coverage`, is the colour's. A
  black outline inside an emoji and a white eye come out as colour, since the ink that would draw them the same is not
  the same in the other drawing.

The third is exact, needs nothing of the font, and is one piece of code for every shell. Its cost is a second drawing, and a
shell makes it only for a text that has colour in it: Core Text asks the font first, and Android and Windows look for a
pixel that is not the white they drew in. A symbol that a color font draws all in white (`⬜`) has no such pixel, so a text
that holds a symbol is drawn twice too (`ColorGlyphs.HasSymbol`).

## The letters beside an emoji

Core Text drew a letter 15% lighter in a colour bitmap than in the alpha-only one, measured on the sum of a word's coverage. A
word would change weight as an emoji is typed after it. So the runs of a line are drawn apart: the letters into the coverage, as
ever, and only the runs of a color font into the two colour bitmaps, which are as tall as the line and as wide as the runs that
stand near one another. A field being typed in has no width to wrap at, so a bitmap as wide as its line would grow with the text.

Android and Windows draw a text's letters into a colour bitmap already, in white, and the coverage of the white drawing is the
one kept, so their letters are what they were.

## An Rgba8 texture and the paint's alpha

The shader and the Reference backend ignored the paint of an Rgba8 texture. They now multiply by its alpha, and by nothing
of its colour, as Impeller does. The images the realizer draws give an opaque paint, so nothing changes for them, and the
goldens say so. Where the paint is a gradient, the realizer draws the page's outline, an A8 texture made from its alpha the
first time one is asked for.
