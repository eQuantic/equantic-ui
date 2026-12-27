# box-layout Specification

## Purpose
What a box keeps between its edge and its child, its padding and its border, and how tall what fills
it is, the same on the web and on Photon.

## Requirements

### Requirement: A box keeps its child inside its border

A box SHALL lay its child inside its padding and its border, on every side the border is drawn on, on
both targets, and a box that hugs its child SHALL count both in its size.

#### Scenario: A border on every side

- **WHEN** a box with a 4dp padding and a 2dp border hugs a 10dp square
- **THEN** the square stands 6dp in from the box's top and start, and the box is 22dp square

#### Scenario: A border on one side

- **WHEN** a box with a 4dp padding and a 3dp border drawn on its start alone hugs a 10dp square
- **THEN** the square stands 7dp in from the start and 4dp from the top, and the box is 21 by 18

### Requirement: What fills a box is as tall as the box's bounds make it

A child that fills the height of a box SHALL be as tall as the box between its padding and its border, on both targets, where
the box states a least height, a greatest one or both, and no height of its own. What fills that child SHALL be as tall as the
child, however many boxes down. A child that states no height SHALL keep the height of what it holds, at the box's top. A child
that is as wide as what it holds SHALL stay so.

#### Scenario: A least height

- **WHEN** a box 240 wide states a least height of 60 and holds a row that fills it, which centres a drawing 24 tall
- **THEN** the row is 60 tall and the drawing stands from 18 to 42

#### Scenario: A box in between

- **WHEN** the box holds a box that fills its height, and that one holds the row
- **THEN** the drawing stands from 18 to 42

#### Scenario: A greatest height over a scroller

- **WHEN** a box states a greatest height of 100 and holds a box that fills its height, which holds a scroll view of 300
- **THEN** the scroll view is 100 tall and scrolls the other 200

#### Scenario: Content taller than the least height

- **WHEN** the row holds a drawing 90 tall
- **THEN** the box and the row are 90 tall

#### Scenario: A child that hugs

- **WHEN** the row in the box of 60 states no height
- **THEN** the row is 24 tall, at the top of the box

#### Scenario: Arms of different widths

- **WHEN** the box holds an adaptive node whose arms fill its height, one that fills the width, one that states none and a button
- **THEN** the first two are as wide as the box and the button as wide as what it holds, whichever the window shows

#### Scenario: Arms of different heights

- **WHEN** the box of 60 holds an adaptive node with an arm that fills its height and one 24 tall that states none
- **THEN** the first is 60 tall and the second 24, at the top of the box, in the page as it is sent and once it hydrates

#### Scenario: Arms that do not fill, under a greatest height

- **WHEN** a box states a greatest height of 100 and holds an adaptive node with an arm that fills it, and beside that one a button,
  a box as tall as the window, or a box that cuts 400 and states a greatest height of 300
- **THEN** the button is as wide as the box and as tall as what it holds, and either box is 100 tall, in the page as it is sent and
  once it hydrates

#### Scenario: Arms that do not fill, where nothing caps them

- **WHEN** a box fills one of 80, states a least height of 60, and holds an arm that fills it beside one that cuts 300
- **THEN** the arm that cuts is 300 tall, in the page as it is sent and once it hydrates

#### Scenario: A layer that is an arm

- **WHEN** the box of 60 holds an adaptive node with an overlay for a narrow window and an arm that fills the box for a wide one
- **THEN** the overlay covers a narrow window, in the page as it is sent and once it hydrates
