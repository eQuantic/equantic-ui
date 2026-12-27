## MODIFIED Requirements

### Requirement: The editor draws the list at the word it completes

While its completion shows a list, `CodeEditor` SHALL draw it one line below the word being
completed, in the code's own coordinate space, with its labels lined up with the word and its rows the
editor's line height. The room it has SHALL be the window's, past the editor's own edges (`code-editor`).
When a page of rows does not fit below the line inside the window and fits above it, the list SHALL be
drawn above the line; when neither side fits, on the larger side with as many rows as fit, never fewer
than one. The list's right edge SHALL stay inside the window, and its left edge inside the editor's view
when the code scrolls sideways. It SHALL show at most a page of rows, and the selected row SHALL stay
among them as the selection moves. ↑, ↓, PageUp, PageDown, Enter, Tab and Escape SHALL be the list's only
while it is drawn. An answer that arrives after the keystroke SHALL be drawn
without waiting for another key. The selected entry's documentation, drawn on the list's side away from
the line, SHALL take the room the rows leave on that side and no more, as many of its lines as fit or
none, and the rows SHALL NOT yield to it.

#### Scenario: A word typed near the top

- **WHEN** `Co` is typed, indented, on the second line of an editor 20 lines tall
- **THEN** the list's top is the bottom of the caret's line, and it stands as far left of the word as
  its labels stand inside it

#### Scenario: A word typed on the last visible line

- **WHEN** `Co` is typed on the last line of an editor that fills its window
- **THEN** the list's rows end at the top of the caret's line

#### Scenario: A short file in a tall pane

- **WHEN** `I` is typed on the second line of a two-line file in an editor that fills a pane 400 tall,
  with thirty entries to offer
- **THEN** a page of twelve rows shows under the line, and every one of them can be pressed

#### Scenario: A word near the right edge

- **WHEN** `Co` is typed where a list standing at the word would run past the window's right edge
- **THEN** the list's right edge is where an anchored panel's would be, its inset from the window's

#### Scenario: Code scrolled sideways

- **WHEN** a list is open on a short line and the code is scrolled 200 sideways
- **THEN** the list stands at the left edge of the editor's view

#### Scenario: Code scrolled back to its start

- **WHEN** a list is open far along a long line, and the code is scrolled sideways until the word is past the view's right
- **THEN** the list ends at the right edge of the editor's view, and stands over nothing beside the editor

#### Scenario: An answer after the key

- **WHEN** `Co` is typed and the provider answers only afterwards
- **THEN** the answer asks for a frame, and the list shows in it

#### Scenario: Walking past the page

- **WHEN** a list of 30 entries shows a page of 12 and ↓ is pressed 14 times
- **THEN** the fifteenth entry is selected and shown, the first is not shown, and PageDown steps by 12

#### Scenario: A documented row that just fits under its line

- **WHEN** `Col` is typed on the lowest line of an editor that fills its window, with room for one row under
  it, and `Column` has four lines of documentation
- **THEN** the row stands under the line, and none of its documentation shows

#### Scenario: A documented page above its line

- **WHEN** `I` is typed on the last visible line of an editor that fills a window 300 tall, with twelve
  entries that each have four lines of documentation
- **THEN** all twelve rows show above the line, and the documentation shows the lines that fit between
  them and the window's top, cut

#### Scenario: An editor of one line

- **WHEN** `Co` is typed in an editor of one line at its default height, with thirty entries to offer and
  500 of the window under it
- **THEN** a page of twelve rows shows under the line, whole, and every one of them can be pressed

#### Scenario: A line scrolled out of sight

- **WHEN** a list shows, the code is scrolled by the wheel until its line leaves the view, and ↓ is pressed
- **THEN** no list was drawn, and the caret moved down a line
