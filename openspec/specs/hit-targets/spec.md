# hit-targets Specification

## Purpose
How large a control's target is on every target: the minimum a finger gets, the floor a pointer
keeps, and the control's own content keeping its hits inside the slop that grows it.

## Requirements

### Requirement: A target under a finger is at least the finger's minimum

Under a finger (`Density.Comfortable` on Photon, a coarse pointer on the web) every interactive
control's target SHALL be at least `Touch.MinTarget` per side, grown symmetrically around its visual
bounds, without moving anything.

#### Scenario: A label-less checkbox under a finger

- **WHEN** a Checkbox without a label is realized under `Density.Comfortable` on Photon
- **THEN** its hit region is 48 × 48, centred on its 22dp box

#### Scenario: The web under a coarse pointer

- **WHEN** a page shows a label-less Checkbox on a touch screen
- **THEN** a point 12px above its box still hits the checkbox, and a point 14px above it does not

### Requirement: A target under a pointer keeps a 24dp floor

Under a pointer (`Density.Compact` on Photon, a fine pointer on the web) a control's target SHALL be
its visual bounds, grown symmetrically to at least `Touch.MinPointerTarget` (24dp) per side, the
minimum WCAG 2.2 SC 2.5.8 asks of a target. A target already past the floor SHALL grow nothing, and
`Sizing.HitTarget(size, Density.Compact)` SHALL never answer less than the floor.

#### Scenario: A label-less checkbox under a pointer, on Photon

- **WHEN** a Checkbox without a label is realized under `Density.Compact`
- **THEN** its hit region is 24 × 24, centred on its 20dp box, where it was 20 × 20

#### Scenario: A label-less checkbox under a mouse, on the web

- **WHEN** a page shows a label-less Checkbox whose box is 22px tall under a fine pointer
- **THEN** a point 1px above its box hits the checkbox, where it hit the row around it

#### Scenario: A dense button is past the floor

- **WHEN** a Small button is realized under `Density.Compact`
- **THEN** its hit target is its own 26dp visual bounds, with no slop added

### Requirement: A control's own content keeps its hits inside the slop

The slop that grows a target SHALL answer only where the control draws nothing. A point over the
control's own content SHALL hit that content, on every pointer, so the content's hover state applies
and a control inside a Pressable takes its own press.

#### Scenario: A button's hover under a mouse

- **WHEN** the mouse rests on the centre of a Button under a fine pointer
- **THEN** the Button's own box is the element under the pointer, it matches `:hover`, and it shows its
  hover fill, where a slop over the content took the hit and the fill never showed

#### Scenario: A control inside a Pressable

- **WHEN** a Pressable wraps an IconButton and a point over the IconButton is hit-tested, under a fine
  or a coarse pointer
- **THEN** the hit lands on the IconButton's own content, not on the wrapper

### Requirement: The lift reaches through wrappers that draw no box

When a control's child draws no box of its own (`display: contents`: an InView, an Adaptive's arms, a
light and dark Image), the first descendants that draw one SHALL be lifted above the slop, through any
chain of such wrappers, so their hits and their hover stay theirs.

#### Scenario: A card behind an InView

- **WHEN** the mouse rests on the centre of the card in `Pressable(InView(card))` under a fine pointer
- **THEN** the card is the element under the pointer and matches `:hover`, where the pressable took
  the hit and the card's hover never showed

### Requirement: A press inside a control's own box is that control's

A point inside the box a control is drawn in SHALL be that control's, before any neighbour's slop.
A slop SHALL take a point only where no box beside it is drawn, or in front of the box it stands in,
for a press, a tap and the pointer's shape alike. A control whose box its clips leave nothing of
SHALL stand in front of no box: its slop takes a point only where no box is drawn.

#### Scenario: Rows shorter than the minimum target

- **WHEN** a column holds three 20dp pressable rows, under a finger or a pointer, and a row is pressed
  at its top, its middle and its bottom
