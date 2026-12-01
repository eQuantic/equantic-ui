## MODIFIED Requirements

### Requirement: A field takes a name that is not drawn

`TextInput`, `FormInput`, `NumberInput`, `MoneyInput`, `DatePicker`, `TimePicker` and `Select` SHALL take
`semanticLabel`, and
`DateTimePicker` `dateSemanticLabel` and `timeSemanticLabel`: a string never drawn, which SHALL name the field over its
title, followed by the prefix and suffix in parentheses. `TitleHidden` SHALL draw nothing in the title's place, and a
field whose title is hidden with no `semanticLabel` SHALL be refused at its build, with a message that says to give it
one. A picker's and a select's drawn title SHALL name its combobox through its part, as a field's names its entry, and
a `TimePicker` with neither title nor `semanticLabel` SHALL be named by the SDK's word for choosing a time. `Select`
SHALL take its title as a node named `title` and `TitleHidden`, where it took `label` and `LabelHidden`.

#### Scenario: A grid form that draws its labels in a cell of its own

- **WHEN** a `Grid` of two columns holds `Text("Email")` and `TextInput(email, semanticLabel: "Email")`, then
  `Text("Phone")` and `TextInput(phone, semanticLabel: "Phone")`, read on the web and on Photon
- **THEN** each field is named by its semantic label on both targets, the grid draws each label once, and no
  `LabelPart` is refused

#### Scenario: A visible title still names the field

- **WHEN** a `TextInput` is given `title: "Email"` and no `semanticLabel`
- **THEN** the entry is named "Email" on the web and on Photon

#### Scenario: A hidden title with no name is refused

- **WHEN** a `TextInput` or a `DatePicker` has `TitleHidden` and no `semanticLabel`
- **THEN** its build fails with a message naming `semanticLabel`, on every target

#### Scenario: A money field named by its semantic label

- **WHEN** a `MoneyInput` in euros is given `semanticLabel: "Price"`
- **THEN** its entry is named "Price (€)" on the web and on Photon

#### Scenario: A picker named by its drawn title

- **WHEN** a `TimePicker` is given `title: Row(children: [Icon(Icons.Info), "Arrival"])` and no `semanticLabel`
- **THEN** its combobox is named "Arrival" on the web and on Photon

#### Scenario: A select titled by a node

- **WHEN** a `Select` is given `title: "City"`, and another `title: "City"` with `semanticLabel: "Destination city"`
- **THEN** the first combobox is named "City" and the second "Destination city", on both targets

