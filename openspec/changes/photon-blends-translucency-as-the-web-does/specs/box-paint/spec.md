## MODIFIED Requirements

### Requirement: A vector tile is painted at its opacity, its tint answering currentColor

A `DrawingPattern` SHALL paint at its `Opacity` as one composited picture, so overlapping shapes inside it do not
double-blend. The shapes the artwork leaves as `currentColor` SHALL take its tint, or the theme's `TextPrimary` when it
has none.

#### Scenario: Half opacity

- **WHEN** an opaque white tile at `Opacity = 0.5f` is drawn over a black background
- **THEN** on Photon each pixel is 128, half the encoded value, as the web draws it (#1953), and the web writes the
  tile's shapes inside one group at `opacity='0.5'`
