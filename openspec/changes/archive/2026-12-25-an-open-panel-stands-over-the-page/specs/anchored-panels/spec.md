## MODIFIED Requirements

### Requirement: A panel may open at a point of its anchor

An `Anchored` with `At` set SHALL place its panel's top-left corner at that point of the anchor's box, plus its
`Gap`, instead of along one of the anchor's edges, on both targets; with `At` null it SHALL keep its
`Placement`. A panel that does not fit under the point SHALL open over it, and one hung from a point at the anchor's
bottom edge or below it SHALL open over the whole anchor.

#### Scenario: A menu where the pointer asked

- **WHEN** an open `Anchored` over a 200 by 40 row has `At` (120, 30)
- **THEN** its panel's top-left corner stands 120 px right of the row's left edge and 30 px below its top

#### Scenario: A menu asked for near the foot of the window

- **WHEN** a menu 120 tall with a gap of 4 is asked for 330 down a window 400 tall
- **THEN** it stands from 206 to 326, over the pointer

#### Scenario: A list at the foot of a field

- **WHEN** a list 120 tall hangs from the bottom edge of a field that spans 300 to 340 in a window 400 tall, by `At`
- **THEN** it ends at 296, over the whole field

### Requirement: An anchored panel stays inside the viewport's width

An `Anchored` panel its placement would put past the viewport's start or end edge SHALL be moved back inside,
`Anchored.ViewportInset` from that edge, and one wider than the room between the two insets SHALL start at the start
edge's, on the web and on Photon alike. A `DatePicker` SHALL hang its calendar `BottomEnd`, under the end of its field.

#### Scenario: A date picker on a field that spans the viewport

- **WHEN** a date picker's field spans a 390, a 768 or a 1280 wide viewport, and its calendar opens
- **THEN** the whole calendar lies inside the viewport, its inset from each edge, and its end sits under the opener's

#### Scenario: A panel past the start edge

- **WHEN** a panel hung `BottomEnd` from a 40dp anchor at the start of a 360 viewport would start before it
- **THEN** it starts at the inset, and so does one wider than the viewport

#### Scenario: A panel on the web

- **WHEN** the web lays a panel out from 306 to 640 in a 390 viewport
- **THEN** the runtime stands it from 48 to 382, and measures it again from where its placement put it

## REMOVED Requirements

### Requirement: A box that cuts its content cuts no panel opened inside it

**Reason**: it left a scroller, a box with a transform and a raised box as limits of the web, and wrote nothing on a panel no box
cut. `Nothing of the page cuts or covers an open panel` takes its place, with every other scenario it had.
**Migration**: none. An app writes nothing for either.

## ADDED Requirements

### Requirement: Nothing of the page cuts or covers an open panel

A panel opened inside a box that cuts what it holds, one with `Clip`, a scroller, a scroll view across or a `TableView`,
SHALL be drawn whole, at the place its placement gives it against its anchor and over everything the page draws, on the web
as on Photon: a menu, a listbox, a calendar and a tooltip alike. A transform, a scale, a blur or a clip between that box and
the panel SHALL change nothing of it, nor SHALL a box with an `Elevation` that comes after the anchor's, and the panel SHALL
take the presses inside it. It SHALL be drawn at its own size, and SHALL be as wide as its anchor is drawn where
`MatchAnchorWidth` says so. On the web the panel SHALL stay where it is in the document, so the order of Tab, what a reader
hears around it and what has the keyboard are what they are without it, and SHALL stay in the page, inside the window's start
and end edges, in a browser that has no layer over the page.

The panel SHALL follow its anchor whatever moves it, a scroll or a change of the page's layout that renders nothing, SHALL be
placed again when it changes size by itself and when a render changes what a tooltip says while it shows, SHALL rest at the
same place when it opens with a motion, and SHALL keep how far it was scrolled when the page renders again. On the web it
SHALL leave with its anchor: while a scroller around it, a `TableView` with its pinned rows and columns included, shows no
part of the anchor, by a scroll or by getting shorter, the panel SHALL be cut where the anchor is, still open, and SHALL come
back with it. A scroller outside the dialog the panel is in is not one around it.

