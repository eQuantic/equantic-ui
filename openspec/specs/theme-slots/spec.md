# theme-slots Specification

## Purpose
What makes a component look like itself is the theme's to say. A theme answers a slot per component
family (`docs/ELEMENT-TREE-PLAN.md` section 3.10), each a record of data whose members are all optional,
and a component resolves every value it draws from its slot, the theme's control ladder and its own
default, in that order, on the web and on Photon alike. The slots cross to the browser with the rest of
the theme, so a page keeps them after it hydrates.

## Requirements

### Requirement: A component resolves its look from the theme's slots in one order

Each value a sized control draws SHALL resolve, the first that answers winning, from its family's slot
in the theme, then the theme's `Controls` slot, then the component's default, and a value that varies
by density SHALL be read at the context's density at every step. A slot SHALL be data only, every
member optional, and a theme that answers no slot SHALL draw every control as before.

#### Scenario: A theme changes the medium height

- **WHEN** an app's theme answers a `Controls` slot whose medium height is 52 comfortable and 44 compact
- **THEN** every medium control is that tall at that density, on the web and on Photon

#### Scenario: The design system's own theme

- **WHEN** a page renders under `PhotonTheme`
- **THEN** it renders byte for byte as it did before the slots, since its slots are the ladder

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

### Requirement: Every member of the theme reaches the browser

The theme's JSON SHALL carry every member of `IAppTheme`: each slot member by member when the theme
answers it, and the code palette, every kind's colour. A member of the interface with no key in it
SHALL fail the build.

#### Scenario: A theme with its own code palette

- **WHEN** a theme overrides `Code` and a code block renders again in the browser
- **THEN** it is coloured by that palette, as the server and Photon colour it

### Requirement: The form controls read their family's slot

`IAppTheme` SHALL answer five slots that answer null by default:
- `IconButton`, which styles the IconButton;
- `Input`, which styles TextInput, SearchField, Select and TimePicker;
- `SelectionControls`, which styles Checkbox, RadioGroup, Switch and Slider;
- `Segmented`, which styles SegmentedControl and Stepper;
- `Chip`, which styles the Chip.

Every member of each slot SHALL be nullable data. Each component SHALL resolve every value of its look in the order of the theme slots:
- its family's slot first;
- then, for a number of the control ladder, the theme's `Controls`;
- then the slot record's `Default`, and where the record has none, the component's own default.

A value that varies by density SHALL be read at `context.Density` at every step.

#### Scenario: A slot reaches the web's lowering

- **WHEN** a page under `PhotonTheme.Instance.With(selectionControls: new SelectionControlsTheme { Checkbox = new() { Rest = new() { Box = new() { Width = 30, Height = 30 } } } })` holds a `Checkbox`
- **THEN** the checkbox's box lowers 30 wide and 30 tall on the web

#### Scenario: A slot reaches Photon's layout

- **WHEN** the same page is laid out on Photon
- **THEN** the checkbox's box is laid out 30 by 30

#### Scenario: A member left null is the component's own

- **WHEN** a theme answers `SelectionControls` with only the checkbox's box sized
- **THEN** the checkbox's border and corner are the ones it draws with no slot

#### Scenario: The density picks its side

- **WHEN** the checkbox's `Rest` states a box of 30 and its `Compact` a box of 24, and the page is compact
- **THEN** the checkbox's box is 24 by 24

### Requirement: The SDK's themes fill the form control slots

`PhotonTheme` SHALL answer the five form control slots with the values its components drew before the slots existed, so that every pinned output stays byte for byte. `MaterialTheme` SHALL answer them from Material 3's component specifications.

#### Scenario: Photon draws what it drew

- **WHEN** the transpiled pins, the parity fixture and the realizers' goldens are produced under `PhotonTheme`
- **THEN** they are byte for byte what they were before the slots

#### Scenario: Material draws its own text field

- **WHEN** a `TextInput` is lowered under `MaterialTheme`
- **THEN** its container is 56dp tall and its outline is 1dp, and 2dp while focused

### Requirement: The form control slots cross to the browser

Every member a form control slot names SHALL cross to the browser in the theme the server writes into the shell, under its camel-cased name. The browser SHALL read the slot in the same order as the server.

#### Scenario: A slot member crosses

- **WHEN** the server's theme answers `Chip` with `Container = new() { All = new() { Padding = EdgeInsets.Symmetric(20, 0) } }`
- **THEN** the theme the browser builds answers `chip.container.all.padding` as 20 on each side, and a chip the browser renders again is padded by 20

### Requirement: The surfaces, menus, notices, progress and cards read their theme slots

The Dialog, the BottomSheet and the Drawer SHALL read `IAppTheme.Modal`, the Popover, the Menu and the
Tooltip `IAppTheme.Menu`, the Toast, the Banner and the cookie consent card `IAppTheme.Notice`, the
ProgressBar, PullToRefresh and the Skeleton `IAppTheme.Progress`, and the Card `IAppTheme.Card`, in the
slot order, on the web and on Photon. A member a slot leaves null SHALL be the component's own value.

