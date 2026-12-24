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
