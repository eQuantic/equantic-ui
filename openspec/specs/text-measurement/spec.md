# text-measurement Specification

## Purpose
What Photon charges for the text it lays out: the stand-in every golden and every layout test
measures with when a shell registers no measurer of its own, and what every measurer a shell
registers promises of a line it cuts.

## Requirements

### Requirement: The stand-in measurer charges every space

The measurer Photon lays text out with when a shell registers none SHALL charge a space its advance:
between two words, at a paragraph's ends, and in a run that is only a space. A break SHALL drop the
spaces it falls on. A rich paragraph SHALL therefore measure as the same sentence without emphasis, on one line or broken
over several, whichever run its spaces belong to.

#### Scenario: A rich paragraph and its plain twin

- **WHEN** "alpha", "alpha beta", "alpha beta gamma delta", " alpha" and "  alpha beta" are measured as
  one run of a rich paragraph and as plain text
- **THEN** each pair measures the same width

#### Scenario: A rich paragraph that breaks

- **WHEN** "alpha beta", "alpha  beta" and "  alpha beta", and "alpha beta" as the runs "alpha "
  and "beta", are measured in a box that holds their first line and one space more
- **THEN** each breaks after its first line and measures as its plain twin, without the spaces the
  break falls on

#### Scenario: The space a Mac draws

- **WHEN** the gap between "a" and "b" is measured by CoreText and by the stand-in, in the body face
- **THEN** the two are within a tenth of the font's size

### Requirement: A cut line ends in a trailing mark inside the width measured

Every measurer a shell registers SHALL end the last line of a block cut to its `maxLines` in a trailing ellipsis that
lies inside the width it reports for that line, and the rasterizer that shares its layout SHALL draw that same line.
The line SHALL keep its beginning, and SHALL report that it was cut. A line that was not cut SHALL report no cut.

#### Scenario: A paragraph cut to one line

- **WHEN** "the quick brown fox jumps over the lazy dog and keeps going well past the edge of the box" is measured in
  the body face in a 160 box, cut to one line, by every measurer the machine hosts
- **THEN** the line reports a cut, measures wider than the first line the same text wraps to and no wider than the box

#### Scenario: The raster draws the line measured

- **WHEN** the same paragraph is rasterized at scale 1, cut to one line in a 160 box, by every rasterizer the machine
  hosts
- **THEN** the bitmap is within two pixels of the measured width, and its ink reaches past the first line the same text
  wraps to

### Requirement: On DirectWrite the cut runs to the character

DirectWrite SHALL cut the last shown line at a character, from the line laid out to the end of its paragraph, so the
text before the mark runs past the last word the wrap kept. A line that ends its paragraph SHALL NOT be cut, and the
paragraph after it SHALL NOT be measured into it or drawn on it.

#### Scenario: Past the wrap

- **WHEN** the paragraph is measured by DirectWrite in a 160 box cut to one line, and "…" on its own
- **THEN** the cut line's width less the mark's is more than a pixel past the width of the first line the paragraph
  wraps to

#### Scenario: A hard break

- **WHEN** "short\nthe second paragraph" is measured and rasterized by DirectWrite in a 160 box cut to one line
- **THEN** the line reports no cut, measures as "short" alone, and draws the same pixels as "short" alone

### Requirement: On CoreText a cut line stops at its paragraph's end

CoreText SHALL rebuild the last shown line of a cut block to the end of its own paragraph, never past a hard break, so
the paragraph after it is neither measured into the line nor drawn on it. A line that ends its paragraph SHALL NOT be
cut: it is drawn as the layout gave it, with no mark, as on DirectWrite, Android and the web.

#### Scenario: A hard break

- **WHEN** "short\nthe second paragraph" is measured and rasterized by CoreText in a 160 box cut to one line
- **THEN** the one line is not marked as cut, measures as "short" alone, and draws the same pixels as "short" alone

#### Scenario: A line cut inside its paragraph

- **WHEN** a paragraph longer than the box, followed by a hard break and another paragraph, is cut to one line
- **THEN** the line is marked as cut, and measures and draws as the same paragraph cut with nothing after it

### Requirement: A text of a stated number of lines draws their ink whole

A text whose lines fit the number it states SHALL draw the ink of its first and its last line as the same text with no limit does,
on every target, where the style's line is tighter than the font. A text cut at its last line SHALL end in its ellipsis, SHALL draw
nothing of the line after it, and its box SHALL be as tall as the lines it states. On the web a text of several lines is cut past
its box by half its line less 0.475 of its size, from 0 to 0.15 of it, written worked out; where the browser has no such margin the
cut stands at the box.

#### Scenario: A tight heading of two lines

- **WHEN** a text of 56 on a line of 59.4 whose second line is "gjpq" states 2 lines, or 8
- **THEN** in Chromium and Firefox its tails are drawn as with no limit, to a pixel, and its box is as tall as its two lines

#### Scenario: One line

- **WHEN** the same style draws "Égjpq" in one line
- **THEN** every row of its ink is drawn

#### Scenario: A text cut at its last line

- **WHEN** three lines of a text that states 2 are drawn on a line of 1 to 1.4 of its size, the third of capitals
- **THEN** no ink stands under the second line's

#### Scenario: A text that inherits its type

- **WHEN** a text of 2 lines at most stands in a box whose states change the type it hands down, and names no type of its own
- **THEN** on the web it says itself how far past its box it is cut, for the type the box is in at rest, since no role's class is on it

### Requirement: A measured line says which stretch of the text it holds

Every `MeasuredLine` of every `ITextMeasurer` SHALL carry the stretch of the text it holds, as two indexes in it. A line break
SHALL be on neither of the two lines it parts, a carriage return and a line feed counted as one. The spaces a wrap falls on SHALL
belong to the line they end. An empty text SHALL be one empty line, and a text that ends in a break SHALL have an empty line
after it. A line that the most lines asked for cut SHALL hold the rest of its paragraph.

#### Scenario: Two kinds of break

- **WHEN** a text holds "one", a line feed, "two", a carriage return and a line feed, and "three"
- **THEN** its three lines hold "one", "two" and "three"

#### Scenario: A text that wraps

- **WHEN** a paragraph wraps on three lines
- **THEN** each line starts where the one before it ends, and the three hold the whole paragraph