#### Scenario: A value in a family's slot

- **WHEN** a theme's slot names a dialog's maximum width, a popover's padding, a toast's dot, a bar's
  height or a card's border
- **THEN** the web's lowering writes it and Photon's layout places it, and under `PhotonTheme` neither
  does

#### Scenario: A colour a role gives

- **WHEN** a theme recolours `TextPrimary` over `PhotonTheme`
- **THEN** a Tooltip's fill and a Toast's fill take the new colour, because `PhotonTheme` and
  `MaterialTheme` leave null every slot colour that one of the theme's roles already gives

#### Scenario: Material 3

- **WHEN** a Card is drawn under `MaterialTheme`
- **THEN** its corner is Material 3's medium one, 12dp

### Requirement: Navigation and collections read their family's slot

Tabs, BottomNavigation, NavigationRail, AppBar, Breadcrumb, Pagination and PageIndicator SHALL read
the theme's `Navigation` slot; ListItem, List, Divider, Accordion and SwipeableRow its `List` slot;
Table and DataTable its `Table` slot; Badge, Avatar and EmptyState its `Badge` slot; Calendar and
DatePicker its `Calendar` slot. Each value SHALL resolve from the slot, then the component's default,
and a theme that answers none of them SHALL draw every one of these components as before.

#### Scenario: A theme with taller tabs

- **WHEN** an app's theme answers a `Navigation` slot whose tab height is 60
- **THEN** its tab strips are 60 tall, on the web and on Photon

#### Scenario: Material 3's navigation bar

- **WHEN** a page renders a BottomNavigation under `MaterialTheme`
- **THEN** the bar is 80 tall and each destination's indicator 64 by 32, as Material 3 specifies

#### Scenario: The design system's own theme

- **WHEN** a page renders these components under `PhotonTheme`
- **THEN** it renders byte for byte as it did before their slots

### Requirement: A document reads its own style ahead of the theme's

A Markdown SHALL resolve each member of its style from its own `Style`, then the theme's `Markdown`
slot, then its default, member by member, so a document that names one member keeps the theme's for
the rest.

#### Scenario: A document that names its gap

- **WHEN** the theme's `Markdown` slot names a block gap of 23 and a table radius of 17, and a
  Markdown's own `Style` names a block gap of 31
- **THEN** its blocks are 31 apart and its tables keep the radius of 17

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

- **WHEN** a theme's slot states `All` with a type of 14 on 20 at weight 700
- **THEN** the label of a button of every variant and every size is set in that type, whole, since a kind's look
  that states a type states it ahead of the size's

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

### Requirement: A part's look states its size, and what a state changes of its shape and size