What is open SHALL be drawn on the web in the order of the tree, whichever opened first and whichever a render wrote anew: the
page's own panels and toasts, and over them each open dialog with the panels in it. So a dialog is over every panel it does not
hold, the later of two open dialogs is on top, as on Photon, since it has the focus, and one that opens before it is drawn under
it, panels and all. A toast that stands after an open dialog SHALL be over that one. Among the panels and the toasts of the
page, or of one dialog, what opened last SHALL be on top: one opened in another panel stays over it when both leave the page's
sight and come back, and a toast that announces something else in the place of another has opened anew. What goes over something
once more SHALL keep the focus, what it was scrolled to and its entrance. A panel in a layer that fades out, one that leaves the
page or one that stays mounted, or in another panel that fades, SHALL fade with it, and one that is open already SHALL be drawn
as what it is in opens.

What closed SHALL leave nothing of itself: content that takes the place of a dialog, a toast or a panel that was raised SHALL be
drawn where the page has it.

A panel that stands still while the page renders SHALL be left as it is, so the wheel that moves a cut list goes on. An open
panel that holds nothing SHALL ask the page for no frame, and SHALL be placed as it gets something to show.

A closed panel that stays mounted, for its motion, and a tooltip at rest SHALL take no room in what a scroller around them
scrolls, so nothing the page holds moves as one opens.

#### Scenario: The page renders under a dialog that a popover opened

- **WHEN** a popover opens a dialog, and a row arrives above that popover, or the popover stops taking the press outside it and takes it again, while the dialog is open
- **THEN** the dialog is over the popover still, and a press on the dialog's button is the button's

#### Scenario: The window shows another arm

- **WHEN** that popover is in both arms of an `AdaptiveNode`, and the window crosses its threshold while the dialog is open
- **THEN** the dialog is over the popover of the arm that is shown

#### Scenario: A field's message and a dialog

- **WHEN** a field's message and a dialog open in one render, or the message opens under a dialog that is open
- **THEN** the dialog is over the message, and has the focus it had

#### Scenario: A dialog under another

- **WHEN** a dialog with a field's message in it opens before an open dialog in the tree
- **THEN** the later dialog is over both, and once it closed the message is over its own dialog

#### Scenario: A toast in the place of another

- **WHEN** a toast is shown, a popover is opened over it, and the page announces something else in that toast's place
- **THEN** the toast is over the popover

#### Scenario: A layer that opens again as it fades out

- **WHEN** an `Overlay` with a motion closes and opens again before it faded out, with a message in it
- **THEN** the message is over the layer

#### Scenario: A list opened in the last row of a table

- **WHEN** a `Select` in a `DataTable`'s cell is opened in the last row
- **THEN** its list is drawn whole under its field, as wide as the field, past the cell and past the table's bottom edge

#### Scenario: The view around the table scrolls

- **WHEN** that list is open and the view the table stands in scrolls by 20
- **THEN** the list stands under its field still, and scrolled until the field leaves the view, the list leaves it too

#### Scenario: The page moves the table

- **WHEN** that list is open and something above the table grows by 37, with no scroll and no render
- **THEN** the list stands under its field still

#### Scenario: A list opened near the bottom of the window

- **WHEN** the field of that list ends 40 above the window's bottom edge
- **THEN** the list is drawn whole above its field, 4 from it
- **AND WHEN** the field stands near the top of the window as well, with no room for it on either side
- **THEN** the list takes the side with more room, as tall as that room, and scrolls what it holds

#### Scenario: A list in a table of a dialog

- **WHEN** a row of a scroller 200 wide shows a layer over the page, and a `Select` in a table of that layer, which stands outside the scroller, is opened
- **THEN** the list is drawn whole at its field

#### Scenario: A tooltip that grows

- **WHEN** a tooltip shown in a cell, whose end is at its anchor's end, gets wider with no render
- **THEN** its end is at its anchor's end still

#### Scenario: A tooltip with no room under its control

- **WHEN** a `Tooltip` placed under a control in a cell is shown, and the window ends 20 under the control
- **THEN** what it says stands 4 above the control

#### Scenario: Two tooltips the keyboard shows at once

- **WHEN** a `Tooltip` holds another over a button in a cell, and the keyboard reaches the button
- **THEN** both are drawn whole, and so are they when Escape hides them with the pointer on the button and the keyboard leaves it

#### Scenario: A tooltip under Reduce Motion

