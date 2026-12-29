# Delta for raw-pointer

## ADDED Requirements

### Requirement: Photon follows each pointer on its own

The Photon host SHALL follow every pointer a shell reports by its id, from its down to its up or its cancel, beside every other. What one pointer pressed, drags, scrolls, holds or is heard by SHALL be changed by its own events alone. A pointer a shell gives no id SHALL be the mouse, whose id is 1.

What only one pointer may have SHALL be decided the same way on every shell:
- A control, a drag surface and a table's scroll SHALL be the first pointer's that pressed them, until it lifts. A second pointer on a held control SHALL press nothing. A second pointer on a table SHALL move neither the table nor a scroll view around it, and on a drag surface nothing around it along the surface's axis.
- One item SHALL be carried at a time, a sortable's or a drop zone's, the first pointer's.
- A scroll view SHALL follow the last pointer that began to pan it, from where the view stands as that pan begins. When that one lifts, the view SHALL follow the one before it, from where it was left. It SHALL not be flicked while another pointer pans it, nor by a pointer that has not moved it since another took it.
- The caret SHALL be the last press's that took it, and what another pointer was selecting SHALL end where it is, as it SHALL when a press on empty space ends the editing.
- The hover SHALL be the mouse's: a finger that lifts, or a pen that leaves the tablet's range, while the mouse's button is held SHALL change neither the hover nor what the mouse's canvas hears.

#### Scenario: Five fingers on five buttons

- **WHEN** five fingers go down on five buttons, and lift one after another
- **THEN** all five are drawn pressed while they are held, each lift presses its own button, and the others stay held

#### Scenario: A second finger on a held button

- **WHEN** a second finger goes down on a button another holds, and lifts
- **THEN** nothing is pressed, and the button is pressed when the first finger lifts

#### Scenario: Two fingers on one list

- **WHEN** a finger pans a list, another finger pans it after, and that one lifts
- **THEN** the list follows the second from where it stands, then the first from where the second left it, and it jumps at neither

#### Scenario: A finger that rested while another scrolled the list

- **WHEN** a finger rests on a list while another scrolls it and lifts, and then pans it
- **THEN** the list goes on from where it stands, and the finger's flick carries it on

#### Scenario: Two fingers on one table

- **WHEN** two fingers swipe over a table that stands in a page that scrolls
- **THEN** the table follows the first, and the page stands still while the table can follow

#### Scenario: A table that passes what it cannot follow to its page

- **WHEN** a finger pans a page, and another pans a table on it that has no row left
- **THEN** the page follows what the table passes on from where the page stands, and the first finger goes on when that one lifts

#### Scenario: A list scrolled while a button is held

- **WHEN** a finger holds a button and another pans a list
- **THEN** the list scrolls, and the first finger's lift presses the button

#### Scenario: One finger taken away

- **WHEN** two fingers hold two buttons and the system takes one of them away
- **THEN** that button returns to rest and is not pressed, and the other is held still

#### Scenario: A recognizer of two fingers

- **WHEN** a recognizer that follows two pointers accepts both, each over a button
- **THEN** neither button is pressed, and a third finger's button is

## MODIFIED Requirements

### Requirement: Photon hears every phase its shells deliver

The Photon host SHALL report a listener's down, move, up and cancel from the presses, moves and cancels its
shells deliver, its hover from a mouse's moves, its scroll from `ScrollBy`, and a secondary click from
`ContextRequest` as a down and an up with the secondary button, with the same rule and the same positions the
web reports. Each event SHALL carry its pointer's id, and a move's `Delta` SHALL be measured from the same
pointer's previous event. A frame with no listener SHALL record nothing for it. A press of a pointer that is still
followed SHALL first end the followed one with a cancel, where it was last, with the keys held as the new press went
down, before it is heard. A secondary click is a second button of the followed press, not a new press, and SHALL
leave it followed.

#### Scenario: A secondary click on Photon

- **WHEN** a shell reports a secondary click over a listener
- **THEN** the listener hears a down with the secondary button, then an up with no button, at the click's
  point in its box