A `PartStyle` MAY state `Width` and `Height`, and a `PartDiff` MAY state `CornerRadius`, `Shape` (a step of the
theme's shape scale, the corner winning over it), `Width` and `Height`. `PartStyle.ApplyTo` SHALL set each on the
box it answers, the step read from the theme in hand, and `PartStyle.Merge` and `PartDiff.Merge` SHALL lay each
member by member, except that a nearer `Shape` named without a `CornerRadius` drops the corners under it. Each SHALL have the type of the member of `BoxStyle` or `StyleDiff` it names, held by the mirror
test, and each SHALL cross to the browser.

#### Scenario: A handle's look

- **WHEN** `new PartStyle { Width = 16, Height = 16, Shape = ShapeScale.Full, Pressed = new PartDiff { Width = 28, Height = 28 } }.ApplyTo(new BoxStyle(), theme)`
- **THEN** the box is 16 by 16 with the theme's full corners, and its `Pressed` diff states a width and a height
  of 28

#### Scenario: A pressed shape by the theme's step

- **WHEN** a button's look states `Pressed = new PartDiff { Shape = ShapeScale.Small }` under a theme whose small
  step is 8
- **THEN** the box's `Pressed` diff states corners of 8, and under a theme laid over it with another small step,
  that step

#### Scenario: A nearer step over farther corners

- **WHEN** a pressed diff that names `Shape = ShapeScale.Small` and no corners is merged over one that states corners
  of 999
- **THEN** the merged diff states no corners and the step, so the pressed corners are the theme's small step

#### Scenario: A condition restates a size

- **WHEN** a look with `Width = 16` is merged under a look with `Width = 24`
- **THEN** the merged look's width is 24 and its pressed size is the one beneath

### Requirement: Material's buttons take their pressed shape from their tokens

Under `MaterialTheme`, a pressed button SHALL be drawn with corners of the step its size's `PressedContainerShape`
token names: the small step, 8, at the extra small and the small, the medium step, 12, at the medium, and the large
step, 16, at the large and the extra large, gliding from its resting shape on the geometry channel, on the web and on
Photon.

#### Scenario: The 40 high button

- **WHEN** a `Button` that names no size is pressed under `MaterialTheme`
- **THEN** both targets draw its container with corners of 8, `CornerSmall`, where it rested at full corners

#### Scenario: The 96 high button

- **WHEN** a large `Button` is pressed under `MaterialTheme`
- **THEN** both targets draw its container with corners of 16, `CornerLarge`

### Requirement: A button's icon states a look of its own

`ButtonTheme.Icon` SHALL state, per variant, the look of what leads a button's label: its ink, its icon size, and
what the button's hover, focus, press and disabled condition change of it. A `Button` SHALL draw its leading node
and its spinner in a box of that look, so the icon follows the BUTTON's states apart from the label, on the web
and on Photon, and SHALL draw them as before where the look states nothing. The member SHALL cross to the
browser and merge as every slot member does.

#### Scenario: A subtle button hovered

- **WHEN** a ghost `Button` with a leading icon is hovered with the pointer over its label, under a theme whose
  container states `Foreground = #424242` and `Hover = { Foreground = #242424 }` and whose icon states
  `Hover = { Foreground = #0f6cbd }` and `Pressed = { Foreground = #115ea3 }`
- **THEN** both targets draw the label in `#242424` and the icon in `#0f6cbd`, and pressed, the icon in `#115ea3`

#### Scenario: Material's disabled icon

- **WHEN** a disabled `Button` with a leading icon is drawn under `MaterialTheme`
- **THEN** both targets draw the icon in `TextPrimary` at 0.38 and the label in `TextSecondary` at 0.38

#### Scenario: A theme that states no icon

- **WHEN** a `Button` with a leading icon is drawn under `PhotonTheme`
- **THEN** its markup and its display list are what they were before the member existed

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

### Requirement: A control has five sizes, and no lookup answers for a size it does not name

`SizeVariant` SHALL have five values, `XSmall` appended after `XLarge`, and every ladder of the theme SHALL have a rung
for each. A lookup by size (a ladder's `Of`, each function of `Sizing`, their TypeScript twins) SHALL name every
value and SHALL refuse a value outside the enum, naming it. Every component that takes a size SHALL draw its extra
small rung, or refuse it where it is written, saying why.

#### Scenario: The extra small button of the SDK's own theme

- **WHEN** `Button("Go", size: SizeVariant.XSmall)` is drawn under `PhotonTheme`, on a comfortable target and on a
  compact one
- **THEN** its container is 24 high and 20 high, on the web and on Photon

#### Scenario: A value outside the enum

- **WHEN** `Sizing.Height((SizeVariant)255)` is called, or `new SizeLadder { Small = 1 }.Of((SizeVariant)255)`
- **THEN** each throws an `ArgumentOutOfRangeException` that names the value, where each answered its largest rung

#### Scenario: No component draws the extra small as another size

- **WHEN** every control of the catalog that takes a size is built at each size, for each variant and density it
  accepts
- **THEN** no control's extra small tree equals its tree at another size

#### Scenario: A field has no extra small

- **WHEN** `TextInput("", size: SizeVariant.XSmall)` is constructed
- **THEN** it throws naming the size, as it does for `SizeVariant.Small`

### Requirement: A size states its look as a part look

`SizeStyles` SHALL hold one `PartStyle` per value of `SizeVariant`, and `All`, laid under each, and SHALL merge as
`VariantStyles` does, the nearest layer winning whole. `ControlsTheme.Container` SHALL state the look of a control's
container at each size, and `ControlsTheme.CompactContainer` what a compact target lays over it. A size's type, its
icon's size, its shape and what a state changes of it SHALL be members of that look, and `ControlsTheme` SHALL state
no label size, icon or radius of its own. Each member SHALL cross to the browser and merge as every slot member does.

#### Scenario: A size's type, whole

- **WHEN** a theme's ladder states `Container = new SizeStyles { Large = new PartStyle { Type = new TypeStyle(24, 32,
  FontWeight.Regular, 0, TypeScaling.Platform) } }` and a large `Button` is drawn under it
- **THEN** its label is set at 24 on 32, weight 400, and grows by the platform's curve, on the web and on Photon

#### Scenario: What a pointer changes

- **WHEN** a ladder states a medium type of 15 in `Container` and of 13 in `CompactContainer`, and an icon of 20 in
  `Container` alone
- **THEN** a medium button's label is 15 on a comfortable target and 13 on a compact one, and its icon 20 on both

#### Scenario: A size's pressed shape beside a kind's pressed fill

- **WHEN** a ladder states `Small = new PartStyle { Pressed = new PartDiff { Shape = ShapeScale.Small } }` and the
  button's kind states `Pressed = new PartDiff { Background = ColorRole.Pressed }`
- **THEN** a pressed small button is drawn with the kind's pressed fill and corners of the theme's small step

#### Scenario: A member for every size

- **WHEN** a ladder states `All = new PartStyle { Shape = ShapeScale.Full }` and no shape for any size
- **THEN** a control of every size has the theme's full corners

### Requirement: A sized control resolves its numbers and its look through its layers, the nearest whole

A sized control SHALL read its ladder through five layers, the nearest first: its own `style`, its family's slot in
the theme, the theme's `Controls`, the SDK's default for its family, and `Sizing`. A number (a height, a padding, a
gap, an outline's width, the default size) SHALL be the first rung that answers, at the context's density. The
container's look SHALL be each layer's laid over the one beneath it, and within a layer the look of the control's
size, then on a compact target the compact one, then the look of its kind. `Button` SHALL decide no part of its look
by its size.

#### Scenario: A kind's member beats a size's of the same layer

- **WHEN** one slot states a padding of 24 for the medium size and a padding of 12 for the `Link` kind
- **THEN** a medium link button is padded by 12

#### Scenario: A nearer layer's size beats a farther layer's kind

- **WHEN** `ButtonTheme.Default` states a padding of 6 for `Link`, and a button's own `style` states a padding of 20
  for the medium size
- **THEN** that medium link button is padded by 20

#### Scenario: The family's ladder ahead of the theme's

- **WHEN** a theme's `Controls` states a medium type of 14 and its `Button` slot's ladder a medium type of 16
- **THEN** a medium button's label is 16, and a medium segment's 14

#### Scenario: A theme that answers no slot

- **WHEN** a theme answers neither `Controls` nor `Button` and a button of each size is drawn under it
- **THEN** each is drawn as before this change: the SDK's label at the rung's size, and corners of the theme's own
  medium step, its large one at the extra large

### Requirement: A size states the width of its outline

`ControlsTheme.OutlineWidth` SHALL state, per size, the width at which the border a control's kind states is drawn:
at rest and in each state and condition whose look states a border. A rung left null SHALL keep the width the kind
states, and a kind that states no border SHALL have none at any size.

#### Scenario: An outline of 3 at the extra large

- **WHEN** a ladder states `OutlineWidth = new SizeLadder { XLarge = 3 }` and the outline kind states a border of 1
- **THEN** an extra large outline button's border is 3 wide in the kind's colour, a medium one's 1, and a filled
  button of either size has no border

#### Scenario: A disabled outline keeps the size's width

- **WHEN** the same kind states another border colour in its `Disabled` look
- **THEN** a disabled extra large outline button's border is 3 wide in that colour

### Requirement: The size a control takes when none is stated is the theme's

`Button`, `IconButton`, `TextInput`, `NumberInput`, `MoneyInput`, `FormInput`, `FormSubmit`, `Stepper` and
`SegmentedControl` SHALL take a `SizeVariant?`. With none stated, the control SHALL be drawn at
`ControlsTheme.DefaultSize`, read from its own `style`'s ladder, then its family's slot's, then the theme's
`Controls`, and where none states one, at the component's own default.

#### Scenario: A language whose default button is its small one

- **WHEN** a theme's `Button` slot states `Controls = new ControlsTheme { DefaultSize = SizeVariant.Small }` and a
  page draws `Button("Save")`
- **THEN** the button is drawn at the small size, on the web and on Photon, and `Button("Save", size:
  SizeVariant.Medium)` at the medium

#### Scenario: A theme that states none

- **WHEN** `Button("Save")` and `TextInput("")` are drawn under `PhotonTheme`
- **THEN** the button is medium and the field large, byte for byte as before

### Requirement: The SDK's own theme states its ladder as data

`PhotonTheme` SHALL state the control ladder's numbers and each size's look as values of its `Controls` slot, and
`ButtonTheme.Default` the button's own label, icon and shape step per size, so that every cell of the variant matrix
that was pinned before this change is drawn byte for byte as it was. A shipped theme SHALL name a step of its shape
scale where its corner is one, and SHALL copy no radius.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the transpiled pins are produced under `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was, and the only new cells are the extra small's and
  the ones with no size stated

