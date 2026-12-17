## ADDED Requirements

### Requirement: A pressable around one control is that control

A `Pressable` whose content is one other pressable that is not a tree item, through the boxes and the components that
only hold it, SHALL be read as that control and only that control, on every target: one stop, the control's role,
named by the pressable's label when it has words or by the control's own, with the pressable's state (`Expanded`) and
the popup an anchored panel gives it. On the web that control is the element the inner pressable lowers to, a
`<button>` or the span of one that yielded to a control of its own, and it also carries the description a tooltip
around the pressable gives it (`aria-describedby`): the wrapper SHALL keep the press, which the control's click reaches
as it bubbles, and SHALL take no role and no place in the Tab order. A link or a drawing's input shape SHALL be lent
nothing, since it is no pressable and its keyboard does not reach the wrapper's press. On Photon the stop SHALL carry
the wrapper's id, whose press it is.

#### Scenario: A menu's icon button

- **WHEN** `Menu(IconButton(Icon(Icons.Info), "Help"), items)` is read through the web harness and through
  `PhotonHost.Semantics()`
- **THEN** both read one button, "Help", collapsed, and the web's markup holds no `role="button"` wrapper and one
  `<button aria-haspopup="menu">`
