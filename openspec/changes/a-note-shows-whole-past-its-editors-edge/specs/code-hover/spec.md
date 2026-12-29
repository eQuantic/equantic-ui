## MODIFIED Requirements

### Requirement: The card stands above what it explains

The card SHALL stand above the first line of the range it explains, its left edge at the range's
start, and below the line when the window has no room above it (`code-editor`). One taller than both sides
SHALL stand on the larger, cut at the window's edge. Its right edge SHALL stay inside the window, and its
left edge inside the editor's view when the code is scrolled sideways, including a slide made after the
card showed (a caret revealed, a wheel). It SHALL be as wide as its longest line, up to 80 columns and the
window, and wrap what is longer, and its bottom SHALL be the top of the line it stands above: it is
measured in the heights its faces lay out at.

#### Scenario: A word on the first visible line

- **WHEN** a card shows for a word on the first line of an editor at the window's top
- **THEN** the card's top is the bottom of that line

#### Scenario: A word on the first line of an editor down the page

- **WHEN** a card shows for a word on the first line of an editor with 200 of the page above it
- **THEN** the card's bottom is the top of that line, and the card stands whole over the page

#### Scenario: A word in the middle of the view

- **WHEN** a card shows for a word on the eleventh line of a view twenty lines tall
- **THEN** the card's bottom is the top of that line, and its left edge is the word's

#### Scenario: A message longer than the view is wide

- **WHEN** a card holds a message longer than a narrow window is wide
- **THEN** the message wraps inside the card on both targets

#### Scenario: F8 past the right edge

- **WHEN** F8 goes to a problem past the view's right edge, and the code slides to the caret
- **THEN** the card's left edge is inside the editor's view, and its right edge inside the window
