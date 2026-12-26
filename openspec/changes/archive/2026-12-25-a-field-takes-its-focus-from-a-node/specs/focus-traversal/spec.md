## MODIFIED Requirements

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

## ADDED Requirements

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
