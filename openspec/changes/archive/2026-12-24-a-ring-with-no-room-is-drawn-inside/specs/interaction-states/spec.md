## ADDED Requirements

### Requirement: A control with no room around it is ringed inside

A focused control that what clips it, a box, a scroll view or the window, cuts on two opposite sides SHALL have its focus
ring drawn inside, on the web and on Photon: the focus colour on the edge of what the clips leave of it, then Surface,
over what the control holds, with the rounder of the control's corner and the clip's. In a browser a list that scrolls
what it holds SHALL have the focus colour's line alone, and a box whose own styles say how its focus looks SHALL keep what
they say. A side is cut when less than the ring's 4dp stands between the control and the clip. A scroll view SHALL cut
nothing on an axis its content scrolls. Every other control SHALL keep its ring outside. A pictured focus and a run of
text that links SHALL keep it outside.

#### Scenario: A picture that fills a card opens a page

- **WHEN** a `Pressable` or a `Link` that holds an image fills a box that clips with a corner of 16, and Tab reaches it
- **THEN** the whole ring is seen, over the image, inside the control and with that corner

#### Scenario: A row of a list

- **WHEN** a row goes from one side of a scrolling list to the other, and Tab reaches it
- **THEN** its ring is inside the row, whole, wherever the list stands

#### Scenario: A table in a card

- **WHEN** a table fills a card that clips with a corner of 16, and Tab reaches the table
- **THEN** the whole ring is seen, inside the card and with that corner

#### Scenario: A button in the corner of a card

- **WHEN** a button stands at the top left of a card that clips and leaves room at its right and below
- **THEN** its ring is outside it, on the sides the card leaves

#### Scenario: A control with room

- **WHEN** a control has 4dp or more on each side
- **THEN** its ring is the one it had, outside it

### Requirement: A focus ring is around the control that has the focus

The focus ring SHALL be drawn around the control that has the focus: for a `Pressable` its first box, or what it holds
when it holds no box, with an image's own corners, and for anything else that is a stop the whole of it. No other
control's box SHALL take it. A code surface and a sheet surface SHALL draw none, since the caret and the active cell say
where the focus is.

#### Scenario: A pressable around a text

- **WHEN** a `Pressable` around a text stands above a card, and Tab reaches it
- **THEN** the ring is around the text, on the web and on Photon, and the card has none

#### Scenario: A row of tabs

- **WHEN** Tab reaches a row of tabs whose third tab is chosen
- **THEN** the ring is around the row, on the web and on Photon, and not around its first tab
