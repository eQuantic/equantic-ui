## REMOVED Requirements

### Requirement: A box's inset highlight is its padding box's top row on both targets

**Reason**: `BoxStyle.InsetHighlight` goes (#2482). The highlight is one inner shadow among the ones a design
language states, and a member for one of them left every other unsayable.

**Migration**: `InsetHighlight = c` is `Shadows = [new ShadowSpec(0, 1, 0, 0, c) { Inner = true }]`. The requirement
"An inner shadow is painted inside the box's border alone" holds the same pixels.

## ADDED Requirements

### Requirement: A shadow's numbers mean the same on every target

A `ShadowSpec` SHALL state its offset on both axes, its blur, its spread, its colour and whether it is inside the
box, and every realizer SHALL draw it by one definition. The offsets are physical: a positive `OffsetX` casts to
the right and a positive `OffsetY` down, whatever the reading direction. The blur SHALL be a Gaussian whose standard
deviation is half the blur, and a blur of zero a sharp edge. The spread SHALL move the shape's straight edges
outward for an outer shadow and inward for an inner one, and its corners by the same amount, a corner whose radius
is below the spread taking the spread multiplied by `1 + (r - 1)³`, `r` being the radius over the spread, so that a
square corner stays square. Photon's shadow SHALL be within 0.02 of full coverage of that Gaussian at every pixel.

#### Scenario: Photon's blur is the Gaussian's

- **WHEN** an outer shadow of blur 8 is drawn by the Reference backend around a box of 80 by 48 with a corner
  radius of 0, 4, 12 or 24, and the box's coverage is blurred numerically by a Gaussian of standard deviation 4
- **THEN** no pixel of the two differs by more than 0.02 of full coverage

#### Scenario: The corner of a blurred square

- **WHEN** an outer shadow of blur 16 and no offset is drawn around a square-cornered box
- **THEN** the pixel diagonally outside the box's corner carries between 0.20 and 0.25 of the shadow's alpha, on
  Photon as in a browser, where a function of the distance to the edge alone gives near a half

#### Scenario: A spread keeps a square corner square

- **WHEN** a square-cornered box casts `new ShadowSpec(0, 0, 0, 10, black)`
- **THEN** the pixel 9 right and 9 down of its bottom right corner is black on both targets

#### Scenario: A spread wider than a corner

- **WHEN** a box with a corner radius of 10 casts a shadow of spread 20
- **THEN** the shadow's corner radius is 27.5 on both targets

#### Scenario: A shadow cast sideways

- **WHEN** a box casts `new ShadowSpec(-6, 0, 16, 0, c)` on a page that reads right to left
- **THEN** the shadow lies to the left of the box on both targets

### Requirement: A box's shadows are one list, the first on top

A box SHALL have one list of shadows: its own `Shadows` in the order written, then the list of its `Elevation`.
Every realizer SHALL paint the first of the list on top of the ones after it. The web SHALL write the list as one
`box-shadow`, an inner shadow as `inset`, and Photon SHALL paint each kind from its last to its first.

#### Scenario: Two rings

- **WHEN** a box with no fill sets `Shadows = [new ShadowSpec(0, 0, 0, 10, red), new ShadowSpec(0, 0, 0, 20, blue)]`
- **THEN** the pixel 5 out of its edge is red and the pixel 15 out is blue, in a browser and on Photon

#### Scenario: A ring over a level

- **WHEN** a box at elevation 3 sets `Shadows = [new ShadowSpec(0, 0, 0, 1, ring)]`
- **THEN** the ring's pixels are `ring` alone, the level's shadow under them, on both targets

### Requirement: An outer shadow is painted outside its box alone

An outer shadow SHALL be painted outside the box's edge and never under the box, on every target, so that a box
with no fill or a translucent one shows what is behind it and not its own shadow.

#### Scenario: A box with no fill

- **WHEN** a box with no fill casts `new ShadowSpec(0, 0, 0, 10, black)` over a white page
- **THEN** the pixel at the box's centre is white on both targets

#### Scenario: A translucent box

- **WHEN** a box filled with white at half alpha casts a shadow of blur 16 and an offset of 8 down over a blue page
- **THEN** the pixel at the box's centre is white over blue at half alpha, with nothing of the shadow in it, on both
  targets

### Requirement: An inner shadow is painted inside the box's border alone

A shadow whose `Inner` is set SHALL take the shape of the box inside the room its border takes, SHALL be painted
inside that shape only, over every layer of the box's fill and under its border, and SHALL stay inside the shape's
rounded corners. With no blur it SHALL be crisp at a fraction of a pixel.

#### Scenario: The highlight a glossy button carries

- **WHEN** a box with a fill, a corner radius of 8 and `Shadows = [new ShadowSpec(0, 1, 0, 0, white) { Inner = true }]`
  is drawn
- **THEN** its top row is white, the row below is the fill, and the pixel at its corner, outside the rounded
  corner, is the page behind it, on both targets

#### Scenario: Inside a border

- **WHEN** a box with a 3 dp border in red sets `Shadows = [new ShadowSpec(0, 0, 0, 4, black) { Inner = true }]`
- **THEN** from its edge inward a row holds 3 red pixels, 4 black ones, then the fill, on both targets

#### Scenario: The web

- **WHEN** either box is lowered on the web
- **THEN** its `box-shadow` carries the layer with `inset`, after the outer layers

### Requirement: An elevation level is the list of shadows its theme states

`IAppTheme.Elevation(level)` SHALL answer the list of shadows of that level, the first on top, and an empty list
for a level that casts none. `PhotonTheme` SHALL answer one shadow a level, its own. `MaterialTheme` SHALL answer
Material's two, the ambient shadow over the key one, with the numbers of Google's published elevation. The list
SHALL reach the browser with the theme.

#### Scenario: Material's third level

- **WHEN** `MaterialTheme.Instance.Elevation(3)` is read
- **THEN** it holds an ambient shadow of offset 4 down, blur 8 and spread 3, and a key shadow of offset 1 down and
  blur 3, in that order

#### Scenario: Photon's own

- **WHEN** `PhotonTheme.Instance.Elevation(3)` is read
- **THEN** it holds one shadow, of offset 6 down, blur 16 and spread -2

#### Scenario: No level

- **WHEN** a theme is asked for level 0
- **THEN** it answers an empty list, and a box at that level draws no shadow of its level

#### Scenario: A card on the web

- **WHEN** a card at elevation 3 is served under `MaterialTheme` and opened in a browser
- **THEN** its computed `box-shadow` lists the two layers of the level

### Requirement: The authors' shadows are drawn alike on both targets

A shadow list written from a design language's own values SHALL be drawn alike on the web and on Photon, each
scene held by one golden both targets are compared with and by a pixel assertion beside it.

#### Scenario: Polaris's button

- **WHEN** a box sets the three inner shadows of Polaris's `shadow-button`
  (`0 -1 0 0 #b5b5b5`, `0 0 0 1 rgba(0, 0, 0, 0.1)`, `0 0.5 0 1.5 #FFF`)
- **THEN** both targets draw the same rim: the row inside its bottom edge is `#b5b5b5`, which the list's first
  layer paints over the ring

#### Scenario: Polaris's hovered primary button

- **WHEN** a box sets the five shadows of `shadow-button-primary-hover`, four inner and one outer, in one list
- **THEN** both targets draw the four inside the box and the one outside it

#### Scenario: Ant Design's drawer

- **WHEN** a panel at the end of the window sets `-6 0 16 0`, `-3 0 6 -4` and `-9 0 28 8` at 0.08, 0.12 and 0.05
- **THEN** both targets shade the window to the panel's left and nothing to its right

#### Scenario: Cura's stamp

- **WHEN** a box sets `Shadows = [new ShadowSpec(0, 0, 0, 5, white) { Inner = true }, new ShadowSpec(0, 0, 0, 6.5f, green) { Inner = true }]`
- **THEN** both targets draw 5 pixels of white inside its edge, then a ring of green a pixel and a half wide

### Requirement: A shadow no target could draw alike is refused where it is written

`BoxStyle.Shadows` and `StyleDiff.Shadows` SHALL refuse a shadow whose blur is below zero, naming the member, since
a browser drops the whole list for it and Photon would draw the rest.

#### Scenario: A negative blur

- **WHEN** a `BoxStyle` is written with `Shadows = [new ShadowSpec(0, 2, -1, 0, c)]`
- **THEN** the construction throws an `ArgumentOutOfRangeException` naming `Shadows`