#### Scenario: A theme laid over Photon with another medium step

- **WHEN** a theme forwards `PhotonTheme`'s slots and answers 4 for `Shape(ShapeScale.Medium)`
- **THEN** a medium button's corners are 4

### Requirement: Material's buttons have Material's five sizes

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, each of
the five button sizes whole: its height, its leading and trailing space, the space between icon and label, the icon's
size, the label's type as the role the tokens name, the outline's width, and its pressed shape as a step of the shape
scale. Its default size SHALL be the small one. `MaterialTypeScale` SHALL publish Material's fifteen type roles under
Material's names, and `MaterialButtons.Square` SHALL draw a button with the square shape of its size.

#### Scenario: The five heights

- **WHEN** a primary button of each size, extra small to extra large, is drawn under `MaterialTheme`
- **THEN** their containers are 32, 40, 56, 96 and 136 high, padded by 12, 16, 24, 48 and 64, on the web and on
  Photon

#### Scenario: The label's role by size

- **WHEN** the same five buttons are drawn
- **THEN** their labels are set at 14 on 20 and 14 on 20 at weight 500, 16 on 24 at weight 500 with a tracking of
  0.15, 24 on 32 at weight 400 and 32 on 40 at weight 400

#### Scenario: The outline by size

- **WHEN** an outline button of each size is drawn under `MaterialTheme`
- **THEN** its outline is 1, 1, 1, 2 and 3 wide

