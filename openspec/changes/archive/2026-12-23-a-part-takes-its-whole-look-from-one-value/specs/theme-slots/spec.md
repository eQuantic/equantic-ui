## ADDED Requirements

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
colour as a `ThemeColor` and a diff as a `PartDiff`, and every member of those three that a part look does not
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

### Requirement: A slot's colour names a role of the theme or states a token

A colour of a part look SHALL be a `ThemeColor`: a `ColorToken` of its own, a role of the theme named by a
`ColorRole`, or none. A role SHALL be either a colour `IAppTheme` answers by a property, or a member of the
`VariantColors` of a variant, the one the part is drawn in unless the colour names another. A `ThemeColor` MAY be
taken at an opacity and MAY be laid over another, which SHALL composite it over that colour leg by leg. It SHALL
be resolved to a `ColorToken` when the component builds, from the theme in effect there, so that no node carries
one. `ColorRole` SHALL have a member for every `ColorToken` property of `IAppTheme` and for every member of
`VariantColors`, and no other.

#### Scenario: A theme that answers no Button slot

- **WHEN** a theme answers `Colors(Variant.Primary)` with a green fill and no `Button` slot, and a page draws
  `Button("Save")` under it
- **THEN** the button is filled with that green, on the web and on Photon

#### Scenario: A theme that recolours a role

- **WHEN** a theme wraps `PhotonTheme`, forwards its slots and answers `BorderStrong` with green
- **THEN** an outline button's border is green

#### Scenario: A role at an opacity over another

- **WHEN** `ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)` is resolved for `Variant.Primary` under a
  theme whose primary fill is `#6750A4` and whose ink on it is `#FFFFFF`
- **THEN** it answers the colour of white at 0.08 composited over `#6750A4`, in the light leg and in the dark
  leg each from its own legs

#### Scenario: A role the theme gains

- **WHEN** `IAppTheme` gains a property of type `ColorToken` and `ColorRole` no member of its name
- **THEN** a test fails naming the property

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

- **WHEN** an app selects `theme.With(button: new ButtonTheme { Container = new() { Outline = new() { BorderWidth = 2 } } })`
- **THEN** an outline button's border is 2 wide and keeps the theme's border colour, and every other variant is
  drawn as before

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

### Requirement: A disabled part takes its recipe's look, or the theme's disabled opacity

A part look that states `Disabled` SHALL be drawn, while its component is disabled, with that diff laid over its
look at rest and with no hover, focus or pressed look. A part look that states none SHALL be drawn with its
fill, its ink and its outline's colour each at `IAppTheme.DisabledOpacity`.

#### Scenario: A theme with its own disabled opacity

- **WHEN** a theme answers a `DisabledOpacity` of 0.45 and no `Button` slot, and a disabled primary button is
  drawn under it
- **THEN** its fill and its ink are the theme's primary fill and ink at 0.45

#### Scenario: A kind with no container stays without one

- **WHEN** a recipe states no fill and a `Disabled` diff that states an ink alone
- **THEN** the disabled button has no fill

### Requirement: Material's buttons are drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the
filled button for `Variant.Primary`, the filled tonal button for `Variant.Secondary`, the outlined button for
`Variant.Outline` and the text button for `Variant.Ghost` and `Variant.Link`, and the elevated button as
`MaterialButtons.Elevated`, a style a button is handed. Each recipe SHALL be complete: laid over
`ButtonTheme.Default` it SHALL draw what it draws alone.

#### Scenario: A filled button under the pointer

- **WHEN** a primary button is drawn hovered under `MaterialTheme`
- **THEN** its fill is the ink on primary at 0.08 composited over primary, and its elevation is level 1

#### Scenario: A disabled filled button

- **WHEN** a disabled primary button is drawn under `MaterialTheme`
- **THEN** its fill is `OnSurface` at 0.1, its label `OnSurfaceVariant` at 0.38, and its elevation level 0

#### Scenario: An outlined button

