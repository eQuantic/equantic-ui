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

#### Scenario: Material's outline takes no room

- **WHEN** an outlined button is drawn under `MaterialTheme`
- **THEN** its border is 1 wide over the box, and its label stands where it stands with the border removed

#### Scenario: A member the mirror lacks

- **WHEN** a member is added to `BorderSide` and none to `ThemeBorderSide`
- **THEN** `PartStyleMirrorTests` fails naming the member

## MODIFIED Requirements

### Requirement: A part of a component states its whole look in one value

A slot SHALL state a part of a component as a `PartStyle`: its padding, fill, ink, border, shape, elevation,
opacity, the type and the icon size of what it holds, its transition, and what a hover, a focus, a press and the
disabled condition change, each of those four a `PartDiff`. Every member SHALL be optional. `PartStyle.Merge`
SHALL lay one look over another member by member, a diff merged member by member in turn, and a look that names a
`Shape` and no `CornerRadius` SHALL drop the corners of the look beneath it, as one that names a role and no type
drops the type. `PartStyle.ApplyTo`
SHALL answer the box it is given with every member the look states laid over it and every member it leaves null
kept, on the web and on Photon alike, since it runs before either realizer. Every member of `PartStyle` and of
`PartDiff` that names a member of `BoxStyle`, `ContentStyle` or `StyleDiff` SHALL have that member's type, a
colour as a `ThemeColor`, a fill (`Brush`) as a `ThemeBrush`, a `Border` as a `ThemeBorder` and a diff as a `PartDiff`, and every member of those three that a part look does not
carry SHALL be listed with its reason.

#### Scenario: A look laid over a box

- **WHEN** `new PartStyle { Border = new ThemeBorder(2, ColorRole.Border), Elevation = 1 }.ApplyTo(new BoxStyle { Height = 44,
  Border = new Border(1, c) }, theme)`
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

### Requirement: A button's kinds are recipes of its slot

`ButtonTheme.Container` SHALL state the look of a button's container in each variant as a `VariantStyles`: one
`PartStyle` per value of `Variant`, and `All`, laid under each. Laid over another table, the nearest layer SHALL win
whole: a variant is read from the upper layer's own member, then its `All`, then the lower layer's own member, then its
`All`. A `Button` SHALL draw the look its slot states
for its variant and SHALL decide no part of its look by its variant itself. A member a theme's slot leaves null
SHALL be `ButtonTheme.Default`'s, which states the SDK's own ten recipes in roles of the theme. A button's own
`style` SHALL be laid over the theme's slot member by member, so a style that states one variant's whole look
draws that button as another kind.

#### Scenario: A thicker outline

- **WHEN** an app selects `theme.With(button: new ButtonTheme { Container = new() { Outline = new() {
  Border = new ThemeBorder(2, ColorRole.BorderStrong) } } })`
- **THEN** an outline button's border is 2 wide in the theme's `BorderStrong`, and every other variant is drawn as
  before

#### Scenario: A member for every kind beats a recipe's member for one

- **WHEN** a theme's slot states a padding of 12 in `All` and `ButtonTheme.Default` states 6 for `Link`
- **THEN** a link button is padded by 12

#### Scenario: A kind drawn another way

- **WHEN** a theme's slot states `Ghost` with a fill and no hover fill
- **THEN** a ghost button is filled at rest, where the component alone decided it has none

#### Scenario: The design system's own theme

- **WHEN** a button of every variant, size and density is lowered and laid out under `PhotonTheme`
- **THEN** the web's markup and Photon's commands are byte for byte what they were before the recipes

#### Scenario: The label's type for every kind

- **WHEN** a theme's slot states `All` with a type of weight 700
- **THEN** the label of a button of every variant is set at weight 700, at the size its ladder gives