#### Scenario: A button that names no size

- **WHEN** a page draws `Button("Save")` under `MaterialTheme`
- **THEN** its container is 40 high and padded by 16

#### Scenario: The square style

- **WHEN** a page draws `Button("Save", size: SizeVariant.Large, style: MaterialButtons.Square)` under
  `MaterialTheme`
- **THEN** its corners are the extra large step, 28, at rest

### Requirement: A language's ladder is whole

A `SizeLadder` that a design language's shipped theme states SHALL state every rung, so that no size of that
language takes a number of the SDK's own ladder.

#### Scenario: A rung left out

- **WHEN** a slot of `MaterialTheme` states a `SizeLadder` with four of its five rungs
- **THEN** the package's test fails naming the slot, the ladder and the rung

### Requirement: A part look states a populated diff, a caret and a state's type

`PartStyle` SHALL state `Populated`, a `PartDiff` applied while the control the part is in is populated, and `Caret`,
a `ThemeColor` for the caret of an entry inside the part. `PartDiff` SHALL state `Role` and `Type`, a style winning over
a role. Each SHALL merge member by member as the other members do, and SHALL reach the box through `ApplyTo` and
`Resolve`, the colours read from the theme. A part drawn disabled SHALL take every member its disabled condition states
over the look at rest, its type included, and over its populated look, where a member both state SHALL be the
condition's.

#### Scenario: A state's role

- **WHEN** a part states `Focus = new PartDiff { Role = TypeRole.Caption }`
- **THEN** the box's focus diff carries the theme's `Caption` style as its `Type`

#### Scenario: A disabled condition's role

- **WHEN** a part that rests in `BodyL` states `Disabled = new PartDiff { Role = TypeRole.Caption }` and is drawn disabled
- **THEN** a text in the box that names no type is set in the theme's `Caption`

#### Scenario: A nearer look that names a role

- **WHEN** a look states `Focus = new PartDiff { Type = x }` and a nearer one `Focus = new PartDiff { Role = TypeRole.Caption }`
- **THEN** the merged diff carries the role and no style cut for the look under it

### Requirement: An icon button's and a chip's kinds are recipes of their slots

`IconButtonTheme.Container` and `ChipTheme.Container` SHALL state the look of each kind as a table, `IconButtonStyles`
and `ChipStyles`: one `PartStyle` per value of `IconButtonKind` and of `ChipKind`, and `All`, laid under each, merged
as `VariantStyles` is, the nearest layer whole. `IconButton` and `Chip` SHALL draw the look their slot states for
their kind and SHALL decide no part of it by their kind, their size or whether they are selected. A member a theme
leaves null SHALL be the record's `Default`'s, stated in roles of the theme. `IconButtonKind` and `ChipKind` SHALL
be types of the vocabulary.
`ChipTheme.WithLeading` and `WithRemove` SHALL be laid over a chip with something leading its label and with a remove
glyph after it, and of a padding either states, the chip SHALL take its side alone.

#### Scenario: A kind drawn another way

- **WHEN** a theme states `IconButton = new IconButtonTheme { Container = new() { Standard = new() { Background =
  ColorRole.SurfaceSubtle } } }`
- **THEN** a standard icon button is filled at rest, and every other kind is drawn as before

#### Scenario: A tag in its variant's tint

- **WHEN** a tag chip of `Variant.Success` and one of `Variant.Warning` are drawn under `PhotonTheme`
- **THEN** each is filled with its variant's subtle colour, from one recipe that names the role

#### Scenario: An input chip's two sides

- **WHEN** an input chip is drawn under `MaterialTheme` with an avatar, with a remove glyph, with both and with neither
- **THEN** it is padded 4 before an avatar and 12 before its label, 8 after a remove glyph and 12 after its label

#### Scenario: A chip has one height, its container's

- **WHEN** a theme states `Chip = new ChipTheme { Container = new() { All = new() { Height = 28 } } }`
- **THEN** a chip of every kind is 28 high

### Requirement: An icon button that toggles has a look while it is off and one while it is on

`IconButtonTheme.Unselected` SHALL be laid over the kind's look of an icon button that toggles and is off, and
`IconButtonTheme.Selected`, with the selected look of the button's size (`ControlsTheme.Selected`), over one that is
on. An icon button that does not toggle SHALL take neither.

