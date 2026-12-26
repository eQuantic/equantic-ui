## ADDED Requirements

### Requirement: On Photon, the gesture that takes a press ends the others it armed

A press on Photon MAY arm several of the host's own gestures. When one of them takes it (a table's pan, a scroll view's
pan, a `Draggable`'s or a `DragDismiss`'s drag, an item of a `Sortable` or a `DropZone` picked up, a `ContextTarget`'s
hold), every other SHALL end there: a control is drawn at rest, a selection being drawn stops where it is, an item is no
longer waiting to be picked up, and a table's scroll is told once that it lost the press. Two SHALL go on. The scroll views
around a table go on with its pan, since they take what the table cannot follow. A finger's press on a sheet goes on under a
hold that asked for a menu, so its release selects the cell or the header the menu was asked of, as it does on the web. A pen
selected it as it went down, and the range it draws from there ends. A release SHALL leave nothing armed, whatever it went to.

#### Scenario: An item to carry in a table that pans

- **WHEN** a finger presses an item of a `Sortable`, or of a `DropZone`, in a table's cell, pans the table by 25 dp and
  rests there past the item's hold
- **THEN** the item is not picked up, the release is the table's, and a mouse that moves next with no button down pans
  nothing

#### Scenario: An item held in a table's cell

- **WHEN** a finger holds that item for `SortPlacement.HoldMs`, then moves 90 dp and lifts
- **THEN** the item is carried and dropped, and the table hears a cancel, no move and no up

#### Scenario: A menu asked for in a table's cell

- **WHEN** a finger holds a `ContextTarget` in a table's cell until its menu is asked for, and then moves
- **THEN** the table stays where it is

#### Scenario: A menu asked for on a sheet's cell

- **WHEN** a finger holds a cell of a sheet inside a `ContextTarget` until its menu is asked for, and lifts
- **THEN** that cell is the active one

#### Scenario: A pen that goes on after its menu

- **WHEN** a pen holds that cell until the menu is asked for, and then moves two rows down
- **THEN** that cell alone is selected

#### Scenario: A surface dragged around a table

- **WHEN** a finger pans a table inside a horizontal `Draggable` and lifts, and a mouse then moves with no button down
- **THEN** the surface reports nothing and stays where it is

#### Scenario: A sheet's fill in a scroll view

- **WHEN** a mouse drags the fill handle of a sheet inside a scroll view, releases it, and then moves with no button down
- **THEN** the fill is poured, and the scroll view stays where it is
