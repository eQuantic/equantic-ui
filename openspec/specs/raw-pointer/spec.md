# raw-pointer Specification

## Purpose
Any subtree hears the raw pointer, in its own coordinates and on every target, and the app chooses where a
listener is hit by Flutter's rule, which the web and Photon both run.

## Requirements

### Requirement: A listener hears the raw pointer over any subtree

A `Listener` SHALL report the pointer over the node it wraps to `OnPointerDown`, `OnPointerMove`,
`OnPointerUp`, `OnPointerCancel`, `OnPointerHover` and `OnPointerScroll`, each with a `PointerEvent` whose
`Position` is relative to the listener's top-left corner, whose `Kind` is the device, whose `Buttons` are the
buttons held (none on an up and on a hover), and whose `Modifiers` are the keys held. A pointer that went down
on a listener SHALL be reported to it until its up or its cancel, wherever it moves. Hover SHALL be reported
for a mouse or a pen moving with nothing pressed, and never for a finger. A scroll SHALL carry its
`ScrollDelta` in dp toward the content's end. A listener SHALL take nothing from what it wraps: a control
inside it still presses and a scroll view inside it still scrolls. On the web the browser drags a picture or a
link by itself, which cancels the pointer: an `Opaque` listener, and one that holds the pointer, SHALL keep it
from a press they hear, and any other SHALL leave it to the browser.

#### Scenario: A press, a drag outside and a release

- **WHEN** a mouse presses the primary button 10 px right of a listener's left edge and 6 px below its top,
  moves 200 px to the right, past the listener's edge, and releases
- **THEN** the listener hears a down at (10, 6) with the primary button, a move at (210, 6) with the primary
  button, and an up at (210, 6) with no button

#### Scenario: A button inside a listener

- **WHEN** a `Pressable` inside a listener is clicked
- **THEN** the listener hears the down and the up, and the `Pressable` is pressed

#### Scenario: A finger does not hover

- **WHEN** a finger moves over a listener without touching it first, which no touch screen reports, and a
  mouse then moves over it with nothing pressed
- **THEN** the listener hears one hover, the mouse's

#### Scenario: A picture under an opaque listener

- **WHEN** on the web a mouse presses a picture that an `Opaque` listener wraps, moves 60 px and releases
- **THEN** the listener hears the down, the moves and the up, and no cancel

### Requirement: An app chooses how a listener is hit

`Listener.Behavior` SHALL decide where the listener hears a pointer, as Flutter's `HitTestBehavior` does.
`DeferToChild` SHALL hear only where its child is hit: where the pointer lands on something the child draws (a
text, an icon, an image, a vector, a canvas, a box with a fill, a border or a shadow) or on something in it
that answers the pointer (a control, a field, a scroll view, an `Opaque` listener). `Opaque` SHALL hear
anywhere in its box and SHALL hide the listeners behind it. `Translucent` SHALL hear anywhere in its box and
SHALL let the listeners behind it hear as well. Listeners that hear the same pointer SHALL be told innermost
and topmost first. The rule SHALL be the same on the web and on Photon, and both targets SHALL run the same
cases. A listener SHALL take no press, drag or scroll from what it holds, whatever its behaviour, and an `Opaque` one
SHALL keep them from what it stands over, a control or a scroll view, on both targets.

#### Scenario: The gap of a column

- **WHEN** a listener wraps a column of two texts with a gap between them, and the pointer goes down in the
  gap
- **THEN** a `DeferToChild` listener hears nothing, and an `Opaque` or a `Translucent` one hears the down

#### Scenario: Two listeners in a stack

- **WHEN** two listeners fill the same stack, the upper one wrapping a box that draws nothing, and the
  pointer goes down on them
- **THEN** with the upper one `Translucent` both hear the down, upper first; with it `Opaque` only the upper
  one hears it; and with it `DeferToChild` only the lower one hears it

#### Scenario: A listener over a button

