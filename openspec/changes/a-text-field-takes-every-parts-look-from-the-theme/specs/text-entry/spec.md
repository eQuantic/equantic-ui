## ADDED Requirements

### Requirement: An entry takes its ink, its type and its caret from the box it is in

A `TextEntry` that states no role SHALL be drawn in the foreground and the type the nearest box around it hands
down, as a `Text` is, and in `TypeRole.BodyL` when none is handed down. Its caret SHALL be drawn in the
`ContentStyle.Caret` handed down, and in the colour it had when none is. A state's diff that changes the foreground
or the type SHALL change the entry's as it changes a text's.

#### Scenario: An entry in a part

- **WHEN** a `TextEntry("Ada")` sits in a box with `Foreground = ink` and
  `Content = new ContentStyle { Type = new TypeStyle(16f, 24f, FontWeight.Regular), Caret = accent }`
- **THEN** both targets draw "Ada" in `ink` at 16 on 24, and the caret in `accent`

#### Scenario: An entry that states its role

- **WHEN** the entry is `TextEntry("Ada", role: TypeRole.BodyM)` in the same box
- **THEN** it is drawn in `BodyM`

### Requirement: A field may draw its entry's placeholder itself

A `TextEntry` whose `DrawsPlaceholder` is false SHALL draw no placeholder and SHALL still announce its `Placeholder`
to assistive technology as its placeholder, on the web and on Photon.

#### Scenario: A placeholder drawn as a part

- **WHEN** a field holds `TextEntry("", placeholder: "name@example.com", drawsPlaceholder: false)` and draws the same
  words in a box of its own over the entry
- **THEN** the words are drawn once, and the entry's accessible placeholder is "name@example.com" on both targets

### Requirement: An entry may be read and not changed

A `TextEntry` whose `ReadOnly` is true SHALL keep its text selectable and reachable by the keyboard, SHALL refuse
every edit, and SHALL say it is read-only to assistive technology, on the web and on Photon.

#### Scenario: Typing into a read-only entry

- **WHEN** a person focuses `TextEntry("Ada", readOnly: true)`, selects its text and types a letter
- **THEN** the text is selected, the entry still holds "Ada", and its handler is not called

### Requirement: A text input takes several lines

`TextInput` SHALL take `lines`, handed to its entry, and a field of several lines SHALL grow its container to hold
them, its label, its leading content and its trailing content placed against the first line.

#### Scenario: A field of three lines

- **WHEN** `TextInput("", lines: 3, title: "Notes")` is drawn under `PhotonTheme`
- **THEN** the entry is three lines high inside its container, on the web and on Photon
