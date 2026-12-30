## ADDED Requirements

### Requirement: A box's border is one value of four sides

`BoxStyle.Border` SHALL be a `Border` of four `BorderSide`s, start, top, end and bottom, each a width, a colour and
a line, the start and the end following the reading direction. A border SHALL be written as one side for all, as
some sides by `Border.Only`, or as four. A width below zero SHALL be refused where it is written. Every realizer
SHALL draw each side in its own width, colour and line.

#### Scenario: Fluent's input

- **WHEN** a box with a corner radius of 4 sets `Border = new Border(stroke, stroke, stroke, accessible)`, each side
  1 wide
- **THEN** both targets draw its start, top and end sides in `stroke` and its bottom side in `accessible`

#### Scenario: A rule under a header

- **WHEN** a box sets `Border = Border.Only(BorderSides.Bottom, 1, c)`
- **THEN** both targets draw one line along its bottom edge, and the web writes a width for that side alone

#### Scenario: A page that reads right to left

- **WHEN** a box sets `Border = Border.Only(BorderSides.Start, 4, accent)` on a page that reads right to left
- **THEN** both targets draw the bar along its right edge

#### Scenario: A negative width

- **WHEN** `new Border(-1, c)` is written
- **THEN** it throws an `ArgumentOutOfRangeException` naming the width

### Requirement: A border's corners are shaped as its sides' widths say

A border SHALL fill the band between the box's rounded rectangle and the one inside it, whose edges are inset by
each side's width and whose corners keep the box's radius less the two widths that meet there, one on each axis,
never below zero. Two sides of different widths SHALL meet in a corner that changes width smoothly, and a side
that meets no side SHALL run out to nothing around the corner, on every target.

#### Scenario: A side alone on a rounded box

- **WHEN** a box with a corner radius of 20 sets `Border = Border.Only(BorderSides.Bottom, 6, black)`
- **THEN** the pixel 10 above its bottom edge and 4 in from its left edge is black on both targets, and the pixel 8
  above its bottom edge at its middle is not

#### Scenario: Two widths

- **WHEN** a box with a corner radius of 24 has a top side of 8 and an end side of 16
- **THEN** the inner edge of the corner between them is an ellipse's arc, 8 across and 16 down, on both targets

#### Scenario: A width beyond the radius

- **WHEN** a box with a corner radius of 4 sets a border of 8 on every side
- **THEN** its inner corners are square on both targets

### Requirement: Two colours meet on the line between the corners

Where two sides of different colours meet, the border SHALL change colour on the straight line from the box's
corner to the corner of the shape inside the border, whatever the two widths and whatever the radius, a pixel on
the line a mix of the two, on every target.

#### Scenario: Equal widths on a square box

- **WHEN** a square-cornered box has a border of 16 in red on its top and green on its end
- **THEN** the pixel 4 below its top edge and 12 in from its end is red, the pixel 12 below and 4 in is green, on
  both targets

#### Scenario: Unequal widths

- **WHEN** the top side is 8 and the end side 24
- **THEN** the pixel 2 below the top edge and 18 in from the end is red, and the pixel 6 below and 6 in is green, on
  both targets

#### Scenario: A rounded corner

- **WHEN** the box has a corner radius of 24 and a border of 16
- **THEN** the middle of the band is green at 44 degrees from the horizontal and red at 55, on both targets

### Requirement: A dashed and a dotted line follow one rule

A side whose line is `BorderLine.Dashed` SHALL be drawn as square-ended dashes and one whose line is
`BorderLine.Dotted` as dots one width across, square up to 3 wide and round above. Photon SHALL draw the lengths
measured in the browser: for a dashed side below 3 wide, dashes of three widths and gaps of two; from 3 up, dashes of
two widths and gaps of one; for a dotted side, gaps of one width. The widths that choose between these, and between
square and round dots, SHALL be device pixels, as the measured browser chooses them. A side of a square-cornered box,
and each side of a border whose sides differ, SHALL begin and end on a whole dash, the gaps of dashes and of round dots
taking up what its length leaves; a side too short for two dashes and the gap between them SHALL be drawn whole.
Along such a side square dots SHALL stay one width apart, so that none of them reads grey, and what the length leaves
SHALL be taken at its ends, as the measured browser takes it. A border with four sides alike on a rounded box SHALL
carry one pattern around its centre line, closed on itself. The web SHALL write the side's
line and leave its lengths to the browser.

#### Scenario: A dashed side of 1

- **WHEN** a square-cornered box 300 wide sets `Border = new Border(1, black, BorderLine.Dashed)` at scale 1
- **THEN** Photon draws runs of 3 pixels and gaps of 2 along its top side, beginning and ending on a run, each
  within a pixel of what the measured browser draws

#### Scenario: A dashed side of 4

- **WHEN** the same box's border is 4 wide
- **THEN** Photon draws runs of 8 pixels and gaps of 4

#### Scenario: A dashed side of 2 at scale 2

- **WHEN** the same box's border is 2 wide and dashed, at scale 2
- **THEN** Photon draws runs of 8 device pixels and gaps of 4

#### Scenario: A dotted side of 3

- **WHEN** the same box's border is `BorderLine.Dotted` and 3 wide
- **THEN** Photon draws square dots 3 pixels across, 3 pixels apart

#### Scenario: A dotted side of 1 whose length leaves a pixel

- **WHEN** a square-cornered box 40 wide sets a dotted border 1 wide, at scale 1
- **THEN** every pixel of its top side is black or white, the first two black and then every other one, as the
  measured browser draws it

#### Scenario: A dotted side of 6

- **WHEN** the same box's border is `BorderLine.Dotted` and 6 wide
- **THEN** Photon draws round dots 6 pixels across

#### Scenario: Around a corner

- **WHEN** a box with a corner radius of 12 sets a dashed border
- **THEN** the dashes follow the corner's curve on both targets

### Requirement: A border says where it sits against the box's edge

`Border.Align` SHALL place a border inside the box's edge (the default), centred on it or outside it, and
`Border.Overlay` SHALL draw it over the box and its content. The box's corner radius SHALL be its edge's wherever
the border sits, and a square corner SHALL stay square. An aligned or overlaid border whose sides differ in width,
colour or line SHALL be refused where it is written, naming the member. A border that is inside and no overlay
SHALL be drawn under the box's content, and every other over it.

#### Scenario: Outside

- **WHEN** a box with a corner radius of 12 sets `Border = new Border(4, black) { Align = BorderAlign.Outside }`
- **THEN** the four pixels outside its edge are black and the pixel inside its edge is not, the border's outer
  corner rounded at 16, on both targets

#### Scenario: Centred

- **WHEN** the same border is `BorderAlign.Center`
- **THEN** two pixels on each side of the box's edge are black on both targets

#### Scenario: An overlay over content

- **WHEN** a box with no padding and `Border = new Border(2, black) { Overlay = true }` holds an image that fills it
- **THEN** the two pixels inside the box's edge are black, over the image, on both targets

#### Scenario: Sides that differ

- **WHEN** `Border.Only(BorderSides.Bottom, 2, c) with { Overlay = true }` is written
- **THEN** it throws an `ArgumentException` naming `Overlay`
