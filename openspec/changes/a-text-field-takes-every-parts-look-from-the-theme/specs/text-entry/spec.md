## ADDED Requirements

### Requirement: A text input takes several lines

`TextInput` SHALL take `lines`, handed to its entry, and a field of several lines SHALL grow its container to hold
them, its label, its leading content and its trailing content placed against the first line.

#### Scenario: A field of three lines

- **WHEN** `TextInput("", lines: 3, title: "Notes")` is drawn under `PhotonTheme`
- **THEN** the entry is three lines high inside its container, on the web and on Photon
