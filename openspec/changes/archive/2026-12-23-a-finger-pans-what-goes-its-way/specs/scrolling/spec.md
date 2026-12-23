## ADDED Requirements

### Requirement: A finger moves the scroll view that goes its way

On Photon a press SHALL offer the finger to the nearest scroll view under it and to the nearest one around that on the other
axis. Once the finger has gone past the slop it SHALL take the one it has gone further along, and keep it until it lifts,
whichever way it goes from there. A surface that is dragged SHALL keep its own axis, and leave the other to a scroll view around
it or inside it, by the same rule, for a finger and a pen. A surface dragged in a table's cell is the exception: the table
lets go of that press, and nothing around the table SHALL take it. A mouse that pressed a surface that is dragged SHALL drag it
alone. The page behind a dialog SHALL take no part in a press on a strip of the dialog that scrolls, or on a dragged surface of it.

#### Scenario: A strip in a page

- **WHEN** a finger goes 100 up over a horizontal scroll view inside a vertical one
- **THEN** the vertical one moves by 100 and the horizontal one stays, and the control the press began on is not pressed

#### Scenario: Sideways on the same strip

- **WHEN** the finger goes 100 to the left from the same place
- **THEN** the horizontal one moves by 100 and the vertical one stays

#### Scenario: A drag that turns

- **WHEN** the finger goes 60 up, and then 90 to the left without lifting
- **THEN** the vertical one stays at 60 and the horizontal one has not moved

#### Scenario: A row that swipes in a list

- **WHEN** a finger goes 100 up over a horizontal `Draggable` that is a row of a vertical scroll view
- **THEN** the list moves by 100, and the row reports nothing

#### Scenario: A mouse on a surface that is dragged

- **WHEN** a mouse presses that row, goes 40 up and 3 to the left, and then 57 more to the left
- **THEN** the row opens by 60, and the list stays

#### Scenario: A strip in a dialog

- **WHEN** a finger goes 100 up over a horizontal scroll view in a dialog, over a page that scrolls
- **THEN** neither moves

### Requirement: The keyboard brings a control out of every scroll view that hides it

On Photon, when the focus reaches a control by Tab or Shift+Tab, every scroll view around it that hides it SHALL move, each on
its own axis, until the control is in the window.

#### Scenario: A control in a strip in a page

- **WHEN** Tab reaches a button 820 to the right in a horizontal scroll view and 432 down the vertical one around it, in a
  window of 300 by 200
- **THEN** the button is in the window, across and down, and Shift+Tab back to the first brings that one in

#### Scenario: Two vertical views

- **WHEN** Tab reaches a button that a vertical scroll view hides, inside another whose window ends above it
- **THEN** both have moved, and the button is in the window
