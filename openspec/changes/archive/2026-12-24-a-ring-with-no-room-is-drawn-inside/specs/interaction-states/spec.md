## ADDED Requirements

### Requirement: A control with no room around it is ringed inside

A focused control that what clips it, a box, a scroll view or the window, cuts on two opposite sides SHALL have its focus
ring drawn inside, on the web and on Photon: the focus colour on the edge of what the clips leave of it, then Surface,
over what the control holds, with the rounder of the control's corner and the clip's. In a browser a list that scrolls
what it holds SHALL have the focus colour's line alone, and a box whose own styles say how its focus looks SHALL keep what
they say. A side is cut when less than the ring's 4dp, less the half unit that layout rounds, stands between the control and
the clip. On an axis its content scrolls, a scroll view SHALL cut nothing, and neither SHALL what clips the scroll view.
The ring SHALL be under a pinned header the control is scrolled beneath, and SHALL make nothing around the control scroll.
Every other control SHALL keep its ring outside. A pictured focus and a run of
text that links SHALL keep it outside.

#### Scenario: A picture that fills a card opens a page

- **WHEN** a `Pressable` or a `Link` that holds an image fills a box that clips with a corner of 16, and Tab reaches it
- **THEN** the whole ring is seen, over the image, inside the control and with that corner

#### Scenario: A row of a list

- **WHEN** a row goes from one side of a scrolling list to the other, and Tab reaches it
- **THEN** its ring is inside the row, whole, wherever the list stands

#### Scenario: A row with a tooltip, half under a pinned header

- **WHEN** a row that holds a tooltip has the focus and the list scrolls it half under its pinned header
- **THEN** the header covers the part of the ring that is under it

#### Scenario: An item that clips itself and has a border

- **WHEN** an item sorted by the keyboard is a box that clips, with a border of 2, as wide as the window
- **THEN** both lines of its ring are seen, inside the border

#### Scenario: A list that fills the window

- **WHEN** a list that scrolls fills the window or a card, and a row of it from one side to the other is half scrolled out
- **THEN** the row's ring is the one it had in view, inside, around the whole row

#### Scenario: A menu that opens in the control

- **WHEN** a tree from one side of the window to the other has the focus, and one of its rows opens a menu
- **THEN** the menu is over what the page draws below the tree, and a press outside closes it

#### Scenario: A table in a card

- **WHEN** a table fills a card that clips with a corner of 16, and Tab reaches the table
- **THEN** the whole ring is seen, inside the card and with that corner

#### Scenario: A control in an open panel

- **WHEN** a panel opens from a control in a card that clips, and Tab, or the panel as it opens, puts the focus on a control in it
  that is as wide as the card
- **THEN** its ring is outside it, since nothing around the panel's anchor cuts a panel, and it is inside only where the panel's own
  box, cut to the room the window has, leaves it none

#### Scenario: A button in the corner of a card

- **WHEN** a button stands at the top left of a card that clips and leaves room at its right and below
- **THEN** its ring is outside it, on the sides the card leaves

#### Scenario: A control with room

- **WHEN** a control has 4dp or more on each side
- **THEN** its ring is the one it had, outside it

### Requirement: A focus ring is around the control that has the focus

The focus ring SHALL be drawn around the control that has the focus, around all of it: a row is rung whole, on the web and
on Photon, whatever its first part is and whatever else it holds, with the corners of the box, the row or the image that
fills it. No other control's box SHALL take it. A control moved by a transform SHALL have it where the control is drawn. A
code surface and a sheet surface SHALL draw none, since the caret and the active cell say where the focus is.

#### Scenario: A pressable around a text

- **WHEN** a `Pressable` around a text stands above a card, and Tab reaches it
- **THEN** the ring is around the text, on the web and on Photon, and the card has none

#### Scenario: A row that holds a button

- **WHEN** Tab reaches a `Pressable` around a row of a text and a button
- **THEN** the ring is around the row, on the web and on Photon, and not around the button

#### Scenario: A picture that follows the theme's mode

- **WHEN** Tab reaches a `Pressable` around an image that has a dark source
- **THEN** the ring is around the image, in a browser too, where that image is in a wrapper that draws no box

#### Scenario: A row of tabs

- **WHEN** Tab reaches a row of tabs whose third tab is chosen
- **THEN** the ring is around the row, on the web and on Photon, and not around its first tab
