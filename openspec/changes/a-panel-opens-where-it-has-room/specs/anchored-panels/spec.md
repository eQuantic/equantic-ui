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

## ADDED Requirements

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
- **THEN** it stands under the anchor, and on the web the space between them still holds the pointer

#### Scenario: What holds the anchor scrolls

- **WHEN** an open panel under its anchor no longer fits there once the page scrolled
- **THEN** it stands over the anchor, with no other render

### Requirement: A panel with no room for it scrolls what it holds

An open `Anchored` panel that fits on neither side of its anchor SHALL take the side with more room, the one its placement
names when they are equal, and SHALL be as tall as that room. The box that draws it SHALL keep its border, its corners
and its shadow and SHALL scroll what it holds, and a panel that draws no box SHALL scroll whole. A row past its edge
SHALL take no press. Where the anchor takes more of the window than that side leaves, the panel SHALL stand over the
anchor instead, against the window's edge on the side its placement names. A panel placed again SHALL keep how far it was
scrolled.

#### Scenario: A list longer than both sides

- **WHEN** a list of twelve rows of 40 opens from an anchor that spans 120 to 160 in a window 400 tall
- **THEN** it stands from 164 to 392, its last row is reached by scrolling it, and the page does not scroll

#### Scenario: A person who does not point

- **WHEN** a panel cut to its room on Photon holds nothing that takes the keyboard
- **THEN** it takes the keyboard itself, and the keys scroll it

#### Scenario: An anchor that leaves no side

- **WHEN** a panel 200 tall opens from an anchor that spans 40 to 360 in a window 400 tall
- **THEN** it keeps its height and stands from 192 with `BottomStart`, and from 8 with `TopStart`

### Requirement: An open list shows the option the keyboard is on

An open `Anchored` panel that is a menu or a listbox and is cut to its room SHALL show the option its `ActiveIndex` names
when it opens and when that option changes, moving what it holds by no more than it takes. While the option stays the
same, the list SHALL stay where a person scrolled it. The page SHALL NOT scroll.

#### Scenario: The arrows pass the last option in sight

- **WHEN** the arrow moves the keyboard to an option under the foot of a list cut to its room
- **THEN** the list scrolls until that option's foot is at its own, on the web and on Photon

#### Scenario: A select opened on a late option

- **WHEN** a select whose picked option is the tenth of twelve opens with room for five
- **THEN** the tenth is in sight

#### Scenario: The wheel

- **WHEN** a person scrolls the list with the wheel and the page renders again with the same option
- **THEN** the list stays where they left it
