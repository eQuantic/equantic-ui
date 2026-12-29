## ADDED Requirements

### Requirement: A field is drawn around any control

`Field` SHALL draw a field's container, indicator, label, placeholder, prefix, suffix, leading and trailing content,
supporting line and counter around the `child` it is given, from the theme's `Input` slot with its `style` laid over,
and SHALL make them one control, so each follows the field's hover, focus, press and populated state. Its `title`,
`helper`, `error`, `leading`, `trailing`, `prefix`, `suffix`, `placeholder` and `counter` SHALL be nodes. `TextInput`,
`SearchField`, and the closed field of `Select` and of `TimePicker` SHALL each be drawn by a `Field`, and `TextInput`
SHALL keep no focus of its own and SHALL NOT be built again when its focus or its hover changes.

#### Scenario: An app's own control in a field

- **WHEN** an app writes `Field(child: tags, title: "Tags", helper: "Up to five", populated: true)` under a theme
  whose label is inside
- **THEN** the control is drawn in the theme's container with the label raised and the helper under it, on the web
  and on Photon

#### Scenario: A text input is a field

- **WHEN** a `TextInput` and a `Field` around a `TextEntry` with the same parts are drawn under the same theme
- **THEN** the two are drawn alike

#### Scenario: A focus builds nothing

- **WHEN** a person focuses a `TextInput`, types and leaves it
- **THEN** the component is built once

### Requirement: Where a field's label is drawn changes nothing a screen reader hears

A field SHALL be named by its title, or by its `semanticLabel`, and described by its supporting line, and an error
SHALL mark its entry invalid, whichever `LabelPlacement` it is drawn with, on the web and on Photon. The label SHALL
be read before the entry and the supporting line after it. A placeholder the field draws SHALL be heard once, as the
entry's placeholder.

#### Scenario: The same tree in three placements

- **WHEN** `TextInput("", title: "Email", helper: "We never share it", trailing: clear)` is drawn with its label
  above, inside and cut out
- **THEN** on each target the accessibility tree is the same in all three: an entry named "Email" and described by
  "We never share it", and a button named by its own label

#### Scenario: An error in a field whose label is inside

- **WHEN** the field has an error
- **THEN** the entry is invalid and described by the error's words, and the words are announced once

## MODIFIED Requirements

### Requirement: An input or a picker takes its family's record as its style

Each of `TextInput`, `SearchField`, `Select`, `FormInput`, `NumberInput`, `MoneyInput`, `FileUpload`, `DatePicker`,
`TimePicker`, `DateTimePicker` and `Field` SHALL take `style`, an `InputTheme`; `Calendar` SHALL take a `CalendarTheme`;
`SegmentedControl`, `Stepper` and `CultureSwitcher` SHALL take a `SegmentedTheme`. The component SHALL lay the record over its
theme's slot with the record's `Merge`, so a member the instance sets wins and a member it leaves null is the
theme's. A component that composes another SHALL hand its style down. With no style, the output SHALL be what
it was.

#### Scenario: A field with the brand's border

- **WHEN** a theme's input border is gray and a `TextInput` is given
  `style: new InputTheme { Rest = new FieldParts { Container = new PartStyle { Border = new ThemeBorder(1, Brand) } } }`
- **THEN** that field's border is the brand's color, on the web and on Photon, and every other field's stays gray

#### Scenario: A form field hands its style to its input

- **WHEN** a `FormInput` is given an `InputTheme` whose container states a fill
- **THEN** the `TextInput` it draws takes that fill

#### Scenario: A typed input hands its style to its input

- **WHEN** a `NumberInput` or a `MoneyInput` is given an `InputTheme` whose container states a border
- **THEN** the `TextInput` it draws takes that border, and a sibling with no style keeps the theme's

#### Scenario: An instance says where its label sits

- **WHEN** a `TextInput` under a theme whose label is above is given `style: new InputTheme { LabelPlacement = LabelPlacement.Inside }`
- **THEN** that field's label is inside its container, and every other field's stays above
