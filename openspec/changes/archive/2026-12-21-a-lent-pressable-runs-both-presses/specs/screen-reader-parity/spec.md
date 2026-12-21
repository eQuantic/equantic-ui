## MODIFIED Requirements

### Requirement: A pressable around one control is that control

A `Pressable` whose content is one other pressable that is not a tree item, through the boxes and the components that
only hold it, SHALL be read as that control and only that control, on every target: one stop, the control's role,
named by the pressable's label when it has words or by the control's own, with the pressable's state (`Expanded`) and
the popup an anchored panel gives it. On the web that control is the element the inner pressable lowers to, a
`<button>` or the span of one that yielded to a control of its own, and it also carries the description a tooltip
around the pressable gives it (`aria-describedby`): the wrapper SHALL keep the press, which the control's click reaches
as it bubbles, and SHALL take no role and no place in the Tab order. A link or a drawing's input shape SHALL be lent
nothing, since it is no pressable and its keyboard does not reach the wrapper's press. On Photon the stop SHALL carry
the wrapper's id, whose press it is, and wherever the pair's press is asked for, by a key on the focused stop, a
reader's activation, a tap or a pointer's release, the control's press SHALL run and then the wrapper's, as the
control's click reaches the wrapper on the web (#2494). The wrapper SHALL be the one around the place that was pressed,
since one pressable object may stand in two. Where a wrapper stands around another, every press SHALL run from the
control out, and the outermost one's label, state and id SHALL stand, an inner one filling only what those around it
left unsaid (#2492).

#### Scenario: A menu's icon button

- **WHEN** `Menu(IconButton(Icon(Icons.Info), "Help"), items)` is read through the web harness and through
  `PhotonHost.Semantics()`
- **THEN** both read one button, "Help", collapsed, and the web's markup holds no `role="button"` wrapper and one
  `<button aria-haspopup="menu">`

#### Scenario: Activating a menu's icon button that has a press of its own

- **WHEN** a `Menu` around an `IconButton` with its own press is focused on Photon and takes Enter, or is tapped
- **THEN** the icon button's press runs and the menu opens, as one click does on the web

#### Scenario: Two pressables around one button

- **WHEN** a pressable labelled `Outer` stands around a pressable labelled `Inner` around an icon button, each with a
  press of its own, and the button is activated by a key, by a reader or by a tap on Photon
- **THEN** the button's press runs, then the inner pressable's, then the outer one's, and both targets name the one
  button `Outer`
