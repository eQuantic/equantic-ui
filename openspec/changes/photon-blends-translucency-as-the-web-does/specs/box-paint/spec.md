## MODIFIED Requirements

### Requirement: A vector tile is painted at its opacity, its tint answering currentColor

A `DrawingPattern` SHALL paint at its `Opacity` as one composited picture, so overlapping shapes inside it do not
double-blend. The shapes the artwork leaves as `currentColor` SHALL take its tint, or the theme's `TextPrimary` when it
has none.

#### Scenario: Half opacity

- **WHEN** an opaque white tile at `Opacity = 0.5f` is drawn over a black background
- **THEN** on Photon each pixel is 128, half the encoded value, as the web draws it (#1953), and the web writes the
  tile's shapes inside one group at `opacity='0.5'`

### Requirement: Cura's azulejo is held by one golden both targets are compared with

The azulejo SHALL be written in C# with the vocabulary alone: a `DrawingPattern` over a 58 × 58 `VectorDrawing` of two
2 dp bands, a centre circle of radius 5.1265 and four corner circles of radius 26.658, under an `OpacityMask`. One image per
scene, written by Photon's Reference backend, SHALL be the golden: Photon SHALL match it within 2/255 per channel,
and the web, served and drawn by Chrome in CI, SHALL match it within the tolerances the design records. Cura's dark
slabs SHALL be scenes of their own, compared across targets as the hero is, since both targets blend translucency
alike (#1953).

#### Scenario: The fade's probe

- **WHEN** a white box under each mask kind is drawn on a transparent ground at a device scale of 2 by Photon and by
  Chrome from the served sample
- **THEN** both alpha channels are within 2/255 of the golden at every pixel

#### Scenario: The hero's field

- **WHEN** the hero's field is drawn over the page's cream by both targets
- **THEN** both match the golden within 4/255 per channel at 99% of pixels and within the recorded edge bound at
  any, and a mask written at 60% instead of 70% on either target fails the comparison

#### Scenario: The dark slabs

- **WHEN** the caregivers' quote, the pre-registration and the final call are each drawn on the page's cream by both
  targets
- **THEN** each matches its golden within 4/255 per channel at 99% of pixels and within the recorded slab edge bound
  at any, where the goldens Photon drew blending in linear light were up to 55/255 from Chrome, 7% to 29% of the
  pixels beyond 4/255