#### Scenario: Material's filled icon button, three ways

- **WHEN** a filled icon button is drawn under `MaterialTheme` plain, as a toggle that is off and as a toggle that
  is on
- **THEN** the first and the third are filled with primary, and the second with `SurfaceContainer` under an icon
  in `OnSurfaceVariant`

#### Scenario: The selected shape of a size

- **WHEN** a small icon button that toggles is turned on under `MaterialTheme`
- **THEN** its corners are the medium step, 12, where they were full

### Requirement: A slot's colour may be the midpoint of two

`ThemeColor.MidpointWith(ThemeColor)` SHALL name the colour half way between two, resolved where a part look is
applied, each leg at each contrast level as `ColorToken.MidpointWith` computes it, and SHALL cross to the browser.

#### Scenario: A tonal hover

- **WHEN** a recipe states `Hover = new PartDiff { Background = ColorRole.Subtle.MidpointWith(pressed) }` under a
  theme whose primary subtle colour is recoloured
- **THEN** the hover fill is the midpoint of the new colour and `pressed`, in light, in dark and at More

### Requirement: The icon button's and the chip's slots have defaults that state the SDK's own looks in roles

`IconButtonTheme.Default` and `ChipTheme.Default` SHALL state what the two components drew before this change, each
colour a role of the theme in hand, and `PhotonTheme` SHALL answer each. A theme that answers neither slot SHALL be drawn
by them, and a theme's slot SHALL be laid over them, so it restates only what it changes.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the goldens of the two components are produced under
  `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was

#### Scenario: A theme of its own that answers no slot

- **WHEN** a theme answers its own `Colors(Variant.Primary)` and neither slot, and a selected filter chip and a filled
  icon button are drawn under it
- **THEN** each takes that theme's primary colours

### Requirement: Material's icon buttons and chips are drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the icon
button's four kinds at five sizes with the small one as the default, and the filter, input and suggestion chips, each in
each condition and state the files state. `MaterialIconButtons.Narrow` and `.Wide` and `MaterialChips.Assist` and
`.Suggestion` SHALL be styles a page hands a component.

#### Scenario: An icon button that names no size

- **WHEN** a page draws `IconButton(Icon(Icons.Close), "Close")` under `MaterialTheme`
- **THEN** its container is 40 by 40 around an icon of 24

#### Scenario: A selected filter chip

- **WHEN** a selected filter chip is drawn under `MaterialTheme`
- **THEN** it is 32 high with the small corner, filled with `SecondaryContainer`, with no outline, and its label is in
  `OnSecondaryContainer`

#### Scenario: A narrow icon button

- **WHEN** a page hands a small icon button `MaterialIconButtons.Narrow`
- **THEN** it is 32 wide and 40 high

### Requirement: A disabled chip takes its recipe's disabled look

A chip that is disabled SHALL be drawn by its look's `Disabled` diff, or where it states none, at the theme's disabled
opacity, and SHALL not be pressed, on both targets. An input chip and a filter chip SHALL be announced disabled, with a
press of their own or not. A tag, which is no control, SHALL be announced as its words alone, as Flutter's `Chip` is.

#### Scenario: A disabled filter chip under Material

- **WHEN** a disabled filter chip that is off is drawn under `MaterialTheme`
- **THEN** its label is `OnSurface` at 0.38 and its outline `OnSurface` at 0.12

#### Scenario: A disabled tag

- **WHEN** a disabled tag is drawn, and read by a screen reader
- **THEN** it is drawn by its look's `Disabled` diff and is no control on both targets, as an enabled tag is

### Requirement: A control's parts are part looks, and a condition lays a set of them over the set at rest

A slot of a control of several parts SHALL name each part in a record whose members are `PartStyle`s, and SHALL
hold one such set for the look at rest and one for each condition the control can be in and for a compact target. A
component SHALL lay them in one order: layer by layer the set at rest and, on a compact target, the layer's compact
set, then each condition the control is in, in the order its record declares them, each across the layers, a
combination its slot names last. Inside a part, hover, focus, pressed and disabled SHALL be the part's own diffs. A
selection control SHALL write no look of its own.

#### Scenario: A switch that is on

- **WHEN** a theme states `Switch = new SwitchTheme { Rest = new() { Track = new() { Background = grey } },
  Selected = new() { Track = new() { Background = green } } }` and a page draws a switch off and a switch on
- **THEN** the first track is grey and the second green, on the web and on Photon

#### Scenario: A state of a condition

- **WHEN** the same theme states `Selected.Handle.Pressed = new PartDiff { Background = pale }`
- **THEN** a pressed handle is pale while the switch is on, and keeps its resting pressed look while it is off

#### Scenario: A combination that is not its two conditions laid over each other

- **WHEN** a checkbox's theme fills the box with primary in `Selected`, outlines it with the error colour in
  `Error`, and fills it with the error colour in `SelectedError`
- **THEN** a checkbox that is checked and in error is filled with the error colour

#### Scenario: An indeterminate checkbox has its own set

- **WHEN** a checkbox's theme states a fill in `Selected` and a stroke with no fill in `Mixed`
- **THEN** an indeterminate checkbox is drawn with the stroke and no fill

#### Scenario: What a pointer changes

- **WHEN** a checkbox's theme states a box of 22 in `Rest` and of 20 in `Compact`
- **THEN** the box is 22 on a comfortable target and 20 on a compact one, and every other member is the same on both

#### Scenario: A part that is not dimmed

- **WHEN** a switch's handle states an empty `Disabled` diff and its track states none
- **THEN** a disabled switch's track is drawn at the theme's disabled opacity and its handle as at rest, in the
  browser as on the server

### Requirement: A state layer is a part that takes no room

`CheckboxParts`, `RadioParts` and `SwitchParts` SHALL each have a `StateLayer` part: a box of the size and shape its
look states, centred on the control's mark, drawn over it and outside layout, that shows the control's hover,
focus and press. Where no layer of the theme states one, the component SHALL build the tree it builds without one.

#### Scenario: Material's checkbox under the pointer

- **WHEN** a checkbox is hovered under `MaterialTheme`
- **THEN** both targets draw a circle of 40 about the box of 18, filled with the box's own colour at 0.08, and the
  box, its label and its row stand where they stood

#### Scenario: A theme that states none

- **WHEN** a checkbox, a radio group and a switch are built under `PhotonTheme`
- **THEN** their markup and their display lists are what they were before the part existed

### Requirement: A switch's handle is placed by its centre

A switch's handle SHALL rest with its centre half the track's height from the end it rests at, and travel the
track's width less its height, whatever the handle's size, so its look MAY state another size in a condition and in
a state, each about that centre.

#### Scenario: Material's three handles

- **WHEN** a switch is drawn under `MaterialTheme` off, on, and pressed in each
- **THEN** its handle is 16, 24, 28 and 28 across, about one centre while off and one while on, on the web and on
  Photon, and the track keeps its rectangle

#### Scenario: Photon's handle

- **WHEN** a switch is drawn under `PhotonTheme` at each density
- **THEN** its handle stands where an inset of 3 put it, byte for byte

### Requirement: A part anchored to a control stays on it, whatever the line that holds the control does

A switch's handle SHALL be anchored to its track, and an avatar's presence dot to its face, so each is drawn in the same
place of its control in a line that keeps the control's width and in a column that stretches it, on the web and on
Photon (#3103).

#### Scenario: A switch in a column that stretches

- **WHEN** a switch that is on stands directly in a column of 220 that stretches its children
- **THEN** its handle is drawn at the end of its track of 52, as it is in a row

#### Scenario: An avatar with a presence dot in the same column

- **WHEN** an avatar that states a presence stands there
- **THEN** the dot is at the corner of the face, as it is in a row

### Requirement: A slider's handle stands between its tracks, and its track may end in a stop

A slider's handle SHALL stand `HandleGap` from each of its tracks, and a `Stop` part SHALL be drawn at the end of its
inactive track, inside the track's padding, where a layer states its look. A handle's look MAY state a size in a
state, drawn about its centre.

#### Scenario: Material's slider

- **WHEN** a slider is drawn under `MaterialTheme`
- **THEN** its tracks are 16 high, its handle a bar 4 wide and 44 high standing 6 from each, and a stop of 4 ends
  its inactive track, 4 from the end

#### Scenario: A handle that narrows

- **WHEN** a slider's handle states a width of 4 and `Pressed = new PartDiff { Width = 2 }`
- **THEN** a pressed handle is 2 wide about its centre, and its tracks keep their rectangles

### Requirement: The selection controls' slot has a default that states the SDK's own looks in roles

`SelectionControlsTheme.Default` SHALL state what the four controls drew before this change, each colour a role of
the theme in hand, and `PhotonTheme` SHALL answer it. A theme that answers no slot SHALL be drawn by it.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the goldens of the four are produced under
  `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was