- **WHEN** an outline button is drawn under `MaterialTheme`
- **THEN** it has no fill, its outline is 1dp of `OutlineVariant` and its label `OnSurfaceVariant`

#### Scenario: The elevated button

- **WHEN** a page draws `Button("Save", style: MaterialButtons.Elevated)` under `MaterialTheme`, at rest and
  hovered
- **THEN** its fill is `SurfaceContainerLow`, its label primary, its elevation level 1 at rest and level 2
  hovered, whatever variant the button names

#### Scenario: A theme from a seed

- **WHEN** the same buttons are drawn under `MaterialTheme.FromSeed(seed)`
- **THEN** each takes the roles derived from the seed, since no recipe holds a colour of its own

### Requirement: A part look crosses to the browser

Every member of a `PartStyle`, a `PartDiff` and a `VariantStyles` a slot states SHALL cross to the browser in the
theme the server writes into the shell, under its camel-cased name, a colour as the token it states or as the
role it names with its opacity and what it is laid over. The browser SHALL resolve a part look as the server
does. A slot that is its record's `Default` SHALL be written as the marker `"default"`, which the browser SHALL
read as that default, so that a theme that answers it and a theme that answers none stay told apart. A colour that
holds another SHALL cross a typed boundary and come back equal, its opacity as the single it is.

#### Scenario: A role crosses as a role

- **WHEN** the server's theme states a button's outline colour as `ColorRole.BorderStrong`, and the page's theme
  is spread in the browser with another `BorderStrong`
- **THEN** an outline button the browser renders again takes the new colour

#### Scenario: The first build in the browser

- **WHEN** a page of buttons of every variant is rendered on the server under `MaterialTheme` and built again in
  the browser
- **THEN** the browser's first build writes the classes the server wrote

## MODIFIED Requirements

### Requirement: A theme is built from another with a slot laid over its own

`theme.With(…)` SHALL return a theme whose every slot it is given is laid over the wrapped theme's, member
by member: a member the given slot names SHALL win, a member it leaves null SHALL be the wrapped theme's,
and a member holding a slot record, a part look or a table of them SHALL merge the same way. Every other member
of the wrapped theme SHALL be forwarded, the interface's defaults included, and a further `With` SHALL keep the
slots already laid over. Every slot record SHALL carry `Merge(under, over)`, the member-wise merge `With` uses,
in C# and in its TypeScript twin.

#### Scenario: A theme from Photon with its own button

- **WHEN** an app selects `PhotonTheme.Instance.With(button: new ButtonTheme { MinWidth = 88 })`
- **THEN** its buttons never shrink below 88, and every other member answers what `PhotonTheme` answers

#### Scenario: One member of a slot the design system fills

- **WHEN** an app selects `MaterialTheme.Instance.With(button: new ButtonTheme { MinWidth = 88 })`
- **THEN** its buttons never shrink below 88, and keep Material 3's recipes, its label's type and its ladder

#### Scenario: One member of one variant's look

- **WHEN** an app selects `MaterialTheme.Instance.With(button: new ButtonTheme { Container = new() { Primary = new() { Elevation = 2 } } })`
- **THEN** a primary button rests at elevation 2 and keeps Material 3's fill, ink, states and disabled look

### Requirement: A shipped theme leaves a role's colour to the component

`PhotonTheme` and `MaterialTheme` SHALL state no colour in a slot that copies one of their own roles, in any
record a slot holds: a member typed `ColorToken` SHALL stay null, so the component reads the role itself, and a
member typed `ThemeColor` SHALL name the role, so it is read where the component builds. A theme built from them
that recolours the role SHALL recolour the component either way.

#### Scenario: A decorator recolours a role

- **WHEN** a theme wraps `PhotonTheme`, forwards its slots, and answers `TextMuted` with green
- **THEN** an unselected tab's label, a calendar's weekday names and an empty state's icon are green

#### Scenario: No slot copies a role

- **WHEN** every colour of every slot `With` takes, and of every part look and table a slot holds, is read under
  `PhotonTheme` and `MaterialTheme`
- **THEN** none of them is a token equal to one of the theme's roles
