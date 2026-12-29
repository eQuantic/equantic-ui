## ADDED Requirements

### Requirement: A control's parts are part looks, and a condition lays a set of them over the set at rest

A slot of a control of several parts SHALL name each part in a record whose members are `PartStyle`s, and SHALL
hold one such set for the look at rest and one for each condition the control can be in and for a compact target. A
component SHALL lay them in one order: the set at rest, the compact set on a compact target, each condition the
control is in, and last the set of a combination its slot names. Inside a part, hover, focus, pressed and disabled
SHALL be the part's own diffs. A component of the family SHALL write no look of its own.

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

### Requirement: An icon button's and a chip's kinds are recipes of their slots

`IconButtonTheme.Container` and `ChipTheme.Container` SHALL state the look of each kind as a table, `IconButtonStyles`
and `ChipStyles`: one `PartStyle` per value of `IconButtonKind` and of `ChipKind`, and `All`, laid under each, merged
as `VariantStyles` is, the nearest layer whole. `IconButton` and `Chip` SHALL draw the look their slot states for
their kind and SHALL decide no part of it by their kind, their size or whether they are selected. A member a theme
leaves null SHALL be the record's `Default`'s, stated in roles of the theme. `IconButtonKind` and `ChipKind` SHALL
be types of the vocabulary.

#### Scenario: A kind drawn another way

- **WHEN** a theme states `IconButton = new IconButtonTheme { Container = new() { Standard = new() { Background =
  ColorRole.SurfaceSubtle } } }`
- **THEN** a standard icon button is filled at rest, and every other kind is drawn as before

#### Scenario: A tag in its variant's tint

- **WHEN** a tag chip of `Variant.Success` and one of `Variant.Warning` are drawn under `PhotonTheme`
- **THEN** each is filled with its variant's subtle colour, from one recipe that names the role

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

### Requirement: A state layer is a part that takes no room

`CheckboxParts`, `RadioParts` and `SwitchParts` SHALL each have a `StateLayer` part: a box of the size and shape its
look states, centred on the control's mark, drawn behind it and outside layout, that shows the control's hover,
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

### Requirement: A progress bar's track is whole or what remains, and a bar and a slider may end in a stop

`ProgressTheme.TrackExtent` SHALL be a `ProgressTrack`: `Whole`, the indicator drawn over the whole track, or
`Remaining`, the track drawn only past the indicator, `TrackGap` from it. A `Stop` part SHALL be drawn at the end of
a progress bar's track, and of a slider's inactive track, where a layer states its look. A slider's handle SHALL
stand `HandleGap` from each of its tracks.

#### Scenario: Material's bar at 40 percent

- **WHEN** a progress bar of 0.4 is drawn under `MaterialTheme`
- **THEN** its indicator and the rest of its track are two bars 4 apart, and a dot of 4 stands at the track's end

#### Scenario: Photon's bar

- **WHEN** the same bar is drawn under `PhotonTheme`
- **THEN** the indicator lies over one whole track, with no stop, byte for byte as before

#### Scenario: A handle that narrows

- **WHEN** a slider's handle states a width of 4 and `Pressed = new PartDiff { Width = 2 }`
- **THEN** a pressed handle is 2 wide about its centre, and its tracks keep their rectangles

### Requirement: A slot states a motion

A slot MAY hold a `MotionSpec`. `ProgressTheme.Sweep` SHALL state how long an indeterminate bar's sweep takes and
on which curve, and `ProgressTheme.Shimmer` a skeleton's glint, each crossing to the browser as every slot member
does.

#### Scenario: A slower sweep

- **WHEN** a theme states `Progress = new ProgressTheme { Sweep = new MotionSpec(2000, Curve.Standard) }`
- **THEN** an indeterminate bar's loop lasts 2000 ms on the web and on Photon, and in the browser after hydration

### Requirement: A slot's colour may be the midpoint of two

`ThemeColor.MidpointWith(ThemeColor)` SHALL name the colour half way between two, resolved where a part look is
applied, each leg at each contrast level as `ColorToken.MidpointWith` computes it, and SHALL cross to the browser.

#### Scenario: A tonal hover

- **WHEN** a recipe states `Hover = new PartDiff { Background = ColorRole.Subtle.MidpointWith(pressed) }` under a
  theme whose primary subtle colour is recoloured
- **THEN** the hover fill is the midpoint of the new colour and `pressed`, in light, in dark and at More

### Requirement: The family's slots have defaults that state the SDK's own looks in roles

`IconButtonTheme.Default`, `ChipTheme.Default`, `SelectionControlsTheme.Default` and `ProgressTheme.Default` SHALL
state what the nine components of the family drew before this change, each colour a role of the theme in hand, and
`PhotonTheme` SHALL answer each. A theme that answers none of the four slots SHALL be drawn by them.

#### Scenario: Photon draws what it drew

- **WHEN** the variant matrix, the component parity fixture and the transpiled pins of the nine components are
  produced under `PhotonTheme`
- **THEN** every cell that existed is byte for byte what it was

#### Scenario: A theme of its own that answers no slot

- **WHEN** a theme answers its own `Colors(Variant.Primary)` and a `DisabledOpacity` of 0.45 and none of the four
  slots, and a checked checkbox, a selected filter chip and a disabled slider are drawn under it
- **THEN** the box and the chip take that theme's primary colours, and the slider is dimmed to 0.45 as one group

### Requirement: Material's icon buttons, selection controls, chips and progress are drawn from Material's tokens

`MaterialTheme` SHALL state, from the token files of Compose's Material 3 at the version its package names, the
icon button's four kinds at five sizes with its small one as the default, the checkbox, the radio button, the
switch, the slider, the filter and input chips and the linear progress indicator, each part in each condition and
state the files state. Where Compose's code departs from a token, the package SHALL state the token and say so.

#### Scenario: A checkbox, unselected and selected

- **WHEN** a checkbox is drawn under `MaterialTheme` unchecked and checked
- **THEN** its box is 18 with a corner of 2, outlined by 2 in `OnSurfaceVariant` and then filled with primary under
  a mark in `OnPrimary`

#### Scenario: A disabled switch that is on

- **WHEN** a disabled switch that is on is drawn under `MaterialTheme`
- **THEN** its track is `OnSurface` at 0.12 and its handle `Surface`

#### Scenario: A slider

- **WHEN** a slider is drawn under `MaterialTheme`
- **THEN** its tracks are 16 high, its handle a bar 4 wide and 44 high standing 6 from each, and a stop of 4 ends
  its inactive track

#### Scenario: A selected filter chip

- **WHEN** a selected filter chip is drawn under `MaterialTheme`
- **THEN** it is 32 high with the small corner, filled with `SecondaryContainer`, with no outline, and its label
  is in `OnSecondaryContainer`

#### Scenario: An icon button that names no size

- **WHEN** a page draws `IconButton(Icon(Icons.Close), "Close")` under `MaterialTheme`
- **THEN** its container is 40 by 40 around an icon of 24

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

### Requirement: The form control slots cross to the browser

Every member a form control slot names SHALL cross to the browser in the theme the server writes into the shell, under its camel-cased name. The browser SHALL read the slot in the same order as the server.

#### Scenario: A slot member crosses

- **WHEN** the server's theme answers `Chip` with `Container = new() { All = new() { Padding = EdgeInsets.Symmetric(20, 0) } }`
- **THEN** the theme the browser builds answers `chip.container.all.padding` as 20 on each side, and a chip the browser renders again is padded by 20
