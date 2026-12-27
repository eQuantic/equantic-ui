## ADDED Requirements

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
