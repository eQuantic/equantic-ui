## ADDED Requirements

### Requirement: A part look's fill is a brush whose colours name roles

`PartStyle.Background` and `PartDiff.Background` SHALL be a `ThemeBrush`: a brush whose colours are `ThemeColor`s.
A `ThemeColor`, a `ColorRole`, a `ColorToken` and a `Brush` SHALL each convert to one. `ThemeBrush.Of(shape,
colors)` SHALL be the shape with the colours it states, in the order `Brush.Colors` lists them, taken from the
given `ThemeColor`s, and SHALL refuse a count that is not the shape's. `Resolve(theme, variant)` SHALL answer the
`Brush` a box takes, each colour resolved against the theme in hand, and no brush when the look states none.
`PartStyle.ApplyTo` SHALL lay it over the box's `Background`, and SHALL dim it with `WithOpacity` where it dims a
colour. No node SHALL hold a `ThemeBrush`, and a `Brush` SHALL hold tokens alone.

#### Scenario: The lines written before

- **WHEN** a recipe states `Background = ColorRole.Base`, or `ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)`,
  or a `ColorToken`, or `ThemeColor.None`
- **THEN** each compiles as it did when `Background` was a `ThemeColor`, resolves to the same colour, and is written
  into the theme's JSON as the same bytes

#### Scenario: A gradient of two roles follows the theme

- **WHEN** a recipe states `ThemeBrush.Of(Brush.Linear(GradientDirection.ToRight, a, b), ColorRole.Base,
  ColorRole.Pressed)` and is applied under a theme that wraps another and recolours `Colors(Primary)`
- **THEN** the box's fill is a linear gradient from the wrapping theme's `Base` to its `Pressed`

#### Scenario: A theme's own gradient

- **WHEN** a theme's slot states `Background = Brush.Linear(GradientDirection.ToRight, brandA, brandB)`
- **THEN** every part drawn with that look is filled with that gradient, on the web and on Photon

#### Scenario: The mirror

- **WHEN** `PartStyleMirrorTests` reads `BoxStyle.Background` and `StyleDiff.Background`
- **THEN** it holds `PartStyle.Background` and `PartDiff.Background` to `ThemeBrush`, and its baseline holds no line
  for a gradient, a glow or patterns

## MODIFIED Requirements

### Requirement: A part of a component states its whole look in one value

A slot SHALL state a part of a component as a `PartStyle`: its padding, fill, ink, outline, shape, elevation,
opacity, the type and the icon size of what it holds, its transition, and what a hover, a focus, a press and the
disabled condition change, each of those four a `PartDiff`. Every member SHALL be optional. `PartStyle.Merge`
SHALL lay one look over another member by member, a diff merged member by member in turn, and a look that names a
`Shape` and no `CornerRadius` SHALL drop the corners of the look beneath it, as one that names a role and no type
drops the type. `PartStyle.ApplyTo`
SHALL answer the box it is given with every member the look states laid over it and every member it leaves null
kept, on the web and on Photon alike, since it runs before either realizer. Every member of `PartStyle` and of
`PartDiff` that names a member of `BoxStyle`, `ContentStyle` or `StyleDiff` SHALL have that member's type, a
colour as a `ThemeColor`, a fill (`Brush`) as a `ThemeBrush` and a diff as a `PartDiff`, and every member of those three that a part look does not
carry SHALL be listed with its reason.

#### Scenario: A look laid over a box

- **WHEN** `new PartStyle { BorderWidth = 2, Elevation = 1 }.ApplyTo(new BoxStyle { Height = 44, BorderWidth = 1 }, theme)`
- **THEN** the box is 44 tall, its border 2 wide and its elevation 1

#### Scenario: A look laid over another restates only what differs

- **WHEN** `new PartStyle { Hover = new PartDiff { Elevation = 3 } }` is merged over a look whose hover states a
  fill
- **THEN** the merged look's hover states that fill and an elevation of 3

#### Scenario: A nearer step of the shape scale

- **WHEN** `new PartStyle { Shape = ShapeScale.Full }` is merged over a look whose `CornerRadius` is 4
- **THEN** the part is drawn with the theme's full corners

#### Scenario: A style member the part look has not heard of

- **WHEN** a member is added to `BoxStyle` or to `StyleDiff` and to neither the part look nor the list of what it
  leaves out
- **THEN** the mirror test fails naming the member
