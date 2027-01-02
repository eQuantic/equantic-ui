## MODIFIED Requirements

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

## ADDED Requirements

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
