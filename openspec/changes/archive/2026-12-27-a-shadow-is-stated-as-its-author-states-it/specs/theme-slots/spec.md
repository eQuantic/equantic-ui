## ADDED Requirements

### Requirement: A part's look states its shadows by role

`PartStyle.Shadows` and `PartDiff.Shadows` SHALL each hold a list of `ThemeShadow`, a shadow whose colour is a
`ThemeColor`, and `PartStyle.ApplyTo` SHALL resolve them against the theme and the variant the part is drawn in,
into the box's `Shadows` and into each state's. A `ShadowSpec` SHALL convert to a `ThemeShadow`. A look merged over
another SHALL replace its list whole. The mirror test SHALL hold `ThemeShadow` to `ShadowSpec` member by member, and
a part look SHALL cross to the browser with its shadows.

#### Scenario: A shadow that names a role

- **WHEN** a recipe states `Shadows = [new ThemeShadow(0, 0, 0, 1, ColorRole.BorderStrong) { Inner = true }]` and a
  theme laid over it answers `BorderStrong` with green
- **THEN** the part draws a green ring a pixel wide inside its edge, on the web and on Photon

#### Scenario: A state's list

- **WHEN** a recipe's `Focus` states two inner rings by role
- **THEN** the box's `Focus` diff holds the two as `ShadowSpec`s in the theme's colours, in the recipe's order

#### Scenario: A member the mirror lacks

- **WHEN** a member is added to `ShadowSpec` and none to `ThemeShadow`
- **THEN** `PartStyleMirrorTests` fails naming the member
