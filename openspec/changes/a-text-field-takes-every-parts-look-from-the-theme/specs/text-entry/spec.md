## ADDED Requirements

### Requirement: A text input takes several lines

`TextInput` SHALL take `lines`, handed to its entry, and a field of several lines SHALL grow its container to hold
them. Its first line SHALL start where a field of one line of the same look has its own, unless the theme states a
padding for several lines, and its prefix and its suffix SHALL be on that first line. Its leading and its trailing
content SHALL stand beside the first line, or in the middle of them all where the theme states so.

#### Scenario: A field of three lines

- **WHEN** `TextInput("", lines: 3, title: "Notes")` is drawn under `PhotonTheme`
- **THEN** the entry is three lines high inside its container, on the web and on Photon

#### Scenario: What stands beside several lines

- **WHEN** a field of four lines with a leading icon, a prefix and a trailing button is drawn under `PhotonTheme`
- **THEN** the three are centred on its first line, which is as far from the container's top as a field of one line's

#### Scenario: Material's icons beside several lines

- **WHEN** the same field is drawn under `MaterialTheme`
- **THEN** the icon and the button are in the middle of the container's height, as Compose centres them, and the prefix is
  on the first line
