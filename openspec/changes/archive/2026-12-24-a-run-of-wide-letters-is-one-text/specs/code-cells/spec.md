## ADDED Requirements

### Requirement: A run of wide letters is drawn as one text on its cells

`CodeBlock`, and what draws its lines with it, SHALL draw consecutive letters of two cells and one colour as one text, spaced so
that each stands on its cells, wherever that text measures what its cells take. Where it does not, each stretch of letters of
one advance SHALL be drawn that way, and a letter no such text holds SHALL be drawn in a box as wide as its own cells. In every
case what follows them on the line SHALL start where the engine puts its caret. Where the column has no measure, as on a server,
a wide element SHALL be drawn at its font's own width and SHALL be visible.

#### Scenario: A line in Chinese

- **WHEN** a line holds three hundred ideographs and then a digit
- **THEN** the line is drawn as ten texts and the digit's, and the digit starts where the caret before it stands

#### Scenario: Letters of two fonts

- **WHEN** a run of wide letters holds two of one advance, three of another and one of the first, as kanji and kana from two fonts
- **THEN** it is drawn as a text of two, a text of three and a letter in a box, and each letter stands on its own cells

#### Scenario: A target that spaces no letters

- **WHEN** a run of wide letters is drawn where a text's spacing has no effect
- **THEN** each letter is drawn in a box as wide as its own cells

#### Scenario: The page a server writes

- **WHEN** a server renders a block whose code holds a comment in Chinese
- **THEN** the comment is text of the page, in no box of its own, and shows before the page hydrates

#### Scenario: Punctuation and emoji

- **WHEN** a line holds an ideographic comma between two ideographs, and an emoji after them
- **THEN** the comma and the emoji each stand in a box as wide as their cells
