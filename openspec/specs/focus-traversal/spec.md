# focus-traversal Specification

## Purpose
How a component holds the focus as an object and moves it from code, and how one traversal, written once,
decides where Tab, Shift+Tab and a request land on the web and on Photon.

## Requirements

### Requirement: A component holds a focus node and moves the focus with it

A `FocusNode` held by a component and handed to a `Focus` around any child SHALL stand for that child's
focus on the web and on Photon: `RequestFocus()` SHALL give the keyboard to the child's first traversable
stop, `Unfocus()` SHALL take it away when the node has it, and SHALL cancel the node's own `RequestFocus()` that
has not landed yet, `HasPrimaryFocus` SHALL be true while a stop the node owns holds the keyboard, and `HasFocus`
while any stop under the `Focus` does. A stop is owned by the innermost `Focus` above it.

#### Scenario: A button asked for the keyboard from code

- **WHEN** a page holds two buttons, the second wrapped in `Focus` with a held node, and a handler calls
  `RequestFocus()` on that node
- **THEN** after the next write the second button has the keyboard, on the web as on Photon, and the node
  answers `HasFocus` and `HasPrimaryFocus` true

#### Scenario: Unfocus

- **WHEN** the node that has the keyboard calls `Unfocus()`
- **THEN** no control has the keyboard, and the node answers `HasFocus` false

#### Scenario: Unfocus before the request lands

- **WHEN** a handler calls `RequestFocus()` on a node, then `Unfocus()` on the same node, before any write
- **THEN** the keyboard stays where it was, as Flutter's `unfocus` clears a node marked for focus

#### Scenario: A group around a field and a button

- **WHEN** a `Focus` with a held node wraps a column holding a field and a button, and the button has the
  keyboard
- **THEN** the node answers `HasFocus` true and `HasPrimaryFocus` true, and `RequestFocus()` from elsewhere
  lands on the field, the first of its own stops

### Requirement: A request is applied after the write that follows it

A `RequestFocus()` SHALL take effect after the next write of the tree, so a control the same state change
removes is gone before the keyboard moves. A request made on a node that no `Focus` has shown yet SHALL be
honoured when one first shows it. Of two requests made before one write, the later SHALL win. A request SHALL NOT
scroll, as Flutter's `requestFocus` scrolls nothing: its stop takes the keyboard where it is, and only a stop that
shows a caret (a text field, a code surface, a sheet) brings it into view, as it does whenever it takes the
keyboard. A walk (Tab, Shift+Tab, `NextFocus`,
`PreviousFocus`) SHALL bring the stop it reaches into view.

#### Scenario: A rename field closes and the tree takes the keyboard

- **WHEN** a field inside a tree has the keyboard, and one handler removes the field and calls
  `RequestFocus()` on the node the tree's `Focus` holds
- **THEN** after the write the tree's one stop has the keyboard and the field's focus-lost callback ran
  before it, on the web as on Photon

#### Scenario: A request before the first build

- **WHEN** a component calls `RequestFocus()` on a node in its constructor, and its first build wraps a
  button in `Focus` with that node
- **THEN** the button has the keyboard after the first write

#### Scenario: Two requests

- **WHEN** a handler calls `RequestFocus()` on node A, then on node B, before any write
- **THEN** B's stop has the keyboard, and A never had it

#### Scenario: A request below the fold

- **WHEN** a scrolling page holds a button below what is shown, wrapped in `Focus` with a held node, and a handler
  calls `RequestFocus()` on that node
- **THEN** the button has the keyboard and the page has not scrolled, on the web as on Photon, and a Tab that
  reaches the same button brings it into view

#### Scenario: A code editor asked for below the fold

- **WHEN** a node around a code editor far down a scroll view is asked for the keyboard
- **THEN** the editor has the keyboard and is brought into view, on the web as on Photon, as a text field is

### Requirement: One traversal decides Tab, Shift+Tab, NextFocus and PreviousFocus

Tab, Shift+Tab, `NextFocus()` and `PreviousFocus()` SHALL move the keyboard by one rule on both targets: the
traversable stops of the innermost focus scope around the focused stop, in each target's tree order (Photon's
paint order, the web's document order), entering at the first stop going forward and at the last going back
when no stop of the scope has the keyboard. Past a scope's last stop (or before its first) its edge behaviour
SHALL decide: `ClosedLoop` wraps inside it, `Stop` leaves the keyboard where it is, `ParentScope` goes on in
the enclosing scope from the scope's place. At the outermost scope Photon SHALL wrap, and the web SHALL let
the browser take the keyboard out of the page. On the web, a Tab with nothing focused and no modal layer up SHALL
go from the browser's own starting point, in document order, never landing on a stop the walk skips. A Tab a focused control consumed (a code editor's indent)
SHALL NOT move the keyboard. On the web, content the manager does not own (an `HtmlElement`'s native
focusables, an `iframe`, a native form control) SHALL stay reachable by Tab in the browser's order.

#### Scenario: NextFocus and Tab agree

- **WHEN** a page holds buttons A, B and C, A has the keyboard, and a handler calls `NextFocus()` on A's node
- **THEN** B has the keyboard, the stop a Tab from A reaches, on the web as on Photon

#### Scenario: The first Tab on the web goes from where the person is

- **WHEN** nothing has the keyboard and no modal layer is up, a person clicks a paragraph in the middle of a page
  whose next control after it skips traversal, and presses Tab
- **THEN** the control the walk would land on after that paragraph has the keyboard: not the page's first control,
  and not the skipped one

#### Scenario: A walk asked before the one before it lands

