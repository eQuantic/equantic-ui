## ADDED Requirements

### Requirement: A part's look states its border by role

`PartStyle.Border` and `PartDiff.Border` SHALL each hold a `ThemeBorder`, a border whose sides' colours are
`ThemeColor`s, and `PartStyle.ApplyTo` SHALL resolve it against the theme and the variant the part is drawn in,
into the box's `Border` and into each state's. A `Border` SHALL convert to a `ThemeBorder`. A look merged over
another SHALL replace its border whole. A look that states no `Disabled` SHALL dim each side's colour by the
theme's disabled opacity. The mirror test SHALL hold `ThemeBorder` and `ThemeBorderSide` to `Border` and
`BorderSide` member by member, and a part look SHALL cross to the browser with its border.

#### Scenario: A recoloured role

- **WHEN** a theme wraps `PhotonTheme`, forwards its slots and answers `BorderStrong` with green
- **THEN** an outline button's border is green on the web and on Photon

#### Scenario: An app that widens the outline

- **WHEN** an app selects
  `theme.With(button: new ButtonTheme { Container = new() { Outline = new() { Border = new ThemeBorder(2, ColorRole.BorderStrong) } } })`
- **THEN** an outline button's border is 2 wide in the theme's `BorderStrong`, and its hover and its label are the
  recipe's

#### Scenario: Material's outline takes no room

- **WHEN** an outlined button is drawn under `MaterialTheme`
- **THEN** its border is 1 wide over the box, and its label stands where it stands with the border removed

#### Scenario: A member the mirror lacks

- **WHEN** a member is added to `BorderSide` and none to `ThemeBorderSide`
- **THEN** `PartStyleMirrorTests` fails naming the member
