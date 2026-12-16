## ADDED Requirements

### Requirement: A pressable around one control is that control

A `Pressable` whose content is one control, through the boxes and the components that only hold it, SHALL be read as
that control and only that control, on every target: one stop, the control's role, named by the pressable's label or
the control's own, with the pressable's state (`Expanded`) and the popup an anchored panel gives it. On the web the
wrapper SHALL keep the press and SHALL take no role and no place in the Tab order, so no control stands inside another.
On Photon the stop SHALL carry the wrapper's id, whose press it is.

#### Scenario: A menu's icon button

- **WHEN** `Menu(IconButton(Icon(Icons.Info), "Help"), items)` is read through the web harness and through
  `PhotonHost.Semantics()`
- **THEN** both read one button, "Help", collapsed, and the web's markup holds no `role="button"` wrapper and one
  `<button aria-haspopup="menu">`
