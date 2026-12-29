## ADDED Requirements

### Requirement: The fields' looks are all moved by their slot

The census's baseline for the inputs and the pickers SHALL hold no line for `TextInput`, `SearchField`, `FormInput`,
`NumberInput`, `MoneyInput` or `Field`, for the closed field of `Select` or of `TimePicker`, or for a member of
`InputTheme`, other than a kept entry with its reason. The census SHALL draw a field in each `LabelPlacement`, with
and without an error, read-only, disabled, and with each of its parts present, so a part no cell draws is not what
keeps a line out.

#### Scenario: A field that writes a colour

- **WHEN** `Field` is changed to write `theme.TextMuted` on its supporting line where it read the slot
- **THEN** the census fails naming `Field`, the look and its value

#### Scenario: A part no theme can reach

- **WHEN** a member is added to `FieldParts` that no component reads
- **THEN** the census fails naming the member as one that moves nothing

#### Scenario: Every placement is drawn

- **WHEN** the census's cells for the field are enumerated
- **THEN** they hold the three placements, and the suite fails when one is missing