#### Scenario: A second press while one is followed

- **WHEN** a press goes down on one listener and moves, and a second press of the same pointer goes down on another
  listener with no up between them
- **THEN** the first listener hears its down, its move and a cancel where the move left it, before the second listener
  hears its down

#### Scenario: Two fingers on one listener

- **WHEN** two fingers go down on one listener, and move in turn
- **THEN** the listener hears both downs and each move with the id of its finger, and each `Delta` is that finger's own

### Requirement: A finger and a pen on Windows are heard as what they are

The Windows shell SHALL report a finger as `PointerKind.Touch` and a pen as `PointerKind.Stylus`, its down as it touches the surface and its up as it lifts, and SHALL let neither become a mouse's message.

- Each finger, the pen and the mouse SHALL be a pointer of its own, heard beside the others. Windows 11 keeps three and more fingers for its own gestures while the person leaves them on, and no app hears those.
- A finger SHALL never hover. A pen SHALL hover while it is over the surface without touching it, and its hover SHALL end when it leaves the window or the digitizer's range.
- A press of a pen with its barrel button held SHALL ask for a context menu at its lift, and SHALL press nothing.
- A finger that lands while another touches SHALL not count as a second tap of a double one.
- A pointer Windows takes away SHALL be a cancel, once: by its lift, by another window taking it, or by the system ending the window's mode. A finger or a pen whose lift never arrives SHALL end as a cancel when the next first pointer of its kind touches, or when another pointer does something and Windows no longer knows it.
- A touch SHALL bring its window to the front, as a click does.

#### Scenario: A finger touches, moves and lifts

- **WHEN** a finger touches a listener in a Windows app, stays for a quarter of a second, moves and lifts
- **THEN** the listener hears a touch's down while the finger is still there, then its moves and its up, and no hover

#### Scenario: A finger held still over a context target

- **WHEN** a finger is held still over a `ContextTarget` for longer than `ContextTarget.HoldMs`
- **THEN** the target hears its request while the finger is still down, and the lift presses nothing

#### Scenario: A pen over a listener

- **WHEN** a pen moves over a listener without touching it, then draws a line on it
- **THEN** the listener hears a stylus hover, then a stylus down, its moves and its up

#### Scenario: A second finger

- **WHEN** two fingers hold two keys of a Windows app, and one lifts
- **THEN** that key is pressed, and the other is held until its own finger lifts

#### Scenario: A finger beside the mouse

- **WHEN** a finger touches and lifts while the mouse drags with its button held
- **THEN** the finger's down and up are heard, and the mouse's drag goes on to its own up

### Requirement: A press that ends without its up lets its canvas and its table's scroll go

