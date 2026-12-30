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
keyboard. A code surface and a sheet SHALL be brought into view where they type, the caret or the active cell, on
the web as on Photon, so one taller than its view does not show one of its ends while the caret is off screen. Bringing a stop into view
SHALL scroll every scroll view that holds it, the innermost first. A walk (Tab, Shift+Tab, `NextFocus`,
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

#### Scenario: A code editor taller than its view

- **WHEN** a code editor 1600 tall, whose caret is on a line halfway down, stands below the fold of a view 400 tall, and
  the keyboard is given to it by a request or by Tab
- **THEN** the caret's line is inside the view, on the web as on Photon

#### Scenario: A sheet taller than its view

- **WHEN** a sheet 1600 tall, whose active cell is halfway down, takes the keyboard the same way
- **THEN** the active cell is inside the view

#### Scenario: An editor that scrolls itself, in a page that scrolls

- **WHEN** a code editor in a view of its own, scrolled away from its caret, stands below the fold of a page that scrolls,
  and is asked for the keyboard
- **THEN** its view and the page's both show the caret's line

#### Scenario: A button in a strip below the fold

- **WHEN** a strip of buttons that scrolls across stands below the fold of a page that scrolls down, and Tab or Shift+Tab
  reaches a button the strip does not show
- **THEN** the strip and the page have both scrolled, and the button is on screen, on the web as on Photon

#### Scenario: A sheet scrolled away from its active cell

- **WHEN** a sheet that scrolls its own grid was scrolled thousands of points past its active cell, stands below the fold of
  a page that scrolls, and is asked for the keyboard
- **THEN** the page scrolls to the sheet, at the edge its active cell is past, and no further

#### Scenario: Two Tabs before one frame

- **WHEN** two buttons stand one after the other below the fold on Photon, and the Tabs that reach them are pressed before
  the next frame
- **THEN** the page has scrolled once to the second button, which is on screen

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
focusables, an `iframe`, a native form control) SHALL stay reachable by Tab in the browser's order, a box that
scrolls SHALL be a stop where the browser's own Tab makes it one, and Tab SHALL enter an `iframe` as the browser's
own does, whatever the walk skips before it.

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

#### Scenario: A box that scrolls, in Firefox

- **WHEN** a page in Firefox holds a button A, a `ScrollView` with more than it shows around a button B, and Tab is
  pressed from A twice
- **THEN** the `ScrollView` has the keyboard after the first, so the arrow keys scroll it, and B after the second

#### Scenario: A box that scrolls, in Chromium

- **WHEN** the same page is open in Chromium, and then one whose `ScrollView` holds only a control with
  `tabindex="-1"`
- **THEN** Tab from A gives B the keyboard on the first page, and the `ScrollView` on the second

#### Scenario: One box that scrolls inside another, in Chromium

- **WHEN** a `ScrollView` with more than it shows holds another with more than it shows and no control, and Tab enters
- **THEN** the inner one has the keyboard, and the outer one is no stop

#### Scenario: A frame past a control the walk skips

- **WHEN** a control that skips traversal stands between a button A and an `iframe`, a person has pressed the frame's
  second control, and Tab is pressed from A
- **THEN** the frame's first control has the keyboard, after the frame's page where the browser stops at it, and the
  control between them was never reached

#### Scenario: A frame a stylesheet hides

- **WHEN** an app's stylesheet hides the `iframe` between a button A and a button B, a control that skips traversal
  stands on each side of it, and Tab is pressed from A
- **THEN** B has the keyboard, and neither control was reached on the way

#### Scenario: A frame a stylesheet hides, last in a closed loop

- **WHEN** a `FocusScope` whose edge is `ClosedLoop` ends with a control that skips traversal and an `iframe` an app's
  stylesheet hides, and Tab is pressed from its last button
- **THEN** the scope's first control has the keyboard, and nothing past the scope was reached

#### Scenario: A skipped control alone in a box that scrolls, at the page's edge

- **WHEN** the page's last stop has the keyboard in Chromium, a `ScrollView` after it holds one button that skips
  traversal, and Tab is pressed
- **THEN** the keyboard leaves the page, and neither the button nor the `ScrollView` has it on the way

### Requirement: A Focus around no control makes its child a stop

A `Focus` whose child holds no control SHALL make the child a stop of its own on both targets, which Tab
reaches in its tree order and a `FocusScoped` shortcut inside it answers for. A disabled control SHALL count as a
control: a `Focus` around one SHALL be no stop, so Tab goes past it as it goes past the control. A node that may not
take the keyboard SHALL make no stop the browser could focus: no press SHALL give it the keyboard.

