## MODIFIED Requirements

### Requirement: A fill's edges land on whole device pixels on Photon

Photon SHALL paint an axis-aligned fill with each edge on the nearest whole device pixel under its transform, half a pixel rounding up, as a browser snaps a box's background. An axis-aligned clip SHALL land on whole device pixels the same way, as a browser snaps an overflow clip. Two fills that share an edge on a fractional device pixel SHALL NOT let the one behind show through the one in front. A fill under a transform that turns or skews it, and a disc, SHALL be painted where they are. A fill's corners SHALL keep their antialiasing, and a fill thinner than a pixel SHALL keep one pixel.

A loop's scale is a transform of the paint: a fill and a clip under it SHALL land on the device pixels they land on without it, and SHALL be scaled from there without landing on pixels again, as a browser applies a CSS transform to a box it has snapped.

#### Scenario: A swipeable row's action behind its surface, at 2.625 device pixels a dp

- **WHEN** a red action and a white surface, both 78 dp tall from the same top, are painted at 2.625 device pixels a dp
- **THEN** the pixel row at 204.75 px, which both edges cut, holds none of the action's red

#### Scenario: A closed swipeable row at 2.625 device pixels a dp

- **WHEN** a closed `SwipeableRow` 78 dp tall, whose box clips its action and its surface, is painted at 2.625 device pixels a dp
- **THEN** the pixel row its bottom edge cuts, over the action, holds none of the action's red

#### Scenario: A centred line at a half pixel

- **WHEN** a line's exact centre puts its left edge at 130.5 at one device pixel a dp
- **THEN** its fill's edge is painted at 131, and its layout keeps 130.5

#### Scenario: A round dot that pulses

- **WHEN** a dot 20 dp wide, a box with fully round corners that also clips, is scaled from 1 to 1.5 by a loop
- **THEN** in every frame its fill and its clip are as wide as they are tall, at the size the curve gives, about one centre

#### Scenario: A round box that rests on a half pixel

- **WHEN** a box 20 px wide with fully round corners is laid out at 50.5 px and nothing scales it
- **THEN** it is painted from 51 to 71, as any other box is, and a loop that scales it moves it about 61
