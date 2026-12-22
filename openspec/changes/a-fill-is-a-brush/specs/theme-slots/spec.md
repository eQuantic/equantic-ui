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