- **WHEN** a person who asked for less motion, for whom nothing fades, rests the pointer on a tooltip's control in a cell
- **THEN** the tooltip is drawn whole

#### Scenario: A tooltip that says more while it shows

- **WHEN** a tooltip near the window's end shows "Copy", and the press it is on renders a sentence longer than the room left
- **THEN** it ends `ViewportInset` inside the window, with the pointer still on its control

#### Scenario: A panel that glides open

- **WHEN** an `Anchored` with a `Motion` opens in a cell, and the window ends 40 under its anchor
- **THEN** once its motion is over the panel stands above its anchor, at its gap from it

#### Scenario: A panel that grows past the box

- **WHEN** a panel is whole inside a box with `Clip`, and grows past the box's edge with no render
- **THEN** it is drawn whole at its anchor

#### Scenario: A list in a table view

- **WHEN** a `Select` in a `TableView`'s cell with `Clip` is opened, and the view scrolls until the field is under its pinned header
- **THEN** the list is under the header too
- **AND** in every frame of a wheel's glide on the way the list stands at its field

#### Scenario: A panel opened in a table view that was scrolled across

- **WHEN** a `TableView` was scrolled across with nothing built again, and the pass that opens an `Anchored` in it writes its cells at the new offset
- **THEN** the panel is placed by where its anchor stands once the view has moved its cells, inside the window

#### Scenario: A list in a row that scrolls across

- **WHEN** a `Select` or a `Menu` in a scroll view across, as tall as its row, is opened over the page under it
- **THEN** every point of its panel takes a press, and an item at its foot runs

#### Scenario: A menu at the end of a scroller

- **WHEN** a menu at the end of what a scroller 200 tall holds is opened
- **THEN** it is drawn whole, and the scroller scrolls no further than before

#### Scenario: A box with a transform inside one that clips

- **WHEN** a menu is opened in a box with a `Transform`, inside a box with `Clip`
- **THEN** it is drawn whole at its anchor, and a press outside it closes it and presses nothing

#### Scenario: A raised box after the anchor's

- **WHEN** a menu in a box with an `Elevation` opens over the next box, with an `Elevation` of its own
- **THEN** the menu is drawn over it, and takes the presses there

#### Scenario: A hint of the last row

- **WHEN** a list is scrolled to its end, and the pointer rests on a control of its last row that has a tooltip under it
- **THEN** the list ends at that row, the tooltip is drawn whole, and the control stays under the pointer

#### Scenario: A dialog opened over an open popover

- **WHEN** a popover is open, in the page or in a box with an `Elevation`, and the app opens a dialog
- **THEN** the dialog is drawn over the popover and takes the presses there, and a toast shown then is over both

#### Scenario: A menu whose item closes its dialog

- **WHEN** a menu in a dialog is open and its item closes the dialog
- **THEN** the menu fades with the dialog, in the same time

#### Scenario: A drawer that stays mounted is opened from a popover

- **WHEN** a button in an open popover opens an `Overlay` with a `Motion`, and it is closed and opened again
- **THEN** it is over the popover each time, and a menu open in it fades out as it does

#### Scenario: A message that is always open in what glides

- **WHEN** a field with a panel that is always open, as a message under it is, stands in a layer that stays mounted or in
  another panel, and that opens with a motion and closes with it, twice
- **THEN** the message is under its field each time, with no other render, and it fades out as what holds it does

#### Scenario: A dialog closes over a hint

- **WHEN** a button whose hint shows opens a dialog, and the dialog closes with a box after it in the tree
- **THEN** the box stands where it stood before, and nothing of it is raised

#### Scenario: Two dialogs

- **WHEN** a popover in a dialog opens another dialog, which stands before the first in the tree
- **THEN** the first is on top and has the focus, and the other is on top once the first closes

#### Scenario: A carried item that holds an open panel

- **WHEN** an item with a panel that is always open is carried in a `Sortable`
- **THEN** the copy under the pointer shows the panel where the item has it, and so it does once the page renders

#### Scenario: A list in a popover whose anchor leaves and returns

- **WHEN** a `Select` is open in an open popover, and a scroller takes the popover's anchor out of sight and back
- **THEN** the list is over the popover, and every point of it takes a press

#### Scenario: The wheel over a cut list while the page renders

- **WHEN** a list cut to its room is scrolled by four steps of the wheel while the page renders every 40 ms
- **THEN** it ends where it ends with no render, in Chromium and in Firefox

