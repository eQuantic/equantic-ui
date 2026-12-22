## ADDED Requirements

### Requirement: A draw shades only the pixels its command can reach

The shared renderer SHALL hand every draw it encodes for a display-list command the device pixels that command can
paint, and a GPU command list SHALL shade no pixel outside them. That rectangle SHALL be at least the one
`DisplayList` reads for its layers: the command's shape under its transform, widened by its stroke's half, its
shadow's blur and its edge's anti-aliasing, and cut by its clip. It SHALL be rounded outward to whole pixels and cut
to the surface. A command that reaches no pixel of the surface SHALL NOT be drawn, a command whose reach is not a
number SHALL be drawn over the whole surface, and the Reference backend SHALL be unchanged. Bounding a draw SHALL move
no pixel: the goldens SHALL be byte for byte what they were.

#### Scenario: A small fill on a large surface

- **WHEN** a fill of a 4 by 4 square at (8, 8) is drawn on a surface of 2560 by 1600
- **THEN** the draw carries a scissor that contains that square and is no larger than 8 pixels on a side, not the
  surface

#### Scenario: A command wholly outside the surface

- **WHEN** a fill whose rectangle lies below a surface's last row is drawn
- **THEN** the renderer asks the device for no draw of it

#### Scenario: A command that reaches everything stays whole

- **WHEN** a fill of the whole surface, and a fill whose clip has an edge that is not a number, are drawn
- **THEN** each draw carries a scissor that is the whole surface

#### Scenario: A shadow's blur is inside its scissor

- **WHEN** a shadow of blur 16 under a box is drawn
- **THEN** its scissor contains the box widened by the blur on every side, cut to the surface

#### Scenario: A frame on a GPU backend

- **WHEN** the goldens are drawn on Metal and on Vulkan
- **THEN** every pixel is what it was before the draws were bounded

#### Scenario: What the bound costs a surface

- **WHEN** a thousand fills of a 4 by 4 square are drawn on 2560 by 1600 and on 640 by 400
- **THEN** the larger takes about what the smaller takes, on Metal and on Vulkan
