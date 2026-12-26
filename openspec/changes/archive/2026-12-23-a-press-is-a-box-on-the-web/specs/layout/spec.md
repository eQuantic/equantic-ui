## ADDED Requirements

### Requirement: A press takes the room of what it holds

A `Pressable` SHALL be laid out as a box on every target: a parent that hugs it SHALL be as tall as what the press holds, and
a `Positioned` around it SHALL put what it holds at the offsets it was given, at each of the four edges, whatever its height
and whatever the page's own text size. It SHALL keep the width of what it holds where its parent does not stretch it. A
`Pressable` that holds one control and nothing else, through what draws no box or through another such press, SHALL be as wide
as that control there, so the room beside the control presses nothing, and one around a control that fills its width SHALL let
it fill. On the web two of these are still not so, in a parent that is a plain block. A press around one control shorter than a
line of text takes that line's height, and stands off a bottom edge by the difference. A press around a box that holds a control
and more is as wide as its parent.

#### Scenario: At each edge of a stack

- **WHEN** a press around a 16 by 16 icon, a 40 by 40 box, or a line of text 18 tall is placed at 10 from the top or the
  bottom and 20 from the start or the end
- **THEN** in chromium and in firefox what it holds stands 10 and 20 from those edges, as on Photon

#### Scenario: In a box

- **WHEN** a `Box` with no height holds a press around a 40 by 40 box
- **THEN** it is 40 tall on both targets, and the press is 40 wide

#### Scenario: Around another control

- **WHEN** a `Box` 200 wide holds a press whose content is a `Button` 40 by 40
- **THEN** the box is 40 tall, the press is 40 wide, and a click beside the button presses nothing

#### Scenario: Around a control that fills

- **WHEN** a `Box` 200 wide holds a press whose content is a `Button` with `Expand`
- **THEN** the button is 200 wide
