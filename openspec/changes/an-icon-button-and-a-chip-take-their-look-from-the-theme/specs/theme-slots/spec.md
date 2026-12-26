## ADDED Requirements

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

## MODIFIED Requirements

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

- **WHEN** a page under `PhotonTheme.Instance.With(selectionControls: new SelectionControlsTheme { Box = new DensityPair { Comfortable = 30 } })` holds a `Checkbox`
- **THEN** the checkbox's box lowers 30 wide and 30 tall on the web

#### Scenario: A slot reaches Photon's layout

- **WHEN** the same page is laid out on Photon
- **THEN** the checkbox's box is laid out 30 by 30

#### Scenario: A member left null is the component's own

- **WHEN** a theme answers `SelectionControls` with only `Box` named
- **THEN** the checkbox's border and corner are the ones it draws with no slot

#### Scenario: The density picks its side

- **WHEN** the slot's `Box` is `new DensityPair { Comfortable = 30, Compact = 24 }` and the page is compact
- **THEN** the checkbox's box is 24 by 24

### Requirement: The form control slots cross to the browser

Every member a form control slot names SHALL cross to the browser in the theme the server writes into the shell, under its camel-cased name. The browser SHALL read the slot in the same order as the server.

#### Scenario: A slot member crosses

- **WHEN** the server's theme answers `Chip` with `Container = new() { All = new() { Padding = EdgeInsets.Symmetric(20, 0) } }`
- **THEN** the theme the browser builds answers `chip.container.all.padding` as 20 on each side, and a chip the browser renders again is padded by 20
