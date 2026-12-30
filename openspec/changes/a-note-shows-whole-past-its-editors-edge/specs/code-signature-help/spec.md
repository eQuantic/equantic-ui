## MODIFIED Requirements

### Requirement: The arrows walk the overloads

With more than one signature, ↑ and ↓ SHALL show the previous and the next signature, round from the last
to the first, while no completion list of more than one entry shows and no hover card hides the panel, as
VS Code's keybindings have it, and ⌥↑ and ⌥↓ (Alt+↑, Alt+↓) SHALL do so beside a list too; with one,
under a card, or while the panel is not drawn, ↑ and ↓ SHALL move the caret and ⌥↑ and ⌥↓ the lines
(`code-lines`). A later answer that
holds as many signatures SHALL keep the signature chosen.

#### Scenario: Three overloads

- **WHEN** the panel shows three signatures, the first active, and ↓ is pressed twice and then ↑ three
  times
- **THEN** the active signature is the second, the third, the second, the first and the third

#### Scenario: Beside a list

- **WHEN** the panel shows three signatures, a word typed opens the completion list, and ⌥↓ is pressed
- **THEN** the second signature shows and the list keeps its selection

#### Scenario: Beside a list of one entry

- **WHEN** the panel shows three signatures, a word typed opens a list of one entry, and ↓ is pressed
- **THEN** the second signature shows and the list stays open

#### Scenario: A card over the panel

- **WHEN** the panel shows three signatures, ⌘K ⌘I shows a card, which hides it, and ↑ is pressed
- **THEN** the caret moves up a line, and no other signature was chosen

#### Scenario: A panel with no room

- **WHEN** a call with three signatures is written in a window too short for its panel on either side of the
  line, and ↓ is pressed
- **THEN** no panel shows, and the caret moves down a line

### Requirement: The panel stands over the caret

The editor SHALL draw the panel as a note of its code surface: above the caret's line, its left edge at
the caret, and below the line when the window has no room above (`code-editor`). It SHALL be drawn whole or
not at all: with a completion list showing it SHALL stand on the other side of the line, and SHALL not be
drawn when that side has no room, nor, with no list, when neither has. A hover card showing SHALL hide it. It SHALL show the active signature's label in the code face with the
active parameter's span in the accent colour and, with overloads, which one shows of how many; then the
active parameter's label and documentation; then the signature's documentation. It SHALL be a polite live
region on both targets.

#### Scenario: A call on a line in the middle of the view

- **WHEN** the panel shows for a call on the eleventh line of a view twenty lines tall
- **THEN** the panel's bottom is the top of that line and its left edge is the caret's

#### Scenario: The completion list below the line

- **WHEN** the panel shows and a word typed opens the completion list below the line
- **THEN** both show, the panel above the line and the list below it

#### Scenario: An editor of one line

- **WHEN** a call is written in an editor of one line at its default height, in the middle of a page
- **THEN** the panel stands whole above the line, over the page, and ↑ and ↓ walk its signatures
