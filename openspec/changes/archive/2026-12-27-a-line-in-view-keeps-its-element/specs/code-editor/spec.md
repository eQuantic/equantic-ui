## ADDED Requirements

### Requirement: A line that stays in view keeps what is drawn for it

On the web, a scroll of a `CodeEditor` that scrolls its code SHALL make the elements of the lines that come into the lines it builds,
and SHALL leave the elements of every line that stays in them as they are, in the code and in the gutter, whether or not a mark, a
caret or a selection is among them.

#### Scenario: A notch of the wheel

- **WHEN** an editor of 2,000 lines, scrolled to line 500, is scrolled by three lines more
- **THEN** the lines still in view and their numbers are the elements they were, and the lines that came into view are the only
  ones written

#### Scenario: The caret's line leaves the view

- **WHEN** a person scrolls until the line of the caret is not among the lines built, and then back
- **THEN** the lines in view through both are the elements they were
