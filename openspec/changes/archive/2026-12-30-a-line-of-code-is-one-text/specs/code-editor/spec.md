# Code editor

## ADDED Requirements

### Requirement: A line of code is one text

A `CodeBlock`, a `CodeEditor` and each side of a `CodeDiff` SHALL draw a line of code as one text in one box, on the web and on
Photon. A stretch of the line in another colour than the code's ink SHALL be a run of that text that says only what differs
from the line, its colour, two neighbouring stretches of one colour SHALL be one run, and a space SHALL start none. What stands on cells of its own, wide
letters and a folded header's marker, SHALL stay where the grid puts it, between two texts of the line. A stretch that holds a
letter that reads right to left, or a mark that turns what follows it, SHALL be a text of its own, so that the line keeps the
order of its columns.

#### Scenario: Two strings in Hebrew

- **WHEN** a line calls a function with two strings in Hebrew
- **THEN** the first string stands left of the comma and the second right of it, as the caret counts their columns

#### Scenario: Words of one colour

- **WHEN** a line holds `return amount` indented by four spaces, with a keyword and a name
- **THEN** it is one text of two runs, `    return ` in the keyword's colour and `amount` in the code's ink

#### Scenario: A line of one colour

- **WHEN** a line is one comment
- **THEN** it is one text in the comment's colour, with no run inside it

#### Scenario: A selected word

- **WHEN** the theme gives selected text an ink of its own and a word of the line is selected
- **THEN** the word is a run in that ink, and the rest of the line keeps its colours

#### Scenario: The page a server writes

- **WHEN** a page with a code block is written on a server, where no text is measured
- **THEN** each line is one text in one box, and no line is cut with an ellipsis before the page hydrates

#### Scenario: A gutter line

- **WHEN** a line starts no region and its number takes no press
- **THEN** its number stands in one box of the gutter, at the same place as the numbers above and below it

### Requirement: The gutter holds every number whole, measured or not

The gutter of a `CodeBlock`, a `CodeEditor` and a `CodeDiff` SHALL be as wide as its longest number, a marker beside it and the
space before the code, on every target. Where no text is measured, in the page a server writes, it SHALL take the width its
longest number is laid out with, so that the numbers show and the code starts where it starts once the page has hydrated. There,
a wash as wide as the code SHALL cross the room the code has, and a mark that stands on columns SHALL not be drawn, since every
column would be the line's start.

#### Scenario: The page a server writes

- **WHEN** a page with an editor of 164 lines is written on a server and shown with no script
- **THEN** every line shows its number, and once hydrated at the same density the numbers and the code stand where they stood

#### Scenario: A marker on the last line

- **WHEN** the last of 164 lines has a problem, and so a marker
- **THEN** the marker and `164` both stand whole in the gutter, and the number ends where the others end

#### Scenario: A hint in the middle of a line, unmeasured

- **WHEN** a server writes a line with a hint under a name at column 13
- **THEN** no dots are drawn until the page is measured, and then they stand under the name
