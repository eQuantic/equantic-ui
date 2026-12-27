## ADDED Requirements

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

## MODIFIED Requirements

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