- **WHEN** a listener that wraps a box that draws nothing stands over a button, and the button is pressed through it
- **THEN** the button does not run where the listener is `Opaque`, on both targets, and on Photon it runs where it is
  `Translucent` or `DeferToChild` (on the web the listener's box still takes the press, #3004)

### Requirement: Photon hears every phase its shells deliver

The Photon host SHALL report a listener's down, move, up and cancel from the presses, moves and cancels its
shells deliver, its hover from a mouse's moves, its scroll from `ScrollBy`, and a secondary click from
`ContextRequest` as a down and an up with the secondary button, with the same rule and the same positions the
web reports. Each event SHALL carry its pointer's id, and a move's `Delta` SHALL be measured from the same
pointer's previous event. A press of a pointer that is still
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

### Requirement: A canvas that follows a drag keeps a finger's drag

A `Canvas` whose handlers follow a drag, an `OnPointerDown` and an `OnPointerMove`, SHALL write
`touch-action: none` beside `pointer-events: auto`, on both web producers, so a finger's drag reaches its
handlers instead of scrolling the page. A canvas that only hovers (an `OnPointerMove` without a press),
one that only takes a press, and one with no handler SHALL write no `touch-action`, so the page still
scrolls across them.

#### Scenario: A frame editor on a phone

- **WHEN** a page draws a `Canvas` with `OnPointerDown` and `OnPointerMove`
- **THEN** its element carries `touch-action: none`, and the C# and the runtime's lowering write the
  same atomic classes

#### Scenario: A chart's tooltip

- **WHEN** a page draws a `BarChart`, whose canvas listens to `OnPointerMove` and `OnPointerLeave`
- **THEN** its element carries no `touch-action`, and a finger's drag across the chart scrolls the page

#### Scenario: A canvas that only takes a press, or only draws

- **WHEN** a page draws a `Canvas` with only `OnPointerDown`, or with no handler
- **THEN** its element carries no `touch-action`

### Requirement: A press on Windows ends whatever takes the mouse from it

The Windows shell SHALL end a press whose mouse capture something else takes before the button is released, or whose
mode the system cancels, by telling the host a cancel, so that the listeners, the pressed control, the drag and the
recognizers following it hear it end, as a touch the platform takes away ends on iOS and Android. A release in the
window SHALL end its press with an up and never with a cancel, though giving up the capture itself tells the window the
capture changed.

#### Scenario: Another window takes the capture mid-press

- **WHEN** the left button goes down over a listener, and another window takes the mouse capture before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: The system cancels the mode

- **WHEN** the left button goes down over a listener, and the window is sent `WM_CANCELMODE` before it is released
- **THEN** the listener hears the down, then a cancel

#### Scenario: A release in the window

- **WHEN** the left button goes down over a listener and is released in the window
- **THEN** the listener hears the down, then an up, and no cancel

### Requirement: Every pointer event says how far the pointer moved

A `PointerEvent` SHALL carry `Delta`: on a move or a hover, how far the same pointer moved since its previous event, in dp. On a down, an up, a cancel and a scroll it SHALL be zero. A listener and a gesture recognizer SHALL read the same `Delta` for the same platform event. Each target SHALL compute it from the positions it reports, so that while the pointer is held the deltas add up to the held position.

#### Scenario: A drag in three moves

- **WHEN** a mouse presses at (10, 6) in a listener's box, then moves to (14, 6), then to (14, 1), and releases there
- **THEN** the down's `Delta` is (0, 0), the first move's is (4, 0), the second move's is (0, -5) and the up's is (0, 0)

### Requirement: A listener holds the pointer for a drag

A `Listener` whose `HoldsPointer` is set SHALL hold a mouse press that went down on it once the press travels past `Touch.PressCancelSlop` from its down, until the press ends. While the press is held:
- the cursor SHALL be hidden;
- the moves SHALL keep coming whatever the screen's edge;
- each move's `Position` SHALL be where the pointer would be had the screen no edge (where the hold began plus every move since), and its `Delta` the motion since the previous event.

When the hold ends, the cursor SHALL show again where the hold began. A finger and a pen SHALL never be held, and a press that travels no farther than the slop SHALL never be held. Each target holds the pointer by its own mechanism:
- the browser through its pointer lock;
- Windows by parking the hidden cursor and warping it back after each move;
- macOS by detaching the cursor from the mouse.

A browser that refuses the lock SHALL leave the drag unheld, with its deltas.

#### Scenario: An orbit dragged past the screen's edge keeps turning

- **WHEN** a mouse presses on a holding listener and moves to the left by more than the distance to the screen's edge, then releases
- **THEN** the listener's moves add up to the whole travel, its last position is left of the screen's edge, and the cursor shows again where the hold began

#### Scenario: A click on a holding listener

- **WHEN** a mouse presses on a holding listener and releases without moving past the slop
- **THEN** the pointer is never held, and the cursor never hides

#### Scenario: A finger on a holding listener

- **WHEN** a finger presses on a holding listener and drags past the slop
- **THEN** the pointer is not held, and the listener hears the finger's own positions

### Requirement: Escape ends a held drag as a cancel

While a listener holds the pointer, Escape, or the system taking the pointer away (the window losing it, the browser leaving its lock), SHALL end the hold, and every listener that followed the press SHALL hear `OnPointerCancel` and nothing more of that press. On Photon, Escape SHALL be taken by the hold before any key binding.

#### Scenario: Escape during an orbit

- **WHEN** a mouse drags on a holding listener past the slop, Escape is pressed, and the button is then released
- **THEN** the listener hears a cancel after its moves and no up, and the cursor shows again where the hold began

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

### Requirement: A pointer event says what a pen reads

A `PointerEvent` SHALL carry `Stylus`, what a pen reads of itself at that event. A listener and a gesture recognizer SHALL read the same one for the same event. It holds:
- `Pressure`, from 0 to 1, as hard as the device tells apart;
- `Tilt`, how far the pen leans from upright, in radians from 0 to π/2;
- `Azimuth`, which way it leans, in radians clockwise from the right, and 0 for a pen that stands upright;
- `Twist`, how far it is turned about itself, in radians clockwise.

Each SHALL be null where the platform says the device does not give it. A browser does not say so, and its 0 SHALL be read as it is. A lean SHALL read the same whether the platform says it as one angle or along two axes, by one rule both targets run.

A pen that does not touch SHALL have a pressure of 0, or null when its device gives none. A mouse and a finger SHALL read nothing, whatever the platform says of them. Neither SHALL a cancel, a scroll, or a secondary click that Photon's shells report whole. A target whose shell does not read its pen SHALL carry an empty reading: Android, iOS and macOS until #3266.

#### Scenario: A stroke pressed harder as it goes

- **WHEN** a pen goes down on a listener at a quarter of its pressure leaning 30 degrees to the right, moves at three quarters leaning 45 degrees toward the person, and lifts
- **THEN** the listener hears a down with a pressure of 0.25, a tilt of π/6 and an azimuth of 0, a move with 0.75, π/4 and π/2, and an up with a pressure of 0

#### Scenario: A pen whose device gives no tilt

- **WHEN** a pen whose device gives its pressure alone presses a listener in a Windows app
- **THEN** the reading holds the pressure, and its `Tilt`, `Azimuth` and `Twist` are null

#### Scenario: A mouse in a browser

- **WHEN** a mouse presses a listener in a browser, which says the press has half a pressure
- **THEN** every part of the reading is null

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

### Requirement: A listener hears a trackpad's gesture

A `Listener` SHALL report two fingers on a trackpad to `OnPointerPanZoomStart`, `OnPointerPanZoomUpdate` and `OnPointerPanZoomEnd`, each with a `PointerEvent` of kind `Trackpad`, at the cursor's place in the listener's own coordinates. The event's `PanZoom` SHALL say what the gesture did since its start: `Pan`, how far it carried the content in dp, right and down positive, `Scale`, 1 at the start and larger as the fingers part, and `Rotation`, in radians, clockwise. `PanDelta` SHALL be the pan since the previous event. On every other phase `PanZoom` SHALL be `PanZoomReading.None`.

A gesture SHALL be told to the listeners it began on until its end, wherever the cursor is by then. Where the platform does not say when the fingers lift, it SHALL end once nothing came of it for 150 ms. What a flick leaves after the fingers lifted SHALL NOT be told as part of it where the platform tells the two apart.

A trackpad's movement SHALL be told once to each listener: as a pan-zoom to one that has any of the three callbacks, and to `OnPointerScroll`, with the kind `Trackpad`, to one that has none. A pinch and a turn SHALL NOT be told as a scroll. A listener SHALL still take nothing: a scroll view under the fingers scrolls while the listener hears them.

#### Scenario: A swipe over a listener that hears pan-zooms

- **WHEN** two fingers swipe over a listener with `OnPointerPanZoomUpdate` and `OnPointerScroll`, scrolling the content 30 dp toward its end and then 20 dp more
- **THEN** it hears a start, an update whose `Pan` is (0, -30), an update whose `Pan` is (0, -50) and whose `PanDelta` is (0, -20), and an end, and no scroll

#### Scenario: A swipe over a listener that hears scrolls

- **WHEN** two fingers swipe over a listener with `OnPointerScroll` alone
- **THEN** it hears each movement as a scroll of kind `Trackpad`

#### Scenario: A pinch

- **WHEN** two fingers part to twice their distance over a listener that hears pan-zooms
- **THEN** its last update has a `Scale` of 2, and a listener with `OnPointerScroll` alone hears nothing

#### Scenario: A wheel

- **WHEN** a mouse's wheel turns over a listener that hears pan-zooms and scrolls
- **THEN** it hears a scroll of kind `Mouse`, and no pan-zoom

#### Scenario: A gesture that began elsewhere

- **WHEN** a gesture begins beside a listener and the cursor is over the listener before it ends
- **THEN** the listener hears nothing of it

### Requirement: A pinch over a listener that hears it does not zoom the page

On the web, a pinch over a listener that has any of the pan-zoom callbacks SHALL NOT zoom the browser's page. A pinch anywhere else SHALL, and so SHALL a wheel turned with the Control key held, over the listener too. A pinch over a table SHALL zoom the page, and SHALL NOT scroll the table. A page with neither SHALL register no wheel handler that a scroll waits for.

#### Scenario: A pinch over a viewer

- **WHEN** a pinch is made over a listener that hears pan-zooms
- **THEN** the page's zoom does not change, and the listener hears the scale

#### Scenario: The browser's own zoom

- **WHEN** the wheel turns over that listener with the Control key held
- **THEN** the browser zooms the page, and the listener hears no pan-zoom

#### Scenario: A pinch over a table

- **WHEN** a pinch is made over a table in a browser
- **THEN** the page zooms, and the table stays where it was scrolled

### Requirement: A touchpad on Windows scrolls as a touchpad

On a Windows that tells the fingers on the touchpad (Windows 11 24H2 and later), a pinch SHALL NOT scroll what is under it, and the Control key Windows presses to make it SHALL NOT be told as held or pressed. A touchpad's movement SHALL apply as it comes, however fast, where a mouse's wheel glides. On an older Windows a pinch SHALL be heard as what Windows makes of it, a mouse's wheel with the Control key held.

#### Scenario: A pinch over a list

- **WHEN** two fingers pinch over a list on a Windows window
- **THEN** the list does not move, and no key is heard

#### Scenario: A quick swipe

- **WHEN** a quick swipe reports more than a wheel's notch at once
- **THEN** the list is where the swipe took it at the next frame