#### Scenario: A focusable panel

- **WHEN** a `Focus` wraps a box holding only text and a `FocusScoped` shortcut for Delete, and Tab reaches it
- **THEN** the box has the keyboard with its focus ring, and Delete calls the shortcut's handler

#### Scenario: A field disabled while a form is saved

- **WHEN** a `Focus` with `onFocusChange` wraps a disabled `TextInput` that stands between two buttons, and Tab is pressed
  on the first
- **THEN** the second button has the keyboard, on the web and on Photon, and a press on the field gives the keyboard to
  neither the field nor the `Focus`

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
built, and SHALL NOT take it from a stop inside its nearest scope that takes text: a text field, a code surface or a
sheet. It SHALL take it from any other control, which a press may have focused. Of several positions first built
together, the first in the tree's order SHALL take it, as Flutter's first `autofocus` added to the tree and the
browser's own `autofocus` do. Inside a modal layer that opens, the first such position that may take the focus SHALL be
the one the layer starts on, whatever kind of control it stands around.

#### Scenario: A search field's panel opens

- **WHEN** a panel is built with a `Focus(autofocus: true)` around its first button, and is built again
- **THEN** the button has the keyboard after the first write, and a Tab away from it is not undone by the
  second build

#### Scenario: Two fields ask for the keyboard

- **WHEN** a form is first built with two fields, each wrapped in a `Focus(autofocus: true)`
- **THEN** the first field has the keyboard after the first write

#### Scenario: A field shown by a button

- **WHEN** a button is pressed, which gives it the keyboard, and shows a `TextInput` with `autofocus`
- **THEN** the field has the keyboard, on the web and on Photon

#### Scenario: A field that appears while somebody types

- **WHEN** a field is being typed in and a second field with `autofocus` appears in the same scope
- **THEN** the first field keeps the keyboard and its caret

#### Scenario: A dialog starts on its second control

- **WHEN** a dialog opens with three controls, the second of them, a link, wrapped in a `Focus(autofocus: true)`
- **THEN** the link has the keyboard, on the web and on Photon

### Requirement: A page downloads the focus walk only where it needs it

The web runtime's core SHALL NOT carry the focus walk: its driver, the `FocusManager` it runs and their records. A
page that builds a `Focus`, a `FocusScope`, an `Overlay`, a code surface or a sheet, and so every ready-made text field,
SHALL reach them through its node's module, so the document preloads them with the page's graph. A modal layer whose
marker no module of the runtime wrote SHALL ask for them when it opens, and until they have arrived the layer SHALL keep
the focus inside itself. A page that builds none of them and opens no modal layer SHALL NOT download them, and its Tab
SHALL be the browser's.

#### Scenario: A page with no Focus

- **WHEN** a page that builds no `Focus`, `FocusScope`, `Overlay`, text field, code surface or sheet is loaded
- **THEN** it has fetched no module of the focus walk, and Tab walks its controls in the browser's order

#### Scenario: Its first dialog opens

- **WHEN** that page shows markup of the app's own marked as a modal dialog
- **THEN** the walk's driver is fetched, and once it has arrived Tab and Shift+Tab cycle inside the dialog

#### Scenario: A page that builds an overlay

- **WHEN** a page that builds an `Overlay` is loaded, and later opens it
- **THEN** the walk's driver was among the modules the document preloaded, and opening the dialog fetches none

#### Scenario: A page with a form

- **WHEN** a page that builds a `TextInput` is loaded
- **THEN** the walk's driver was among the modules the document preloaded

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

### Requirement: The web reads the stops again only when one may have changed

The browser's driver SHALL keep what it read of the document, its stops, its modal layers and what each stands in, from
one write to the next, and SHALL read it again only when something it is read from changed: an element came or went, an
attribute a stop is read from was written, by the runtime or by any other hand, or the window opened or closed an adaptive
arm. The manager SHALL still be told of the stops after every write, with the node each host's latest build answers.

#### Scenario: A key in a long form

- **GIVEN** a form of five hundred fields, one of them focused
- **WHEN** the person types a key that writes that field's value and a count beside it
- **THEN** the document's stops are not read again, and the manager is told of the same ones

#### Scenario: A control disabled by another script

- **GIVEN** a page with a field and the buttons A, B and C, the focus on A
- **WHEN** a script outside the runtime disables B, and the person presses Tab in the same turn
- **THEN** the focus goes to C

#### Scenario: A window that narrows

- **GIVEN** a control in an adaptive arm the window shows, after the focused one
- **WHEN** the window narrows until it hides the arm, nothing is written, and the person presses Tab
- **THEN** the focus goes past that control

