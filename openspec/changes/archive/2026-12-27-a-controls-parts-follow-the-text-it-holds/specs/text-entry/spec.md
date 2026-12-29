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

### Requirement: A field of the catalog says its ink and its type

A component of the catalog that draws an entry on a surface of its own SHALL state the ink of that surface and the role
of the entry, so the text typed in it is drawn in the theme's `TextPrimary` and at the field's own size wherever the app
puts the component, on the web and on Photon.

#### Scenario: A field in a section of another ink and another type

- **WHEN** a `TextInput`, a `SearchField`, a field built on one of them, a node being renamed in a `TreeView`, or the
  find bar or the go-to of a `CodeEditor` sits in a box with a `Foreground` and a `Content.Type` of its own
- **THEN** the text typed in it is drawn as it is outside that box, in `TextPrimary` and in the field's role

### Requirement: A field may draw its entry's placeholder itself

A `TextEntry` whose `DrawsPlaceholder` is false SHALL draw no placeholder and SHALL still announce its `Placeholder`
to assistive technology as its placeholder, on the web and on Photon.

#### Scenario: A placeholder drawn as a part

- **WHEN** a field holds `TextEntry("", placeholder: "name@example.com", drawsPlaceholder: false)` and draws the same
  words in a box of its own over the entry
- **THEN** the words are drawn once, and the entry's accessible placeholder is "name@example.com" on both targets

### Requirement: A field says its placeholder beside its name

A field with a label SHALL be named by the label and SHALL say its placeholder as a placeholder, in its platform's own
property. A field with no label SHALL be named by its placeholder, and the words SHALL be said once.

#### Scenario: A labelled field with a placeholder

- **WHEN** a Photon field is `TextEntry("", label: "Email", placeholder: "name@example.com")`
- **THEN** its node is named "Email" and carries "name@example.com" as its placeholder

#### Scenario: A field with no label

- **WHEN** a Photon field is `TextEntry("", placeholder: "Search")`
- **THEN** its node is named "Search" and carries no placeholder

### Requirement: An entry may be read and not changed

A `TextEntry` whose `ReadOnly` is true SHALL keep its text selectable and reachable by the keyboard, SHALL refuse
every edit, and SHALL say it is read-only to assistive technology on the web, on Windows and on Android. macOS and
iOS have no property for it.

#### Scenario: Typing into a read-only entry

- **WHEN** a person focuses `TextEntry("Ada", readOnly: true)`, selects its text and types a letter
- **THEN** the text is selected, the entry still holds "Ada", and its handler is not called
