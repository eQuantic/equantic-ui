# gestures Specification

## Purpose
What a continuous gesture does to the subtree it moves: where it rests, how it composes with what
the subtree draws, and where it ends.

## Requirements

### Requirement: A draggable's offset composes with its box's transform

A following `Draggable`'s resting offset and the offset of a gesture in progress SHALL compose with the
transform its child draws, its resting one and its states', as Photon composes them. On the web the
offset SHALL ride the individual `translate` property, on both producers and in the drag controller,
and its glide SHALL join the child's own transition list.

#### Scenario: An open row under the pointer

- **WHEN** a draggable rests at -80 over a box with `Transform = Scale(0.9)` and a hover that
  translates it up, and the pointer rests on it
- **THEN** Chromium computes `translate: -80px` with the hover's `transform`, so the row stays open

#### Scenario: A swipe that changes nothing

- **WHEN** a row is dragged and released without its `RestOffset` changing
- **THEN** the controller hands the surface back to its markup and it glides to its rest, where it
  used to stay where the finger left it

### Requirement: A normalized drag on the web measures against the box its rest is written in

On the web, a normalized `Draggable` SHALL divide the finger's travel, read in the space its offset
moves in, by the surface's untransformed box, the one a `translate` percentage resolves against, and
SHALL write its value back in that same box, so the surface stays under the finger from its rest. No
transform, the surface's own or an ancestor's, SHALL enter the division.

#### Scenario: A surface with a scale of its own

- **WHEN** a normalized `Draggable` that follows, 200 wide with a `scale(.5)` and a rest of 0.25, is dragged 14px and then 40px
- **THEN** in Chrome it moves 14px and then 40px from where it rested, with no jump, and a release reports 0.45

#### Scenario: A surface turned by its own transform

- **WHEN** a normalized horizontal `Draggable` 200 wide and 40 thick, turned 90° by its own transform, is dragged 40px sideways
- **THEN** in Chromium its offset is 40px, drawn 40px away, and a release reports 0.2, where it jumped to 1

#### Scenario: A surface under a turned ancestor

- **WHEN** the same `Draggable`, unturned, sits in a box turned 90° and is dragged 40px down the screen
- **THEN** in Chromium its offset is 40px, drawn 40px down the screen, and a release reports 0.2

### Requirement: A drag on the web leaves no text selected

Every pointer gesture on the web's gesture core (a sortable list, a draggable, a sheet dismissed by dragging)
SHALL clear the text selection its press started once the gesture arms, and SHALL keep any selection
from starting or growing until the gesture ends, when the page's own `user-select` SHALL be given back. A
press that never becomes a gesture SHALL leave the selection to the browser.

#### Scenario: A sortable item made of text

- **WHEN** a mouse drags a table's heading, a text with no press of its own, past another heading
- **THEN** the column moves, and no text of the page is selected

#### Scenario: A press that does not travel

- **WHEN** a mouse presses on text in a sortable item and releases it without travelling past the slop
- **THEN** whatever the browser selected stays selected

#### Scenario: Text outside any gesture

- **WHEN** a mouse drags across ordinary text after a gesture has ended
- **THEN** the text is selected as the browser selects it

#### Scenario: Two gestures at once

- **WHEN** two gestures are armed together, two fingers each carrying an item, and the first ends
- **THEN** no selection starts while the second is armed, and the page has its own `user-select` back
  once the second ends

### Requirement: A drag's click guard leaves with its click or its owner

On the web, the click a browser sends where an armed drag on the gesture core was released SHALL reach nothing under the pointer. The guard that stops it SHALL be owned by the controller that followed the drag. The guard SHALL go, timer and listener, when it stops that click, and at once when its controller lets go. Otherwise it SHALL go 50 ms after the release. No timer of it SHALL be left once its controller let go.

#### Scenario: The release's click

- **WHEN** a pointer drags a draggable past the slop and lifts, and the browser sends its click
- **THEN** the click presses nothing, and the guard goes with its timer

#### Scenario: The controller lets go right after a drag

- **WHEN** a pointer drags a draggable past the slop and lifts, and its controller is reset before any click
- **THEN** no timer of the guard is left, and a click afterwards is the page's

### Requirement: The browser's own drag takes no press a gesture follows

On the web, while a gesture of the gesture core follows a press, or an app's recognizer competes for the pointer, the browser
SHALL NOT start its own drag of a picture, a link or selected text under it, from the press on. An element whose markup says
`draggable="true"` SHALL keep that drag, and so SHALL a field, whose selected text is moved by it. A picture or a link no
gesture follows SHALL keep it too.

#### Scenario: A card grabbed by a picture

- **WHEN** a mouse presses on a picture inside a sortable card and moves past the third card, a pixel at a time
- **THEN** in chromium and in firefox the card is carried there, and the page hears no `pointercancel`

#### Scenario: A card grabbed by a link

- **WHEN** the same is done on a link inside the card
- **THEN** the card is carried, and the link is not followed

#### Scenario: Under an app's recognizer

- **WHEN** a mouse presses on a picture under a `RawGestureDetector` whose recognizer has not decided
- **THEN** the browser's drag does not start, and once that pointer has ended it is the browser's again

#### Scenario: Selected text in a field

- **WHEN** a field stands in a sheet that a drag dismisses, and a mouse drags the text selected in it
- **THEN** the browser moves the text, and the sheet stays

#### Scenario: Markup that asks for the browser's drag

- **WHEN** the picture says `draggable="true"`
- **THEN** the browser drags it, and the card stays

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
