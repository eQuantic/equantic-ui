## ADDED Requirements

### Requirement: A layer nothing of which reaches the surface takes no target

A renderer SHALL draw nothing of a layer scope when nothing the scope holds can reach a pixel of the surface: it SHALL
take no target or surface for it, nor for the layers inside it, and SHALL composite nothing of it. What a command can
reach SHALL be read conservatively from the command as recorded: its shape's bounds under its transform, widened by
its stroke's half, its shadow's blur and its edge's anti-aliasing (half a pixel at the transform's
average scale, and one device pixel), and cut by its clip; a masked layer SHALL reach no further
than its own rect. A layer part of which can reach the surface SHALL composite as before, and no pixel of any frame
SHALL change.

#### Scenario: A layer below the fold

- **WHEN** a window draws a frame whose group layer, masked layer, clipped-away layer or layer moved off by its
  transform lies entirely past its edge
- **THEN** the frame takes no target and runs no pass but the window's own

#### Scenario: A layer across the edge

- **WHEN** a layer lies past the edge but for its stroke, its shadow's blur, part of its last column or what its
  rotation brings in
- **THEN** it takes its target and composites as before

#### Scenario: The picture does not change

- **WHEN** the golden scene of layers across and past the edge is drawn by the Reference, Metal and Vulkan
- **THEN** each matches the golden that was drawn with no layer skipped
