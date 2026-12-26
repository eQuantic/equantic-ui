# hit-targets Specification Delta

## ADDED Requirements

### Requirement: What draws takes the pointer where it is drawn, and what draws nothing gives it up

A layer of a `Stack` SHALL be no target where it draws nothing: a press, a hover, a wheel and a file that is dropped beside what the
layer draws SHALL reach what is under the layer, whether the layer stands by itself or in a `Positioned`, and as wide as it is. What a
layer holds SHALL take the pointer where it stands: a box that paints, a control, a field, a canvas, a listener that is hit there and
a scroll view. So SHALL a modal `Overlay`, over the whole window, and a `Pinned` header from the moment its scrolled look paints. On
the web a `Box` that paints nothing and holds something still takes the pointer over the whole of it (#3004).

On the web a text, an icon, a picture, a drawing and a canvas SHALL take the pointer over the box they are laid out in, whatever they
stand in, so a press on one SHALL NOT reach what lies behind it. A text that a column stretches is as wide as the column. Those a
control holds SHALL be the control's, past its edge and over another control it holds too, and those of a disabled control SHALL give
the press to what is around the control. Those of a layer the page is used through SHALL let it through. The text of a layer SHALL
be selected as any other, and a selection that began in it SHALL NOT leave it for what lies behind while the pointer is held.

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

- **WHEN** on the web a word, an icon or a picture is drawn over a button of the page, in a `Row` that paints nothing, and is pressed
- **THEN** the button does not run

#### Scenario: A word of a card over a button the card holds

- **WHEN** a card that answers a press holds a button and, over it, a word in a layer of the same `Stack`, and the word is pressed
- **THEN** the card runs, and the button does not

#### Scenario: A modal overlay in a stack

- **WHEN** a modal `Overlay` with no scrim is a layer over a button of the page, and the page is pressed beside what the overlay holds
- **THEN** the button does not run

#### Scenario: A header that paints once the page has scrolled

- **WHEN** a floating `Pinned` header whose scrolled look has a background is a layer over a page, and is pressed away from its words
- **THEN** the press reaches the page before it scrolls, and does not after

#### Scenario: A disabled button in a card

- **WHEN** a card that answers a press holds a disabled button, and the button's label is pressed
- **THEN** the card runs

#### Scenario: A selection past the end of a layer's words

- **WHEN** a selection is dragged from a word of a layer to a point beside its last word, over a text of the page
- **THEN** what is selected is the layer's
