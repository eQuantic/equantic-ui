## MODIFIED Requirements

### Requirement: A node reports when its child is on screen

An `InView` SHALL report its child as on screen when the part of the child's area that shows is at least its `Threshold`,
and SHALL report each transition once. A child SHALL be taken for not on screen until it is, so one that mounts off screen
SHALL report nothing, and what was last reported SHALL stand while the child becomes another node. With a `Threshold` of 0 any
part that shows SHALL count, and a child that only touches what it is seen through SHALL NOT. A child that shows whole SHALL
reach a `Threshold` of 1. A child with no area SHALL be on screen where it stands, the edge included, whatever the `Threshold`
is. A child SHALL be seen where it is drawn, through its own transform and every one around it, and one that draws no box of
its own SHALL be what is drawn inside it. A `Threshold` under 0, over 1 or NaN SHALL be refused where it is written. The room of a child SHALL
be the window, and no more than any scroll view around the child, and each of them and the child SHALL be measured at the
size it is laid out at. A child larger than
its room SHALL be asked for that part of the most of itself the room can show, on each axis, so one taller than its room
SHALL count once it fills that part of the room's height, whatever part of the room's width it takes. A child that fits its
room SHALL be asked for its own part. A box that clips its content and does not scroll it SHALL leave the room as it is.
The answer SHALL follow the child's size, the size of each scroll view around it, the window's size and the `Threshold` as
each changes, and a change that leaves the answer as it was SHALL report nothing.

#### Scenario: A child that fits

- **WHEN** a child 200 tall enters a window 600 tall under an `InView` with a `Threshold` of 0.5, on the web and on Photon
- **THEN** it is not on screen with 90 of its pixels showing, and is with 110

#### Scenario: A child taller than two windows

- **WHEN** a child 1800 tall and 400 wide is scrolled through a window 1000 wide and 600 tall under an `InView` with a
  `Threshold` of 0.5, on the web and on Photon
- **THEN** it is not on screen with 290 pixels of it showing and is with 310, and scrolled to its end it is reported gone
  once, when less than half of the window shows it

#### Scenario: A threshold of one

- **WHEN** the same child is under a `Threshold` of 1
- **THEN** it is on screen when it fills the window

#### Scenario: A picture that loads

- **WHEN** a child is on screen and a picture in it loads and makes it 1800 tall, with 350 of its pixels in a window of 600
- **THEN** nothing is reported, and it is reported gone once when it fills less than half of the window

#### Scenario: An entrance around it

- **WHEN** a child 1800 tall is mounted under a `Threshold` of 1 inside an entrance that draws it smaller, at nothing or
  turned, and the entrance ends
- **THEN** it is on screen when it fills the window

#### Scenario: A window that is resized

- **WHEN** a child 1800 tall starts at 600 in a window 600 tall, and the window is made 1000 tall
- **THEN** it is not on screen with the 400 pixels that show, and is once 520 of them do

#### Scenario: A list in the page

- **WHEN** a child 900 tall is scrolled in a scroll view 300 tall
- **THEN** it is not on screen with 140 of its pixels showing, and is with 160

#### Scenario: A card in a list half out of the window

- **WHEN** a card 60 tall stands first in a scroll view 100 tall of which the window shows 30, under a `Threshold` of 0.8
- **THEN** it is not on screen, since half of it shows and its list has room for all of it

#### Scenario: A child that mounts off screen

- **WHEN** an `InView` mounts with its child under the window, on the web and on Photon
- **THEN** nothing is reported, `true` is reported once when it comes into the window, and `false` once when it leaves

#### Scenario: A child that becomes another node

- **WHEN** a child that was reported on screen becomes another node, there and then out of the window
- **THEN** nothing is reported the first time, and `false` once the second

#### Scenario: A section under one that fills the window

- **WHEN** a child starts where the window ends, under a `Threshold` of 0
- **THEN** nothing is reported until a part of it shows

#### Scenario: A mark at the end of a list

- **WHEN** a child with no height stands after the last row of a list
- **THEN** it is on screen once the list is scrolled to it, at any `Threshold`, and not while the list hides it

#### Scenario: A child drawn beside the window

- **WHEN** a transform draws a child out of the window that its layout is in, and is then taken away
- **THEN** nothing is reported before it is taken away, and `true` once after

#### Scenario: A child with no box of its own

- **WHEN** the child is another `InView` or an adaptive node, and a window crosses the width at which the node draws another arm
- **THEN** each is on screen as what is drawn inside it is, and another arm in the same place reports nothing

#### Scenario: A component inside that draws itself alone

- **WHEN** a component under an `InView` draws itself again as another element, with nothing around it drawn, and is scrolled away
- **THEN** `false` is reported once

#### Scenario: A percentage for a threshold

- **WHEN** an `InView` is written with a `Threshold` of 50
- **THEN** it is refused with the reason, and every other `InView` reports as it would
