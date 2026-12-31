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

### Requirement: Every measurer breaks a word wider than the room

A measurer a shell registers, the stand-in, and the layout of a text with runs over any of them SHALL break a word wider than
the room inside it. A word the platform's line breaker finds no place in, a run of letters with no hyphen, slash or emoji in
it, SHALL take as many lines in a plain text as in the same text as one run. The cut SHALL fall between two letters as a
reader sees them, a letter and the marks written after it being one, and a line SHALL hold at least one letter and every
letter that fits. A word that opens a text after spaces wider than leave it room SHALL start on the line under them, and on
the last line allowed SHALL be cut after them. In the layout of a text with runs and in the stand-in, a room of nothing SHALL
break no word, and a word measured again in the room its own width made SHALL stay whole. What breaking a word asks of a
measurer SHALL follow the word's length, since a text is laid out in every frame.

#### Scenario: A plain text and a rich one

- **WHEN** "Datenschutzerklärungsformularübersicht" is laid out in the body style in rooms of 160, 100 and 60, as a plain text
  and as one run, by every measurer the machine hosts
- **THEN** both take the same number of lines, more than one, and no line is wider than the room

#### Scenario: A word broken after others

- **WHEN** "see alphabetical of" is laid out in a room of five letters, with "alphabetical" as a run of its own
- **THEN** the lines are "see ", "alpha", "betic" and "al of"

#### Scenario: The last line allowed

- **WHEN** "alphabetical" is laid out in the same room in at most two lines
- **THEN** the lines are "alpha" and "beti…", and the second reports that it was cut

#### Scenario: After the spaces a text opens with

- **WHEN** "  alphabetical" is laid out in a room of five letters, in as many lines as it takes and in one
- **THEN** the lines are "  ", "alpha", "betic" and "al", and the one line is "  al…"

#### Scenario: A token of two thousand letters

- **WHEN** a word of 200 letters and one of 2,000, of letters of three widths, are laid out in a room of 120
- **THEN** each line holds as many letters as fit, and the measurer is asked for fewer than twelve times the word's letters

#### Scenario: Letters of several code points

- **WHEN** a word holding a family emoji and an accented letter written as two code points is broken in a room of four letters
- **THEN** neither is split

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

### Requirement: Every measurer charges a space its advance

Every measurer a shell registers SHALL charge a space its advance wherever it stands in a paragraph, a text that is only a
space and the end of a paragraph included, and the raster it draws SHALL be as wide as what it measured. The spaces a wrap
falls on SHALL take no room, and those a paragraph ends with SHALL take no more than the room its line leaves them.

#### Scenario: A lone space

- **WHEN** each measurer the machine hosts measures " ", "n n" and "nn" with no bound
- **THEN** the first is as wide as the difference of the other two

#### Scenario: A paragraph that ends in a space

- **WHEN** "n ", and "n " before a line break, are measured with no bound, in as many lines as they take and in one
- **THEN** each line that holds "n " is one space wider than "n"

#### Scenario: A text with runs and its plain twin

- **WHEN** "one house, two men and a son" is laid out as three runs and as one text
- **THEN** both are as wide

#### Scenario: What a caret stands after

- **WHEN** "n" and "n " are drawn
- **THEN** the second is wider by the space