When a press that Photon follows ends without its up, because a shell cancels it or because the same pointer
goes down again while it is followed, the host SHALL let go the canvas and the table viewport's scroll that press armed. A canvas that
took it SHALL be told so once, through its cancel (#2491), and SHALL hear nothing more of it, as the web's canvas
hears the browser's `pointercancel`, so the next press's moves and its up are not that canvas's. A table viewport's
scroll that took it SHALL be told it was cancelled.

#### Scenario: A press outside a canvas after a canvas press

- **WHEN** a press goes down on a canvas and moves, and a second press of the same pointer goes down on a pressable
  outside it, moves and lifts, with no up between them
- **THEN** the canvas hears its down, its moves and a cancel, and nothing of the second press, and the pressable is
  pressed

#### Scenario: A press after a table's press

- **WHEN** a press goes down on a table viewport's cells, and a second press of the same pointer goes down
  outside it
- **THEN** the table's scroll hears the first press's down, then a cancel

#### Scenario: A move after a shell cancels a canvas press

- **WHEN** a shell cancels a press a canvas took, and a mouse then moves over the canvas with no button held
- **THEN** the canvas hears no drag

### Requirement: A canvas hears a press that ends without its up as a cancel

A `Canvas` SHALL take an `OnPointerCancel` handler, as Flutter's `Listener` takes `onPointerCancel`, and SHALL call it
once, in place of the up, whenever a press the canvas took ends without one: on Photon when a shell cancels the press,
which is how both desktop shells report a capture another window took, or when the same pointer goes down again
while it is followed; on the web when the browser fires `pointercancel`, a touch it turned into a scroll among them, or when the
press loses the pointer's capture before its up, to another capture or to the canvas's element leaving the page, or
when the same pointer goes down again while the press is followed (#2515). The canvas SHALL never hear an up for a
press it was told was cancelled, nor for a press it did not take, nor a cancel for a press that had its up, for a press
it did not take, or a second time for one press. A canvas that listens for the cancel alone SHALL take the press it may cancel, on
both targets.

#### Scenario: A shell cancels a canvas press

- **WHEN** a press goes down on a canvas, a shell cancels it, and the pointer then lifts
- **THEN** the canvas hears the down, then one cancel, and no up

#### Scenario: The browser cancels a canvas press

- **WHEN** a press goes down on a canvas on the web and the browser fires `pointercancel`
- **THEN** the canvas hears the down, then one cancel

#### Scenario: A press that ends with its up

- **WHEN** a press goes down on a canvas and lifts, and a shell cancel comes after it
- **THEN** the canvas hears the down and the up, and no cancel

#### Scenario: A canvas loses its capture before the up

- **WHEN** a press goes down on a canvas on the web, its capture is lost before any up, and the pointer then lifts
- **THEN** the canvas hears the down, then one cancel, and no up

#### Scenario: A canvas's element leaves the page during a press

- **WHEN** a press goes down on a canvas on the web and its element leaves the page, so the document loses the capture
- **THEN** the canvas hears the down, then one cancel

#### Scenario: The capture goes after the up

- **WHEN** a press goes down on a canvas on the web and lifts, and the browser then fires `lostpointercapture`
- **THEN** the canvas hears the down and the up, and no cancel

#### Scenario: The browser cancels a press whose capture the canvas lost

- **WHEN** a canvas on the web loses its press's capture to another element, which releases it, and the browser then
  cancels the press with the pointer over the canvas
- **THEN** the canvas hears the down, then one cancel

#### Scenario: The same pointer goes down again during a press

- **WHEN** a press of a pointer is followed on a canvas on the web and the same pointer goes down on another canvas
  before any up
- **THEN** the first canvas hears its cancel, and the second hears its own press

### Requirement: A press that ends without its up ends every gesture it began

When a press that Photon follows ends without its up, because a shell cancels it or because the same pointer
goes down again while it is followed, wherever that press lands, the host SHALL end every gesture the press began, and the two SHALL end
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

- **WHEN** the pointer carries an item of a sortable list, and another press of the same pointer goes
  down with no up between them
- **THEN** the list hears that the item left it, nothing is dropped, and the frame draws what it drew before the item was
  picked up

#### Scenario: A second press on a canvas while a surface is dragged

- **WHEN** a surface is being dragged, and another press of the same pointer goes down on a canvas and
  moves
- **THEN** the surface glides back to its place, the second press's moves do not drag it, and no release is reported

#### Scenario: A selection whose press was taken away

- **WHEN** a drag is selecting text in a field, and a shell cancels the press or the same pointer
  goes down again on a canvas
- **THEN** the selection stays as it was, and the pointer moving over the field with no button held changes nothing

#### Scenario: A control held pressed when another press lands on nothing

- **WHEN** a press holds a control that may not take the keyboard, and the same pointer goes down again
  where nothing is drawn, or on a control that takes no press
- **THEN** the host asks for a frame, and that frame draws the control at rest

#### Scenario: A row pressed at the top of its list, which a finger pulls down

- **WHEN** a finger holds a row of a list that is already at its top, and pulls down past the slop
- **THEN** the host asks for a frame, and that frame draws the row at rest

#### Scenario: A field in a table's cell, under a finger that pans the table

- **WHEN** a finger goes down on a field in a cell, pans the table and lifts, and a mouse then moves over the field with no
  button down
- **THEN** the field's selection stays as the press left it, and its caret blinks
