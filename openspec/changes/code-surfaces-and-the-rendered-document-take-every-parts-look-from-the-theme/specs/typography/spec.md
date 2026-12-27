## ADDED Requirements

### Requirement: A text states the line under or through it

A `TypeStyle` SHALL state a `TextDecoration` (`None`, `Underline` or `LineThrough`), a box SHALL state one for the
texts inside it that name none (`ContentStyle.Decoration`), and a run of a text SHALL state its own. Every realizer
SHALL draw the line in the text's ink, on every line the text or the run takes, and SHALL leave the words as
written in what a copy takes and in what assistive technology is handed.

#### Scenario: A link in a sentence

- **WHEN** a paragraph holds a run with `Decoration = TextDecoration.Underline` that wraps onto a second line
- **THEN** both pieces of the run have a line under them, on the web and on Photon, and the words beside it have
  none

### Requirement: A run of a text states the fill behind it

A `TextRun` SHALL state a fill behind it, the fill's corner radius and an inset. The inset's start and end SHALL
take room along the line, at the run's two ends; its top and bottom SHALL be painted and SHALL change no line's
height. A run that wraps SHALL be one box cut where the line breaks, with its corners and its inset at its two
ends. Every realizer SHALL draw it.

#### Scenario: Inline code

- **WHEN** a run of 13.6 in a paragraph of 16 states a fill, a radius of 6 and an inset of 5.44 at its start and
  end and 2.72 above and below
- **THEN** the run stands on a rounded rectangle 5.44 wider than its glyphs on each side, the word after it starts
  5.44 past its last glyph, and the paragraph's lines are as far apart as without it, on both targets

#### Scenario: A run that wraps

- **WHEN** that run breaks across two lines
- **THEN** the first piece has its round corners and its inset at its start alone, and the second at its end alone
