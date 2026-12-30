## ADDED Requirements

### Requirement: A node reports when its child is on screen

An `InView` SHALL report its child as on screen when the part of the child's area that shows is at least its `Threshold`,
and SHALL report each transition once. With a `Threshold` of 0 any part that shows SHALL count. The room of a child SHALL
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
