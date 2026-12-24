## ADDED Requirements

### Requirement: A part's look states its size, and what a state changes of its shape and size

A `PartStyle` MAY state `Width` and `Height`, and a `PartDiff` MAY state `CornerRadius`, `Shape` (a step of the
theme's shape scale, the corner winning over it), `Width` and `Height`. `PartStyle.ApplyTo` SHALL set each on the
box it answers, the step read from the theme in hand, and `PartStyle.Merge` and `PartDiff.Merge` SHALL lay each
member by member, except that a nearer `Shape` named without a `CornerRadius` drops the corners under it. Each SHALL have the type of the member of `BoxStyle` or `StyleDiff` it names, held by the mirror
test, and each SHALL cross to the browser.

#### Scenario: A handle's look

- **WHEN** `new PartStyle { Width = 16, Height = 16, Shape = ShapeScale.Full, Pressed = new PartDiff { Width = 28, Height = 28 } }.ApplyTo(new BoxStyle(), theme)`
- **THEN** the box is 16 by 16 with the theme's full corners, and its `Pressed` diff states a width and a height
  of 28

#### Scenario: A pressed shape by the theme's step

- **WHEN** a button's look states `Pressed = new PartDiff { Shape = ShapeScale.Small }` under a theme whose small
  step is 8
- **THEN** the box's `Pressed` diff states corners of 8, and under a theme laid over it with another small step,
  that step

#### Scenario: A nearer step over farther corners

- **WHEN** a pressed diff that names `Shape = ShapeScale.Small` and no corners is merged over one that states corners
  of 999
- **THEN** the merged diff states no corners and the step, so the pressed corners are the theme's small step

#### Scenario: A condition restates a size

- **WHEN** a look with `Width = 16` is merged under a look with `Width = 24`
- **THEN** the merged look's width is 24 and its pressed size is the one beneath

### Requirement: Material's buttons take their pressed shape from their tokens

Under `MaterialTheme`, a pressed button of every size SHALL be drawn with corners of the theme's small step, 8,
which is the `PressedContainerShape` token of the 32 and the 40 high buttons, gliding from its resting shape on
the geometry channel, on the web and on Photon.

#### Scenario: The 40 high button

- **WHEN** a `Button` of the default size is pressed under `MaterialTheme`
- **THEN** both targets draw its container with corners of 8, `CornerSmall`, where it rested at its ladder's
