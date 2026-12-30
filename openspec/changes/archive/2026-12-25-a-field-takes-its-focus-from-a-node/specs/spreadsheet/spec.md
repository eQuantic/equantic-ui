## ADDED Requirements

### Requirement: A sheet's controller holds its focus node

`SheetController.FocusNode` SHALL be the grid's node, and the formula bar and the name box SHALL each have one of their
own: `RequestFocus()` on one SHALL give the keyboard to that surface, and each SHALL answer and tell whether it has it. A
grid whose node lost the focus SHALL draw its selection dimmed, and SHALL keep a cell being edited open.

#### Scenario: A sheet opens

- **WHEN** a press shows a sheet and calls `RequestFocus()` on its controller's node, and `7` is typed
- **THEN** the active cell is being edited and holds `7`, on the web and on Photon

#### Scenario: Another window

- **WHEN** a cell holds the typed `12`, not entered, and the window loses the keyboard and gets it again
- **THEN** the cell is still being edited with `12`, and what is typed next goes after it

#### Scenario: The name box by Tab

- **WHEN** Tab lands on a name box on Photon and `B7` and Enter are typed
- **THEN** B7 is active and the grid has the keyboard
