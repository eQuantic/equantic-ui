## MODIFIED Requirements

### Requirement: A positioned child that fills spans the stack its flow sized

A `Stack` SHALL be sized by its flow children before its positioned children are measured. A positioned child that fills an axis it is anchored on SHALL span that axis between its anchors, on both targets, also when the stack sizes from its content. The axis it spans SHALL be decided by the stack, whatever the stack's own parent left open. A child anchored at both edges of an axis SHALL be offered the room between them whatever the child is, a component, a scroller, a canvas or a theme as well as a box: what fills SHALL stop at the far anchor, a scroller that states no size on that axis SHALL take the room, and what has a size of its own SHALL keep it. What else hugs SHALL be its content's height between a top and a bottom, where the stack has the height for it, a component that builds it included, and a room smaller than that SHALL take nothing from it. On Photon a stack SHALL measure an anchored child once in a pass: a `LayoutBuilder` that is that child, as written or built by a component, a theme or a moving value, SHALL be told the room between the anchors and no other, whatever builds the anchors, and SHALL NOT run again in a frame that changes neither.

#### Scenario: An action behind a row

- **WHEN** a `Stack` that fills a 400dp width holds `Positioned(Box { Width = 96, Height = Fill }, top: 0, bottom: 0, end: 0)` and a box 78dp tall in its flow
- **THEN** the stack is 78dp tall, and Photon places the action at x = 304, 96 x 78, as the web's absolute box spans its grid

#### Scenario: Through a component

- **WHEN** the positioned child is built by a component
- **THEN** it spans the stack's height in the same way

#### Scenario: A swipeable row

- **WHEN** a `SwipeableRow` holds a row 78dp tall, under a box that hugs its height
- **THEN** its action is 78dp tall on Photon, as on the web

#### Scenario: Any child between two anchors

- **WHEN** a component that builds a box filling both axes is positioned at `top: 12, start: 12, end: 30, bottom: 72` in a stack 400 by 721
- **THEN** it stands at 12, 12 and is 358 by 637 on both targets, and so is a filling scroller, a canvas or a theme there, and on Photon an animated builder and an adaptive node

#### Scenario: A hugging column between two anchors

- **WHEN** a hugging `Column` of boxes 10, 12 and 10 tall, the middle one in a `Flexible`, is positioned at `top: 4, bottom: 6` in a stack 78 tall by its content, or at `top: 40, bottom: 40` in one fixed at 100
- **THEN** it is 32 tall on both targets, as written or built by a component

#### Scenario: A builder inside a component between two anchors

- **WHEN** a component that builds a `LayoutBuilder` is positioned at `top: 10, start: 0, bottom: 10` in a stack 400 by 600, by a component of its own or not, and four frames are drawn
- **THEN** Photon runs the builder once, with a room 400 by 580

#### Scenario: A scroller that states no height

- **WHEN** a scroll view that states no height, over content 20 tall, is positioned at `top: 12, bottom: 18` in a stack 160
  tall
- **THEN** it is 130 tall on both targets, and over content 300 tall it is 130 tall too