#### Scenario: A theme of its own that answers no slot

- **WHEN** a theme answers its own `Colors(Variant.Primary)` and a `DisabledOpacity` of 0.45 and no slot, and a
  checked checkbox and a disabled slider are drawn under it
- **THEN** the box takes that theme's primary colour, and the slider is dimmed to 0.45 as one group

### Requirement: Material's selection controls are drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the
checkbox, the radio button, the switch and the slider, each part in each condition and state the files state. Where
Compose's code departs from a token, the package SHALL state the token and say so.

#### Scenario: A checkbox, unselected and selected

- **WHEN** a checkbox is drawn under `MaterialTheme` unchecked and checked
- **THEN** its box is 18 with a corner of 2, outlined by 2 in `OnSurfaceVariant` and then filled with primary under
  a mark in `OnPrimary`

#### Scenario: A disabled switch that is on

- **WHEN** a disabled switch that is on is drawn under `MaterialTheme`
- **THEN** its track is `OnSurface` at 0.12 and its handle `Surface`

### Requirement: A look's transition is laid over the one beneath it by channel

`PartStyle.Merge` and `PartDiff.Merge` SHALL answer `TransitionSpec.Merge(under.Transition, over.Transition)`, and
`PartStyle.ApplyTo` SHALL lay the look's transition over the box's own the same way: the entries of the look beneath
followed by the upper one's, so a channel the upper look names takes its motion and every other channel keeps the one
it had. A look that states `TransitionSpec.Snap()` before its own entries SHALL leave nothing of the transition
beneath it.

