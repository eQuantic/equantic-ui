## ADDED Requirements

### Requirement: A node moves the focus by direction

`FocusNode.FocusInDirection(TraversalDirection)` SHALL move the keyboard, after the next write, to the nearest
traversable stop in that direction from the stop that has it, among the stops of its innermost scope (the modal
scope's when the focus is outside it), decided by the one `FocusManager` from the boxes the stops are drawn in, on the
web and on Photon alike. A candidate's centre SHALL lie past the focused stop's edge in that direction. A candidate
that overlaps the focused stop's band (its column going up or down, its row going left or right) SHALL win over any
that does not, the nearest by the centres' distance along the direction first, then across it; with none in the band,
the one whose nearer edge is closest across the direction SHALL win, then the nearest along it. Equal distances SHALL
keep the frame's order. A stop drawn in no box, a control the page hides, SHALL be no candidate and no entry. With no
stop focused, the first traversable stop that way SHALL take the keyboard: the topmost
going down, the bottom-most going up, the leftmost going right, the rightmost going left. The call SHALL answer whether
the keyboard has somewhere to go.

#### Scenario: Down from a keypad's 7 lands on the wide 0 under it

- **WHEN** a keypad lays out 1 to 9 in three rows and a 0 as wide as the rows under them, the 7 has the keyboard, and
  a handler calls `FocusInDirection(TraversalDirection.Down)` on its node
- **THEN** after the next write the 0 has the keyboard, on the web as on Photon, and the call answered true

#### Scenario: The band wins over a nearer stop beside it

- **WHEN** a stop below the focused one overlaps its column and another, nearer along the axis, lies wholly to its side
- **THEN** Down lands on the one in the column

#### Scenario: Nothing in the band

- **WHEN** no stop below the focused one overlaps its column
- **THEN** Down lands on the stop whose nearer edge is closest to the focused stop's centre across the axis

#### Scenario: Entering with nothing focused

- **WHEN** no stop has the keyboard and a node asks to move Down
- **THEN** the topmost traversable stop takes it

#### Scenario: A hidden control is nowhere a direction leads

- **WHEN** a page holds a button its stylesheet hides, which answers an empty box at the window's corner, and visible
  controls, and a node asks to move Down with nothing focused
- **THEN** the topmost visible control takes the keyboard

### Requirement: A scope says what a move by direction does at its edge

`FocusScopeNode.DirectionalTraversalEdgeBehavior` SHALL decide a move by direction that finds no stop in its scope:
`Stop`, the default, SHALL move nothing and `FocusInDirection` SHALL answer false; `ClosedLoop` SHALL land on the
farthest stop the other way, in the band first; `ParentScope` SHALL search the stops of the enclosing scope, and when
it finds none, that scope's own edge SHALL decide, the page's edge being `Stop`. A modal scope SHALL keep the move
inside it: `ParentScope` on it SHALL behave as `ClosedLoop`. The `FocusScope` node SHALL write
`directionalTraversalEdgeBehavior` onto its scope at every build when given.

#### Scenario: A stop edge

- **WHEN** the last stop of a column has the keyboard and its scope keeps the default edge
- **THEN** Down moves nothing and answers false

#### Scenario: A closed loop wraps to the farthest stop the other way

- **WHEN** the last stop of a column has the keyboard and its scope's directional edge is `ClosedLoop`
- **THEN** Down lands on the topmost stop of that column

#### Scenario: A parent-scope edge goes on in the page

- **WHEN** the last stop of a scope whose directional edge is `ParentScope` has the keyboard and a stop of the page
  lies below it
- **THEN** Down lands on that stop

### Requirement: A move undone takes the same path back

The manager SHALL keep the stops that moves by direction left, each with its direction: a move in the opposite
direction on the same axis SHALL land on the last of them and remove it, and a move on the other axis SHALL clear them.
The history SHALL end as soon as anything else moves the keyboard, and SHALL NOT come back when the keyboard returns to
where the last move by direction put it; a move past a scope's edge SHALL clear it. A stop it names that the frame no
longer holds, that may no longer take the keyboard, or that is drawn on the other side now SHALL clear it.

#### Scenario: Down then Up returns to where Down started

- **WHEN** the 7 of the keypad has the keyboard, Down lands on the 0, and Up is asked
- **THEN** the 7 has the keyboard again, where the search alone would have chosen the 8

#### Scenario: A press between the moves

- **WHEN** Down moved the keyboard from the 7 to the 0, a press then gives it to the 9, and Up is asked
- **THEN** the 6 above the 9 has the keyboard, never the 7

#### Scenario: A list that sorted between the moves

- **WHEN** Down moved the keyboard from a card to the one under it, the list then draws the first card below, and Up is
  asked
- **THEN** the keyboard goes to the card drawn above, never down to the first one

### Requirement: The web measures the stops only for a move by direction

The web realizer SHALL read a stop's box only while the manager decides a move by direction. Tab, Shift+Tab and a
report of where the focus is SHALL read none. A code surface and a sheet SHALL be measured by the surface's box, as on
Photon, never by the element at the caret that takes their keystrokes.

#### Scenario: An editor under a button

- **WHEN** a button stands over a wide code editor whose caret is far along its line, and Down is asked from the button
- **THEN** the editor takes the keyboard, on the web as on Photon

#### Scenario: Tab reads no box

- **WHEN** a page with a `Focus` is walked with Tab
- **THEN** no element's box is read

#### Scenario: An arrow reads the boxes of its scope

- **WHEN** a page holds a scope of four stops and a button outside it, and a handler calls `FocusInDirection` on a
  node inside the scope
- **THEN** the boxes read are those of the four stops, and the button's is not
