## MODIFIED Requirements

### Requirement: A pressable around one control is that control

A `Pressable` whose content is one other pressable that is not a tree item, through the boxes and the components that
only hold it, which what a panel hangs from is not, SHALL be read as that control and only that control, on every target: one stop, the control's role,
named by the pressable's label when it has words or by the control's own, with the pressable's state (`Expanded`) and
the popup an anchored panel gives it. On the web that control is the element the inner pressable lowers to, a
`<button>` or the span of one that yielded to a control of its own, and it also carries the description a tooltip
around the pressable gives it (`aria-describedby`): the wrapper SHALL keep the press, which the control's click reaches
as it bubbles, and SHALL take no role and no place in the Tab order. A link or a drawing's input shape SHALL be lent
nothing, since it is no pressable and its keyboard does not reach the wrapper's press. On Photon the stop SHALL carry
the wrapper's id, whose press it is. A key on the focused stop or a reader's activation SHALL run the control's press and
then the wrapper's, as the web clicks the control and the click reaches the wrapper (#2494). A tap or a pointer's release
SHALL run the presses from what it lands on out: both on the control, and the wrapper's alone on what the wrapper shows
around it. The wrapper SHALL be the one around the place that was pressed, since one pressable object may stand in two.
The pair SHALL hold the keyboard at its one stop: a pointer that presses the control SHALL leave the focus there, and a
wrapper with no press of its own around a control that has one SHALL be a stop, which runs the control's. A pair whose
control may not take the keyboard (`CanRequestFocus = false`) SHALL be no stop, whatever presses the wrappers have, and a
pointer that presses it SHALL NOT bring the keyboard to it. The control that decides SHALL be the innermost one: a wrapper
that may not take the keyboard itself, the outermost one or one in between, SHALL be read as the control all the same and
SHALL NOT take the pair out of the Tab order when the control may take it (#2646). A pointer that presses the control SHALL
then leave the focus on the pair, and one that presses what such a wrapper shows around it, another wrapper inside it
included, SHALL leave the focus where it was. A pressable that may not take the keyboard and is not the one control it holds,
a menu's item, SHALL keep every press inside it from moving the focus, on both targets, but for a press in a field,
which takes it (#1812, #2747).
Where a wrapper stands around another, every press SHALL run from the control out, and the outermost one's label, state
and id SHALL stand, an inner one filling only what those around it left unsaid (#2492).

#### Scenario: A menu's icon button

- **WHEN** `Menu(IconButton(Icon(Icons.Info), "Help"), items)` is read through the web harness and through
  `PhotonHost.Semantics()`
- **THEN** both read one button, "Help", collapsed, and the web's markup holds no `role="button"` wrapper and one
  `<button aria-haspopup="menu">`

#### Scenario: Activating a menu's icon button that has a press of its own

- **WHEN** a `Menu` around an `IconButton` with its own press is focused on Photon and takes Enter, or is tapped
- **THEN** the icon button's press runs and the menu opens, as one click does on the web

#### Scenario: A card's padding around its one control

- **WHEN** a pressable card holds one control inside its padding, and is tapped in its corner and then on the control
- **THEN** the corner runs the card's press alone, and the control runs its own and then the card's, on both targets

#### Scenario: Tab after a click on a menu's icon button

- **WHEN** a menu's icon button that stands between two buttons is clicked on Photon, and Tab is pressed
- **THEN** the click leaves the focus on the node the semantics name, and Tab goes on to the button after it

#### Scenario: A pressable with no press of its own

- **WHEN** a pressable labelled `Help` with no press stands around an icon button that has one, and Tab and Enter are pressed
- **THEN** Tab reaches the one stop, and Enter runs the icon button's press, on both targets

#### Scenario: A pressable around a control that may not take the keyboard

- **WHEN** a pressable with a press of its own stands around a pressable whose `CanRequestFocus` is false
- **THEN** Tab passes the pair by on both targets, and a tap on the control runs its press and then the wrapper's

#### Scenario: A pressable that may not take the keyboard around a button that may

- **WHEN** a card whose `CanRequestFocus` is false, with a press of its own and padding, stands around a button between two
  other buttons
- **THEN** Tab stops at the pair, Enter and a press on the button run the button's press and then the card's, the press
  leaves the focus on the pair, and a press on the padding runs the card's alone and leaves the focus where it was, on both
  targets

#### Scenario: A wrapper in between, inside one that may not take the keyboard

- **WHEN** a pressable with padding stands around a button, inside a pressable whose `CanRequestFocus` is false, and the
  padding is pressed
- **THEN** the focus stays where it was, on both targets, and a press on the button leaves it on the pair

#### Scenario: A button drawn in a menu's item

- **WHEN** a menu's item whose content holds a text and a button is pressed on that button
- **THEN** the button's press runs and the item's does not, and the keyboard stays on the menu's trigger, on both targets

#### Scenario: Two pressables around one button

- **WHEN** a pressable labelled `Outer` stands around a pressable labelled `Inner` around an icon button, each with a
  press of its own, and the button is activated by a key, by a reader or by a tap on Photon
- **THEN** the button's press runs, then the inner pressable's, then the outer one's, and both targets name the one
  button `Outer`
