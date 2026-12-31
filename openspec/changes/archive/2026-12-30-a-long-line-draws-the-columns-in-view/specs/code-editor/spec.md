# Code editor

## MODIFIED Requirements

### Requirement: A line wider than the view is drawn whole and scrolls sideways

A `CodeEditor`, a `CodeBlock` and each side of a `CodeDiff` SHALL draw every run of a line wider than their view whole,
never cut with an ellipsis, and SHALL scroll sideways as far as the line's last character, on the web and on Photon. A
folded header's marker SHALL count as part of its line. Of a line longer than 512 characters on
more than 512 cells an editor and a comparison MAY draw only the columns in view and near it, and a block by itself SHALL draw
all of it.

#### Scenario: A line of several runs

- **WHEN** an editor 700 wide holds a line of a hundred characters whose tokens are drawn in several colours
- **THEN** each of its runs is drawn whole, and the code scrolls until the line's last character is in the view

#### Scenario: A line of one run

- **WHEN** the line is one comment, drawn as one run
- **THEN** it is drawn whole, and the code scrolls until its last character is in the view

#### Scenario: A folded header that is the widest line

- **WHEN** the widest line is a folded region's header, with its marker after its text
- **THEN** the text and the marker are drawn whole, and the code scrolls to the marker's end

## ADDED Requirements

### Requirement: A long line draws the columns a view can show

A `CodeEditor` and each side of a `CodeDiff` SHALL build, of a line longer than 512 characters on more than 512 cells, a
number of runs that does not grow with the line, on every frame and in the page a server writes. Every column in view SHALL be drawn, each on the cell the
grid gives it, wherever the view is slid to, and the caret SHALL stand beside the character it is at. The view SHALL slide as
far as it would with the whole line drawn. A slide of ordinary code SHALL build nothing.

#### Scenario: A key in a minified file

- **WHEN** a character is typed in a line of 20,000 characters
- **THEN** as many runs are built as for a line of 2,000

#### Scenario: The end of the line

- **WHEN** the caret goes to the end of a line of 9,900 characters in a browser
- **THEN** the last run ends within a pixel of the caret

#### Scenario: A search in one long line

- **WHEN** a search matches a thousand words of one line
- **THEN** the matches in view are marked, and no box is made for the others

#### Scenario: The two sides of a comparison

- **WHEN** one side of a comparison of two long lines is slid across
- **THEN** that side draws the columns it slid to, and the other stays as it was
