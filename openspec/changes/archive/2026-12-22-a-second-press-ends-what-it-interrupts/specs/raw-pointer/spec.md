## ADDED Requirements

### Requirement: A press that ends without its up ends every gesture it began

When a press that Photon follows ends without its up, because a shell cancels it or because another press goes down
while it is followed, wherever that press lands, the host SHALL end every gesture the press began, and the two SHALL end
it the same way. An item of a sortable list or of a drop zone that the pointer carries SHALL go back to its place with
nothing dropped, dimmed no more and with no copy over the frame, and the list or the zone it was over SHALL be told it
left. A surface being dragged SHALL glide back to where its owner put it, and its release SHALL NOT be reported. A
selection being dragged in a field, in code or in a sheet SHALL stay as it is, and the pointer's next moves SHALL NOT
change it. A control the press held SHALL be drawn at rest from the next frame on, and the host SHALL ask for that
frame, whatever the press that ended it lands on.

A pan that takes the press under it SHALL draw the control that press held at rest, and SHALL ask for that frame even where
the scroll has nowhere to go. A selection the press was drawing in the field or the code of a table's cell SHALL stay as it
is once the table pans.

#### Scenario: A second press while an item is carried

- **WHEN** the pointer carries an item of a sortable list, and another press goes down with no up between them
- **THEN** the list hears that the item left it, nothing is dropped, and the frame draws what it drew before the item was
  picked up

#### Scenario: A second press on a canvas while a surface is dragged

- **WHEN** a surface is being dragged, and another press goes down on a canvas and moves
- **THEN** the surface glides back to its place, the second press's moves do not drag it, and no release is reported

#### Scenario: A selection whose press was taken away

- **WHEN** a drag is selecting text in a field, and a shell cancels the press or another press goes down on a canvas
- **THEN** the selection stays as it was, and the pointer moving over the field with no button held changes nothing

#### Scenario: A control held pressed when another press lands on nothing

- **WHEN** a press holds a control that may not take the keyboard, and another press goes down where nothing is drawn, or
  on a control that takes no press
- **THEN** the host asks for a frame, and that frame draws the control at rest

#### Scenario: A row pressed at the top of its list, which a finger pulls down

- **WHEN** a finger holds a row of a list that is already at its top, and pulls down past the slop
- **THEN** the host asks for a frame, and that frame draws the row at rest

#### Scenario: A field in a table's cell, under a finger that pans the table

- **WHEN** a finger goes down on a field in a cell, pans the table and lifts, and a mouse then moves over the field with no
  button down
- **THEN** the field's selection stays as the press left it, and its caret blinks