- **THEN** each press runs that row, and a press 5dp above the first row or under the last runs that
  row

#### Scenario: A disabled neighbour

- **WHEN** an enabled row stands above a disabled one under a finger, and the enabled row is pressed
  half a point above its bottom
- **THEN** the enabled row runs, and the pointer there is a pointer

#### Scenario: A control inside a card

- **WHEN** a 20dp pressable stands inside a pressable card, and the card is pressed 6dp beside the
  control and at its own corner
- **THEN** the first press runs the control and the second runs the card

#### Scenario: A row its scroll view clipped away

- **WHEN** a scroll view 100dp tall shows five 20dp rows under a finger, the sixth starting on its
  bottom edge, and the fifth row is pressed 5dp above its bottom
- **THEN** the fifth row runs, and the sixth does not

#### Scenario: Rows turned together

- **WHEN** a 200dp row and a 20dp row centred under it are turned 45° together under a finger, and the
  wide row is pressed 2dp above its foot, where the narrow row's slop reaches
- **THEN** the wide row runs, since the narrow one is drawn beside it

#### Scenario: A clipped control in a moved card

- **WHEN** a 40dp button placed 180dp into a 200dp card runs past it and is clipped at the card's edge,
  under a finger, and the card is tapped 185dp in and 35dp down, in the button's slop, with the whole
  subtree moved 100dp across and down and without
- **THEN** the button runs both times

### Requirement: A transformed box takes the pointer where it is drawn

Every region a box registers under a transform, its own and its subtree's, SHALL take the pointer
where it is drawn: a press, a hover, the pointer's shape, a drag and a scroll. A rotated region SHALL
be tested against its shape. A pressable that wraps a single box SHALL take the pointer where that box
is drawn. A transform that collapses a box onto a line or a point SHALL leave it nowhere to take the
pointer, since nothing of it is drawn.

#### Scenario: A translated box

- **WHEN** a 40dp pressable square that fills on hover is laid out at the top and drawn 20dp lower
- **THEN** a tap and a hover 50dp down press it and hover it, and 10dp down do neither

#### Scenario: A scaled box

- **WHEN** a 40dp square laid out from 30 to 70 is drawn twice as large about its centre
- **THEN** a tap at 15 and at 85 presses it

#### Scenario: A rotated box

- **WHEN** a 40dp square laid out from 30 to 70 is turned 45° about its centre
- **THEN** a tap 27dp above its centre presses it, and a tap at the corner of the box around it does not

#### Scenario: A box collapsed onto a line

- **WHEN** a 40dp pressable square that fills on hover is squashed to no width and turned 45° about its
  centre
- **THEN** a tap on the line it collapsed onto, and one beside it, press nothing, and the pointer beside
  it hovers nothing

### Requirement: An editing surface takes presses only where it is on screen

A text field and a spreadsheet SHALL take a press only on the part of them that the scroll views
around them leave on screen, while their whole bounds still place the caret and the cells.

#### Scenario: A field past its scroll view

- **WHEN** a text field runs past the bottom of the scroll view showing it, over a box that takes no
  press, and the box is pressed where the field runs under it
- **THEN** nothing takes the keyboard, and a press on the field's visible part does

#### Scenario: A sheet past its scroll view

- **WHEN** a spreadsheet runs past the bottom of the scroll view showing it, and the box below the view
  is pressed where the sheet runs under it
- **THEN** the sheet takes no press

### Requirement: What draws takes the pointer where it is drawn, and what draws nothing gives it up