### Requirement: A Tab stop on the web is what the browser stops at

What the web realizer and the focus manager take for a Tab stop SHALL be what Tab stops at in the browser, read from an
element's tag and attributes by one rule on the server and in the runtime. A `tabindex` SHALL be read by the HTML
standard's rules for parsing integers, and one that holds no value, or a value past a 32-bit integer, SHALL leave the
element as it is without one. A disabled form control and a hidden input SHALL be no stop, whatever their `tabindex` says.
A disabled `fieldset` SHALL take the form controls in it out of the walk, but for the ones in its first `legend`.

#### Scenario: A tabindex that holds no value

- **WHEN** a `Focus` wraps a `div` whose `tabindex` is `"abc"`
- **THEN** the `Focus` is a stop of its own, on the server's markup and after hydration, as Tab passes over the `div`

#### Scenario: A disabled button with a tabindex

- **WHEN** a scroll view holds only a disabled `button` whose `tabindex` is `"0"`
- **THEN** the scroll view is a stop of its own, as the browser focuses no disabled button

#### Scenario: A disabled fieldset

- **WHEN** a disabled `fieldset` holds a button in its first `legend` and another after it, and Tab walks the page
- **THEN** the button in the `legend` has the keyboard, and the other never does

### Requirement: A window that loses the keyboard takes it from its nodes and gives it back

When the window of a desktop shell, or the browser's, stops receiving the keys, every node that has the focus SHALL
answer `HasFocus` and `HasPrimaryFocus` false and tell so, and when it receives them again the nodes of the stop that has
the focus then SHALL answer true and tell so: the same stop, unless a request, a layer or an `Unfocus()` moved it
meanwhile. A layer that opens meanwhile SHALL record the stop that had the focus as its opener. A frame of the page that
takes the focus SHALL NOT count as the window losing the keys: the frame is the stop that has it. A page that starts
where the keyboard is not, in a tab behind another or a window behind another, SHALL start with no node that has the
focus, until its window receives the keys. On Android and iOS the
nodes SHALL keep the focus while the app is in the background, as Flutter's do.

#### Scenario: Another window and back

- **WHEN** a `TextInput` with a node has the focus and the window loses the keyboard and gets it again, in Chromium and
  on the macOS and Windows shells
- **THEN** the node tells that it lost the focus and then that it has it, and what is typed next goes to the field

#### Scenario: A page opened in a tab behind another

- **WHEN** a page whose field takes the focus as it appears is opened in a background tab, and the person turns to it
- **THEN** the field's node has no focus until they do, and it tells that it has it then

#### Scenario: A dialog opened by a timer while another window has the keys

- **WHEN** a button has the focus, the window loses the keyboard, a dialog opens and closes, and the window gets the
  keyboard again
- **THEN** the button has the focus

#### Scenario: Given up meanwhile

- **WHEN** a node has the focus, the window loses the keyboard, `Unfocus()` is called on the node, and the window gets
  the keyboard again
- **THEN** nothing has the focus

### Requirement: A text field inside a composite takes the focus and is no stop of the walk

A text field, a code surface or a sheet that a composite holds (a `Navigable`, an `Adjustable`) SHALL take the keyboard
on Photon by a press, by a `RequestFocus()` on its node and by its autofocus, and its nodes SHALL tell so. Tab SHALL NOT
stop at it, the composite being the one stop.

#### Scenario: A tree's rename field

- **WHEN** F2 is pressed on a `TreeView` that has the focus and renames its items
- **THEN** the rename field has the keyboard with the name selected, its node answers `HasFocus`, and leaving it commits
  the name

#### Scenario: Tab goes past it

- **WHEN** a tree shows its rename field, the button before the tree has the focus, and Tab is pressed on Photon twice
- **THEN** the tree has the focus, and then the button after it

### Requirement: Typing goes on in the field that takes the place of another

The focus SHALL be the node's and not the control's. When the field somebody is typing in leaves the tree and the same node owns
another field in its place, that field SHALL have the focus, with the caret and the selection where they were, on the web and on
Photon, and no node SHALL hear that the focus left. It applies when each of the two is its node's only stop, takes text, and may
take the focus. What a node asked for in the same write, and a modal layer that opened in it, SHALL win over it.

#### Scenario: A field given more lines while somebody types in it

- **WHEN** a character typed in the middle of a `TextInput` makes the app give it three lines where it had one
- **THEN** the characters typed next go on at the caret, and `onFocusChange` is not called

#### Scenario: A field gone from between others of its node

- **WHEN** a node stands around two fields and the focused one is removed
- **THEN** nothing has the focus
