## ADDED Requirements

### Requirement: A box's own blur is the browser's on both targets

A box that sets `BoxStyle.Blur` SHALL be drawn blurred by a Gaussian whose standard deviation is that many logical pixels, on
the web and on Photon. The blur SHALL take everything the box draws: its shadow, its background, its border and its children.
It SHALL run past the box's bounds, and SHALL be applied inside the box's transform, before the box's opacity and before what
clips the box, as CSS orders a `filter`. What stands past an edge of the surface SHALL cast its glow inside it. A box beside
an edge SHALL be blurred as it is away from one. The web SHALL
lower it to `filter: blur()`, and Photon SHALL draw the same pixels within 4 of a channel's 255. Photon MAY draw a deviation
past 375 device pixels as that one. A `Transition` of `StyleChannels.Filters` SHALL glide it.

#### Scenario: A disc 100 px wide

- **WHEN** a black disc 100 px wide on a white page has a blur of 4, 16 or 64 px, at a device scale of 1 or 2
- **THEN** every point Photon draws of the row through its middle is within 4 of what Chrome draws

#### Scenario: Two radii that shared a depth

- **WHEN** a box has a blur of 20 px and another one of 64 px
- **THEN** the second is blurred further than the first

#### Scenario: A box past the edge of the window

- **WHEN** a box with a blur of 64 px starts where the window ends
- **THEN** its glow is drawn in the window

#### Scenario: A box beside the edge of the window

- **WHEN** a box with a blur of 12 or 40 px stands in a corner of the window
- **THEN** each of its pixels is within 1 of what it is in the middle of the window

#### Scenario: A blurred box inside a box that clips

- **WHEN** a box with a blur stands inside a box that clips it
- **THEN** each pixel inside the clip is within 1 of what it is with no clip, and there is no glow outside

#### Scenario: A blurred box that is half transparent

- **WHEN** a box has a blur and an opacity of a half
- **THEN** each pixel is half of the blurred box's, over what is behind it