#### Scenario: A page with a panel that has nothing to say

- **WHEN** a page at rest holds an open `Anchored` whose panel is empty, as a field's message is until the field is refused
- **THEN** the page asks the browser for no frame, and the message stands in its place once there is one

#### Scenario: A cut list and its scrollbar

- **WHEN** a list as wide as its field is cut to its room, where a scrollbar takes room
- **THEN** it is as wide as its field still

#### Scenario: Tab from a control whose panel is open

- **WHEN** a menu in a row that scrolls across is open and the person presses Tab
- **THEN** the keyboard goes on to what follows the anchor in the row

### Requirement: An anchored panel opens on the side that has room for it

An open `Anchored` panel SHALL open on the side of its anchor its placement names when it fits there, at its `Gap` from
the anchor and with `Anchored.ViewportInset` left before the window's edge, and on the other side when it fits only
there, on the web and on Photon alike, a hover-revealed one included. It SHALL be placed again when what holds its anchor
scrolls and when the window changes size.

#### Scenario: A list under a field near the foot of the window

- **WHEN** a panel 120 tall opens `BottomStart` with a gap of 4 from an anchor that spans 300 to 340 in a window 400 tall
- **THEN** it stands from 176 to 296, over the anchor, and from an anchor that spans 100 to 140 it stands from 144

#### Scenario: A hint over a control at the top of the window

- **WHEN** a hint 120 tall is revealed `TopCenter` over an anchor that spans 60 to 100 in the same window
- **THEN** it stands under the anchor, at the gap it had over it

#### Scenario: What holds the anchor scrolls

- **WHEN** an open panel under its anchor no longer fits there once the page scrolled
- **THEN** it stands over the anchor, with no other render

### Requirement: A panel with no room for it scrolls what it holds

An open `Anchored` panel that fits on neither side of its anchor SHALL take the side with more room, the one its placement
names when they are equal, and SHALL be as tall as that room. The box that draws it SHALL keep its border and its corners
and SHALL scroll what it holds, and a panel that draws no box SHALL scroll whole, as one whose content is wider than a panel
may be does. The shadow of the box that draws it SHALL show on all of its sides, cut or not. A row past its edge SHALL take
no press. Where the anchor takes more of the window than that side leaves, the panel SHALL stand over the
anchor instead, against the window's edge on the side its placement names. A panel placed again SHALL keep how far it was
scrolled.

#### Scenario: A list longer than both sides

- **WHEN** a list of twelve rows of 40 opens from an anchor that spans 120 to 160 in a window 400 tall
- **THEN** it stands from 164 to 392, its last row is reached by scrolling it, and the page does not scroll

#### Scenario: The shadow of a menu

- **WHEN** a menu whose card has a shadow is opened on the web, whole or cut to its room
- **THEN** the pixels around the card change on its four sides when its shadow is taken away

#### Scenario: A person who does not point

- **WHEN** a panel cut to its room on Photon holds nothing that takes the keyboard
- **THEN** it takes the keyboard itself, and the keys scroll it

#### Scenario: An anchor that leaves no side

- **WHEN** a panel 200 tall opens from an anchor that spans 40 to 360 in a window 400 tall
- **THEN** it keeps its height and stands from 192 with `BottomStart`, and from 8 with `TopStart`

### Requirement: An open list shows the option the keyboard is on

An open `Anchored` panel that is a menu or a listbox and is cut to its room SHALL show the option its `ActiveIndex` names
when it opens and when that option changes, moving what it holds only as far as shows that option whole, with the half row
Photon keeps between a revealed row and the edge. While the option stays the
same, the list SHALL stay where a person scrolled it. The page SHALL NOT scroll.

#### Scenario: The arrows pass the last option in sight

- **WHEN** the arrow moves the keyboard to an option under the foot of a list cut to its room
- **THEN** the list scrolls until that option is whole in sight, its foot at the list's own on the web and half a row above it on
  Photon

#### Scenario: A select opened on a late option

- **WHEN** a select whose picked option is the tenth of twelve opens with room for five
- **THEN** the tenth is in sight

#### Scenario: The wheel

- **WHEN** a person scrolls the list with the wheel and the page renders again with the same option
- **THEN** the list stays where they left it
