# layout Delta

## MODIFIED Requirements

### Requirement: A flexible grid column holds its share

A `Grid` column of `GridTrack.Flex(weight, min)` SHALL be, on the web and on Photon, its weighted part of the width the
fixed and auto columns and the gaps leave, and never less than `min`, which is 0 unless stated. A column whose part is
less than its minimum SHALL be its minimum, and the other flexible columns SHALL share what is then left. Its items SHALL
NOT change it: an item wider than its column overflows it and widens no column. Where the minimums do not fit, the
columns SHALL overflow the grid. In a width with no bound a flexible column SHALL be its minimum on Photon. The web SHALL
write such a track as `minmax(<min>, Nfr)`, with `0` for no minimum, never as a bare `Nfr`, which CSS reads as
`minmax(auto, Nfr)`, a column never narrower than its items, and SHALL write weights under 1 in proportion, the least of
them as `1fr`, because CSS gives no column the rest where the weights it shares by add up to less than 1. A minimum that is negative or not finite SHALL be refused.

#### Scenario: An item wider than its share

- **WHEN** a grid 400 wide with a gap of 10 has four `GridTrack.Flex()` columns and an item 300 wide in its first
- **THEN** every column is 92.5 wide, on the web as on Photon, and the item overflows the first

#### Scenario: What the web writes

- **WHEN** a grid of `[GridTrack.Flex(1), GridTrack.Flex(3), GridTrack.Fixed(240)]` is lowered for the web
- **THEN** its template is `minmax(0, 1fr) minmax(0, 3fr) 240px`, from either web lowering

#### Scenario: A share under the minimum

- **WHEN** a grid 300 wide with no gap has the columns `GridTrack.Flex(1, 200)`, `GridTrack.Flex(1)` and `GridTrack.Flex(1, 60)`
- **THEN** they are 200, 40 and 60 wide, on the web as on Photon

#### Scenario: Weights under 1 beside a held column

- **WHEN** a grid 300 wide with no gap has the columns `GridTrack.Flex(0.5f, 64)`, `GridTrack.Flex(0.3f, 64)` and `GridTrack.Flex(0.2f, 64)`
- **THEN** they are 147.5, 88.5 and 64 wide, on the web as on Photon, and leave nothing of the grid empty

#### Scenario: Minimums that do not fit

- **WHEN** a grid 100 wide with no gap has the columns `GridTrack.Fixed(80)` and `GridTrack.Flex(1, 64)`
- **THEN** they are 80 and 64 wide, and the second ends 44 past the grid

#### Scenario: A minimum that is no width

- **WHEN** an app asks for `GridTrack.Flex(1, -1)`
- **THEN** it is refused where it is written, in C# and in the browser