- **WHEN** a page holds buttons A, B, C and D, A has the keyboard, and `NextFocus()` is called three times before
  the write that follows the first (three arrows pressed faster than the page draws)
- **THEN** D has the keyboard, where three Tabs from A land: each walk goes on from where the one before it lands,
  as Flutter's does, whose `primaryFocus` already holds the requested node by the next key; and the same backwards
  for `PreviousFocus()`

#### Scenario: A closed-loop scope

- **WHEN** a `FocusScope` (by default `ClosedLoop`) holds buttons B and C between buttons A and D, and Tab is
  pressed from C
- **THEN** B has the keyboard, and D is not reached

#### Scenario: A parent-scope edge

- **WHEN** the same scope says `ParentScope`, and Tab is pressed from C
- **THEN** D has the keyboard, and Shift+Tab from B gives it to A

#### Scenario: A stop edge

- **WHEN** the same scope says `Stop`, and Tab is pressed from C
- **THEN** C keeps the keyboard

#### Scenario: The page's last control

- **WHEN** no scope is declared and Tab is pressed from the page's last control
- **THEN** on Photon the page's first control has the keyboard, and on the web the browser's own Tab takes
  the keyboard out of the page

#### Scenario: Content the manager does not own

- **WHEN** a web page holds a button A, then an `HtmlElement` whose raw markup holds an `input` and a link,
  then an `iframe`, then a native `select`, then a button B, and Tab is pressed from A repeatedly
- **THEN** the keyboard reaches the `input`, the link, the `iframe`'s content, the `select` and B in that
  order, the order the browser's own Tab takes over the same page

#### Scenario: A node that skips traversal

- **WHEN** B is wrapped in `Focus` with `skipTraversal: true`, and Tab is pressed from A
- **THEN** C has the keyboard, and `RequestFocus()` on B's node still gives B the keyboard

#### Scenario: A node that may not take the keyboard

- **WHEN** B is wrapped in `Focus` with `canRequestFocus: false`
- **THEN** Tab from A gives C the keyboard, and `RequestFocus()` on B's node moves nothing

### Requirement: A Focus around no control makes its child a stop

A `Focus` whose child holds no control SHALL make the child a stop of its own on both targets, which Tab
reaches in its tree order and a `FocusScoped` shortcut inside it answers for. A node that may not take the
keyboard SHALL make no stop the browser could focus: no press SHALL give it the keyboard.

#### Scenario: A focusable panel

- **WHEN** a `Focus` wraps a box holding only text and a `FocusScoped` shortcut for Delete, and Tab reaches it
- **THEN** the box has the keyboard with its focus ring, and Delete calls the shortcut's handler

### Requirement: A focus node tells when its focus changes

Every node whose `HasFocus` or `HasPrimaryFocus` changed SHALL raise `Changed`, and the `onFocusChange` of
its `Focus` or `FocusScope` SHALL be called with `HasFocus`, outermost node first, whatever moved the
keyboard: Tab, a press, a request, the browser, or the focused control leaving the tree. A handler added or
removed while `Changed` is being raised SHALL take effect from the next change, as .NET's events do.

#### Scenario: A press

- **WHEN** a `Focus` with `onFocusChange` wraps a button, and the button is pressed with a pointer
- **THEN** `onFocusChange(true)` is called once, on the web as on Photon

#### Scenario: The focused control leaves

- **WHEN** the button that has the keyboard is no longer built
- **THEN** its node raises `Changed` and answers `HasFocus` false

#### Scenario: A handler that removes itself

- **WHEN** a node's `Changed` has handlers H1 and H2, H1 removes H2 and adds H3, and the focus changes twice
- **THEN** the first change calls H1 and H2, and the second calls H1 and H3, as .NET 10 answers for a C# event

#### Scenario: A handler added twice

- **WHEN** one handler is added to `Changed` twice, the focus changes, the handler is removed once, and the focus
  changes again
- **THEN** the handler is called twice on the first change and once on the second, as .NET 10 answers

### Requirement: Autofocus asks once per position

A `Focus` or `FocusScope` with `autofocus: true` SHALL ask for the keyboard once, when its position is first
built, and SHALL NOT take it when a stop inside its nearest scope already has it. Of several positions first built
together, the first in the tree's order SHALL take it, as Flutter's first `autofocus` added to the tree and the
browser's own `autofocus` do.

#### Scenario: A search field's panel opens

- **WHEN** a panel is built with a `Focus(autofocus: true)` around its first button, and is built again
- **THEN** the button has the keyboard after the first write, and a Tab away from it is not undone by the
  second build

#### Scenario: Two fields ask for the keyboard

- **WHEN** a form is first built with two fields, each wrapped in a `Focus(autofocus: true)`
- **THEN** the first field has the keyboard after the first write

### Requirement: A page downloads the focus walk only where it needs it

The web runtime's core SHALL NOT carry the focus walk: its driver, the `FocusManager` it runs and their records. A
page that builds a `Focus` or a `FocusScope` SHALL reach them through its node's module, so the document preloads them
with the page's graph. The first modal layer a page opens SHALL ask for them, whatever wrote its marker, and until they
have arrived the layer SHALL keep the focus inside itself. A page that builds neither and opens no modal layer SHALL NOT
download them, and its Tab SHALL be the browser's.

#### Scenario: A page with no Focus

- **WHEN** a page that builds no `Focus` or `FocusScope` is loaded
- **THEN** it has fetched no module of the focus walk, and Tab walks its controls in the browser's order

#### Scenario: Its first dialog opens

- **WHEN** that page opens a modal dialog
- **THEN** the walk's driver is fetched, and once it has arrived Tab and Shift+Tab cycle inside the dialog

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