A layer of a `Stack` SHALL be no target where it draws nothing: a press, a hover, a wheel and a file that is dropped beside what the
layer draws SHALL reach what is under the layer, whether the layer stands by itself or in a `Positioned`, and as wide as it is. What a
layer holds SHALL take the pointer where it stands: a box that paints, a control, a field, a canvas, a listener that is hit there and
a scroll view. So SHALL a modal `Overlay`, over the whole window, the open panel of an `Anchored`, over all of it, and a `Pinned`
header from the moment its scrolled look paints. The copy of an item that is carried and a layer that is leaving SHALL be no target,
nor SHALL what they hold. What a `Tooltip`, or an `Anchored` that opens under the pointer, stands on SHALL take it over the whole of its
box, so what it shows stays while the pointer goes from one part of it to another. On the web a `Box` that paints nothing and holds something still takes the pointer over the whole of it, as do
a `Hoverable` and a `Listener` that defers around a row that paints nothing (#3004).

A text, an icon, a picture, a drawing and a canvas SHALL take the pointer over the box they are laid out in, whatever they
stand in, so a press on one SHALL NOT reach what lies behind it, on the web and on Photon. A text that a column stretches is as wide
as the column. Those a control holds SHALL be the control's, over another control it holds too, and on the web past its edge, and
those of a disabled control SHALL give the press to what is around the control. Those of a layer the page is used through SHALL let it
through, where no box of the layer paints behind them. On the web the text of a layer SHALL be selected as any other, and a selection
that began in it SHALL NOT leave it for what lies behind while the pointer is held.

#### Scenario: A press between what a row draws

- **WHEN** a `Row` with a button at each end is a layer over a button of the page, by itself or in a `Positioned` with its top, its
  start and its end, and the point between the two is pressed
- **THEN** the page's button runs, in Chromium and in Firefox

#### Scenario: A column that covers the stack

- **WHEN** a `Column` that paints nothing stands in a `Positioned` with four edges over a list, and the list is pressed or turned with
  the wheel under the column's empty part
- **THEN** the list takes both

#### Scenario: A file dropped beside what a layer draws

- **WHEN** a layer with a word at its start stands over a drop zone, and a file is let go beside the word
- **THEN** the zone takes the file

#### Scenario: A word over a button

- **WHEN** a word, an icon or a picture is drawn over a button of the page, in a `Row` that paints nothing, and is pressed
- **THEN** the button does not run, on both targets

#### Scenario: A word of a card over a button the card holds

- **WHEN** a card that answers a press holds a button and, over it, a word in a layer of the same `Stack`, and the word is pressed
- **THEN** the card runs, and the button does not

#### Scenario: A modal overlay in a stack

- **WHEN** a modal `Overlay` with no scrim is a layer over a button of the page, and the page is pressed beside what the overlay holds
- **THEN** the button does not run

#### Scenario: A toast over a button

- **WHEN** a layer that is not modal holds a box with a fill over one button of the page and a word in no box over another, and each is
  pressed there
- **THEN** the first button does not run, and the second does

#### Scenario: Between the words of an open panel

- **WHEN** a field in a layer has its panel open and the keyboard, and the panel is pressed between two of its lines
- **THEN** the field keeps the keyboard, and what lies behind is not pressed

#### Scenario: The wheel under a carried item

- **WHEN** an item of a list that scrolls is carried by the pointer and the wheel is turned
- **THEN** the list under the item scrolls

#### Scenario: A dialog that is leaving

- **WHEN** a dialog has been closed and is still fading, and the page is pressed where one of its words is drawn
- **THEN** the page takes the press

#### Scenario: A header that paints once the page has scrolled

- **WHEN** a floating `Pinned` header whose scrolled look has a background is a layer over a page, and is pressed away from its words
- **THEN** the press reaches the page before it scrolls, and does not after

#### Scenario: A disabled button in a card

- **WHEN** a card that answers a press holds a disabled button, and the button's label is pressed
- **THEN** the card runs

#### Scenario: A selection past the end of a layer's words

- **WHEN** a selection is dragged from a word or an icon of a layer to a point beside its last word, over a text of the page
- **THEN** what is selected is the layer's

#### Scenario: A hint about an icon and a word

- **WHEN** a `Tooltip` around a `Row` with an icon, a gap and a word is in a layer, and the pointer goes from the icon to the word and rests
  between the two
- **THEN** the hint is shown all along

### Requirement: A press is the innermost control's under it

A press SHALL be that of the innermost control under it, on the web and on Photon, and no control around that one SHALL
run or be followed. A control is what takes a press of its own: an enabled `Pressable` with an `OnPressed`, a `Link` or a run
of text that links, a field, a code surface, a sheet surface and an input shape of a drawing that is a control. It SHALL
hold for a pointer, a tap, a key on the focused control and a reader's activation. A control that takes no press, disabled or
with nothing to run, SHALL leave it to the innermost control it stands in. A pressable whose content is one control is that
control, and both run (`screen-reader-parity`); one whose content is one `Link`, through whatever holds nothing else, SHALL
run when that link is followed, before the navigation, unless it is disabled. A run of text that links SHALL be followed
alone. What a panel hangs from is more than one thing, whether the panel is open or not, so a menu's trigger SHALL be pressed
alone. What is drawn behind a control SHALL have no part in its press. The pointer's shape over a control that takes no
press SHALL be that of the control that takes it there. A link or a field drawn in front of a control that is not around it, a
dialog's over the scrim that closes the dialog, SHALL take its own press and that control none. In a browser an element an app
writes by hand SHALL hear every click, as the DOM sends it, and a box the browser ticks, or a field that opens a chooser, SHALL
keep what the browser does with it, though a link holds it.

#### Scenario: A button at the end of a row

- **WHEN** a pressable row holds a text and a button, and the button is pressed, and then the text
- **THEN** the button runs alone, and then the row alone, on both targets

#### Scenario: A link in a card

- **WHEN** a pressable card holds a text and a link, and the link is pressed
- **THEN** the link is followed and the card does not run, on both targets

#### Scenario: A pressable around one link

- **WHEN** a pressable that closes a menu holds one link and nothing else, and the link is pressed or tapped, or either of
  the two is activated by Enter or by a reader
- **THEN** the pressable runs and the link is followed, on both targets, and nothing around the two runs

#### Scenario: A sentence that is all a link

- **WHEN** a pressable holds a text whose one run links, and the run is pressed
- **THEN** the link is followed and the pressable does not run, on both targets

#### Scenario: A button in a link

- **WHEN** a link holds a text and a button, and the button is pressed, and then the text
- **THEN** the button runs and the page stays, and then the link is followed, on both targets

#### Scenario: A field in a link or in a card

- **WHEN** a link or a pressable card holds a text and a field, and the field is pressed
- **THEN** the field has the caret, and nothing is followed or run, on both targets

#### Scenario: A disabled button in a link

- **WHEN** a link holds a text and a button that is disabled or has nothing to run, and the button is pressed
- **THEN** the link is followed, on both targets, as the row around such a button runs

#### Scenario: A disabled button over a link it is not in

- **WHEN** a disabled button is drawn over a link by a stack that holds both, and is pressed on Photon
- **THEN** nothing is followed

#### Scenario: The scrim of a dialog in a row

- **WHEN** a dialog or a bottom sheet that a press on its scrim closes is declared in a pressable row, a link or a column, and
  its scrim is pressed
- **THEN** it is told to close, and nothing is run or followed around it, on both targets

#### Scenario: A menu that is all a pressable holds

- **WHEN** a pressable holds a menu and nothing else, and the menu's trigger is pressed
- **THEN** the menu opens and the pressable does not run, on both targets

#### Scenario: A link in a dialog

- **WHEN** a dialog that a press on its scrim closes holds a link and a field, and the field is pressed, and then the link
- **THEN** the field has the caret, and then the link is followed, and the dialog is never told to close, on both targets

#### Scenario: A row over a page's field

- **WHEN** a pressable row that holds a text and a link is drawn over a field of the page, and the link is pressed, and then
  the text
- **THEN** the link is followed, and then the row runs, on both targets, and the field never has the caret

#### Scenario: A panel open in a link

- **WHEN** a link holds a text and an anchored panel that is open, and the panel is pressed, and then the text
- **THEN** nothing is followed, and then the link is, on both targets

### Requirement: One hit test answers every pointer on Photon

On Photon a press, a hover, the cursor, a wheel, a pan, a gesture, a request for a menu, an item that is carried and files that are
dropped SHALL find what they reach by the hit test the listeners are found by: what paints or answers under the pointer, or is a listener
that says it is `Opaque`, SHALL keep the pointer from everything painted before it, but for what it stands in. What a layout paints
nothing of SHALL let it through. The target a small control keeps beyond its box SHALL keep the press from what is drawn beside the
control, and not from what is drawn over some of it. A control a transform draws away from its place SHALL be found where it is drawn. A
floating header SHALL be a part of the view it is written in.

A panel that a press outside dismisses SHALL stay open at a press on its own ground, by a mouse, by a finger and by the tap the system
makes of a reader's activation, and SHALL close at one beside it and at Escape.

What an open anchored panel puts under itself to hear a press outside it SHALL keep a wheel, a hover and the cursor from the page too,
and a veil that only dims the page SHALL keep nothing from it.

An item that is carried SHALL land in what a press at the same point would reach. Where it was picked up from SHALL keep it from nothing,
and neither SHALL what hears a press outside the open panel it was picked up in. A list or a zone under a header that is drawn over it
SHALL take no drop there, and SHALL scroll while the item is held there.

#### Scenario: A word over a button, and a listener behind it

- **WHEN** a text, a box with a fill, a box with a border alone, a picture or a canvas with no handler is drawn over a button that stands
  in a listener, and the point is pressed, hovered and asked for its cursor
- **THEN** the button does not run, is not hovered and lends no cursor, and the listener hears nothing

#### Scenario: The gap of a row over a button

- **WHEN** an empty box, or a row with a gap between two words, is over a button, and the empty part is pressed
- **THEN** the button runs

#### Scenario: A sheet pressed on its title

- **WHEN** a `BottomSheet`, a `Dialog` or a `Drawer` that can be dismissed is open, and its title, its padding and the gap between two of
  its rows are pressed, by a mouse and by a finger
- **THEN** it stays open, and it closes at a press beside it and at Escape

#### Scenario: A panel that opens on hover and dims the page

- **WHEN** the pointer rests on an anchor whose panel opens on hover, with a veil painted over the page, and a button of the page is
  pressed
- **THEN** the panel stays open while the pointer is on the anchor, and the button runs

#### Scenario: A reader's double tap on a title

- **WHEN** a reader activates the title of an open sheet, which answers nothing, and the system taps its centre
- **THEN** the sheet stays open

#### Scenario: A label beside a small checkbox

- **WHEN** the target of a checkbox reaches over the label drawn beside it, and is pressed there
- **THEN** the checkbox runs, and it does not where a card is drawn over the checkbox and the label

#### Scenario: A hub over a chart

- **WHEN** a box with a fill is drawn over the middle of a canvas that follows the pointer, in a listener around the two, and the middle
  and then a point beside it are pressed
- **THEN** the canvas hears the second press alone, and the listener hears both

#### Scenario: An item let go on what covers a zone

- **WHEN** an item is carried over a zone or a list and let go where a box with a fill, a control, a zone of another group or an opaque
  listener stands over it, and then where a part of the zone's own content is
- **THEN** it is not taken, and then it is

#### Scenario: An item carried out of a menu

- **WHEN** an item in an open panel that a press outside dismisses is carried out of it and let go over a zone of the page
- **THEN** the zone takes it, and the panel is not dismissed

#### Scenario: An item held at a header

- **WHEN** an item of one list is held at the top of another, where a header is drawn over it in its scroll view
- **THEN** the list scrolls back
