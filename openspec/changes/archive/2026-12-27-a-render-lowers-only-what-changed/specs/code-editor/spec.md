# Code editor

## ADDED Requirements

### Requirement: A row of code is drawn when what it says changes

A block of code SHALL draw a line's row again only when its text, its colours, what is drawn over them, its fold or the
settings of the block changed since it was drawn, and the number beside it only when the number, its mark, the caret's line,
its fold, the handlers it answers with or those settings did. A line coloured again SHALL be drawn in its new colours,
whichever line was edited.

#### Scenario: A key

- **WHEN** a character is typed in one line of an editor, on every target
- **THEN** that line's row is drawn, and no other row and no number

#### Scenario: The caret moves to another line

- **WHEN** the caret goes from one line to another
- **THEN** the numbers of the two lines are drawn, and no row

#### Scenario: A comment opens over the lines below

- **WHEN** `/*` is typed above lines of code
- **THEN** the lines below are drawn in the comment's colour

#### Scenario: An app hands the gutter another handler

- **WHEN** an app builds its editor with another `OnGutterPressed`
- **THEN** a press on a number runs the new one