#### Scenario: A theme that states the colours over a base that states the corners

- **WHEN** `new PartStyle { Transition = TransitionSpec.Colors(15) }` is merged over a look whose transition is
  `TransitionSpec.Of(StyleChannels.Corners, Motion.State)`
- **THEN** the part's colours glide in 15 ms and its corners on `Motion.State`

#### Scenario: A theme that re-times everything

- **WHEN** `new PartStyle { Transition = TransitionSpec.All(300) }` is merged over that same look
- **THEN** the part's corners glide in 300 ms

#### Scenario: A look laid over a box that glides

- **WHEN** a look whose transition is `TransitionSpec.Colors(15)` is applied to a box whose own is
  `TransitionSpec.Of(StyleChannels.Colors | StyleChannels.Shadow, Motion.Press)`
- **THEN** the box's colours glide in 15 ms and its shadows on `Motion.Press`

#### Scenario: A look that replaces the motion beneath it

- **WHEN** a look states `TransitionSpec.Snap().And(TransitionSpec.Colors(15))` over that box
- **THEN** the box's colours glide in 15 ms and its shadows change at once

### Requirement: A part's diff states the motion into its state

A `PartDiff` SHALL state a `Transition`, merged by `PartDiff.Merge` as a look's is and handed to the `StyleDiff` it
resolves to, for a hover, a focus, a press and the populated state. The transition of `PartStyle.Disabled` SHALL be
laid over the look's own when the part is disabled. The member SHALL be held to `StyleDiff.Transition` by the mirror
test, and SHALL reach the browser in the theme's JSON with a transition's further entries.

#### Scenario: A theme sets the motion into a focus for a subtree

- **WHEN** a theme laid over a subtree states `Focus = new PartDiff { Transition = TransitionSpec.Colors(45) }` for a
  part whose look states `TransitionSpec.Colors(15)`
- **THEN** every such part under it glides its colours in 45 ms into a focus and in 15 ms out of it, on the web and
  on Photon, and a part outside the subtree in 15 ms both ways

#### Scenario: A part that becomes disabled at once

- **WHEN** a look states `Disabled = new PartDiff { Opacity = 0.38f, Transition = TransitionSpec.Snap() }` and its
  component is built disabled
- **THEN** the next frame draws the part at 0.38

#### Scenario: A style member the part diff has not heard of

- **WHEN** `StyleDiff.Transition` exists and `PartDiff` states no `Transition` and no line for it
- **THEN** the mirror test fails naming the member

#### Scenario: A state's motion crosses to the browser

- **WHEN** a theme whose button look states a focus transition of two entries is served
- **THEN** the page's theme holds both entries, and a part the browser builds glides as the server's does

### Requirement: Material's buttons state their state layer's and their elevation's motions

Under `MaterialTheme` a button's look SHALL state Compose's own values wherever a duration and a curve say them: its
colours at 15 ms on a linear curve, and at 45 ms on a linear curve into a focus; its shadows at 120 ms on the curve
(0.4, 0, 0.2, 1) into a hover, and at 120 ms on (0.4, 0, 0.6, 1) at rest; each on an entry of its own, apart from the
entry its corners glide on. Each value SHALL carry, in a comment beside it, the file and the constant it was read
from.

#### Scenario: A state layer half way into a focus

- **WHEN** a filled `Button` under `MaterialTheme` has been focused for 22.5 ms
- **THEN** both targets draw its container half way to its focused fill

#### Scenario: A state layer leaving a focus

- **WHEN** the focus leaves that button, its glide ended, and 7.5 ms pass
- **THEN** both targets draw its container half way back

#### Scenario: A button raised under the pointer

- **WHEN** an elevated `Button` under `MaterialTheme` has been hovered for 60 ms
- **THEN** both targets draw its shadows at the value of the curve (0.4, 0, 0.2, 1) at one half between the levels 1
  and 2, and its state layer's fill where it ends

#### Scenario: The shape apart from the colours

- **WHEN** a button under `MaterialTheme` has been pressed for 15 ms
- **THEN** its pressed fill is where it ends and its corners are still on their way
