## ADDED Requirements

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
