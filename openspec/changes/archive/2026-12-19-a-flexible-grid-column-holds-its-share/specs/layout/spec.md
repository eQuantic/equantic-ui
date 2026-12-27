## ADDED Requirements

### Requirement: A flexible grid column holds its share

A `Grid` column of `GridTrack.Flex(weight)` SHALL be, on the web and on Photon, its weighted part of the width the
fixed and auto columns and the gaps leave, whatever its items ask for: an item wider than its column overflows it and
widens no column. The web SHALL write such a track as `minmax(0, Nfr)`, never as a bare `Nfr`, which CSS reads as
`minmax(auto, Nfr)`, a column never narrower than its items.

#### Scenario: An item wider than its share

- **WHEN** a grid 400 wide with a gap of 10 has four `GridTrack.Flex()` columns and an item 300 wide in its first
- **THEN** every column is 92.5 wide, on the web as on Photon, and the item overflows the first

#### Scenario: What the web writes

- **WHEN** a grid of `[GridTrack.Flex(1), GridTrack.Flex(3), GridTrack.Fixed(240)]` is lowered for the web
- **THEN** its template is `minmax(0, 1fr) minmax(0, 3fr) 240px`, from either web lowering
