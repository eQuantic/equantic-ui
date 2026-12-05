## ADDED Requirements

### Requirement: Dialogs, notices, the empty state, the tooltip and the avatar take the developer's content as nodes

`Dialog` SHALL take its `title` and its `content` as `VisualNode`s, and each `DialogAction` SHALL take its button's
content as a `VisualNode` named `Child`. `Toast` SHALL take its `content` and its `action` as nodes, `Banner` its
`title` and `content`, `EmptyState` its `icon`, `title` and `body`, `Tooltip` its `message`, and `Avatar` an optional
`child`. `CookieConsent` SHALL take its `title`, `content`, `accept`, `reject` and `policy` as optional constructor
parameters of type `VisualNode`, and SHALL draw the SDK's localized string for each one left null. Each component
SHALL hand its content the look it drew its text or its icon in (the role or type style, the line limit, the colour,
and for the empty state's icon the well's icon size), so a `string` or a bare `Text` SHALL be drawn exactly as the
component's own text was, and a node that names its own look SHALL keep it.

#### Scenario: A string title and content draw as before

- **WHEN** a `Dialog` is given `"Delete card?"` and `"It cannot be undone."` with one action
- **THEN** the title is drawn in `Title` and the content in `BodyM` on at most six lines in the secondary colour, as
  the strings were, with the same markup on the web and the same boxes on Photon

#### Scenario: A toast's content holds a styled amount

- **WHEN** a `Toast` is given `Row(children: ["Sent ", Text("€120.00", TypeRole.Label)])` and `action: "Undo"`
- **THEN** "Sent " is drawn in `BodyM` in the toast's inverse colour, the amount in `Label` in the same colour, and
  the action in `Label`, on the web and on Photon

#### Scenario: An empty state's icon takes the well's look

- **WHEN** an `EmptyState` is given `Icon(Icons.Search)`, and another is given `Icon(Icons.Search, IconSize.Sm)`
- **THEN** the first glyph is drawn at the well's icon size in its muted colour, as today, and the second at `Sm`

#### Scenario: The consent card keeps its localized defaults

- **WHEN** a `CookieConsent("/privacy")` names no text, under the `pt-BR` culture, and another is given
  `accept: "Allow all"`
- **THEN** the first card draws the SDK's `pt-BR` title, body, buttons and policy link, and the second draws
  "Allow all" on its accept button and the localized defaults elsewhere

#### Scenario: An avatar draws its child whole

- **WHEN** an `Avatar` is given `"ABC"` and `name: "Ana Beatriz"`, and another is given no child
- **THEN** the first draws "ABC" on one line in the initials' look, tinted by its name, and the second draws the
  person glyph on the neutral fill

#### Scenario: An avatar keeps today's tint

- **WHEN** an `Avatar` is given `"AB"` and no name, and another is given an app's own component and no name
- **THEN** the first takes the tint `Avatar("AB")` takes today, seeded by its string's words, and the second the
  palette's first tint, on the web and on Photon

### Requirement: A dialog is named by its title, and an action by its content

A `Dialog` shown as a layer SHALL be named by the words of its title through a `LabelPart` that names only the
nameable container around it (`NamesContainer`), so a title that is a component of the developer's own SHALL still
name it, a field in its content, labelled or not, SHALL never take the title as its name, and its layer SHALL state
no label of its own. A `LabelPart` without `NamesContainer` SHALL reach what it reaches today. A `Dialog` drawn in the flow SHALL leave its title as text where it stands. A dialog's action and a
toast's action SHALL be named by the words of their content, as both targets name a control that states no label.

#### Scenario: A title that is a component names the dialog

- **WHEN** a `Dialog` is given a title that is an app's own component drawing the words "Delete card?"
- **THEN** a screen reader on the dialog hears "Delete card?", through `aria-labelledby` on the web and the layer's
  stop on Photon

#### Scenario: A dialog in the flow names nothing around it

- **WHEN** a `Group` holds a heading part "Settings" and an `InFlow` `Dialog` titled "Delete?"
- **THEN** the group is named "Settings" alone, on the web and on Photon

#### Scenario: A labelled field in the content keeps its own name

- **WHEN** a `Dialog` titled "Rename file" holds in its content a text input labelled "Name"
- **THEN** the dialog is named "Rename file" and the field "Name", on the web and on Photon

#### Scenario: An unlabelled field in the content does not take the title

- **WHEN** a `Dialog` titled "Rename file" holds in its content a text entry with no label of its own
- **THEN** the dialog is named "Rename file" and the entry takes no name from the title, on the web and on Photon

#### Scenario: Two unlabelled fields in a component's content

- **WHEN** a `Dialog` titled "Sign in" has as its content an app's own component holding two text entries with no
  label of their own
- **THEN** the dialog is named "Sign in", nothing is refused, and neither entry takes the title, on the web and on
  Photon

#### Scenario: A part without the flag reaches a field as before

- **WHEN** a modal overlay holds a column with a `LabelPart` "Name" and a text entry with no label, the part not
  marked `NamesContainer`
- **THEN** the entry is named "Name" and the overlay is not, on the web and on Photon

#### Scenario: An action that is a component names its button

- **WHEN** a `DialogAction` and a toast's `action` are each an app's own component drawing the word "Undo"
- **THEN** a screen reader on each button hears "Undo", on the web and on Photon, and the dialog's `Ghost` action
  still takes the initial focus

### Requirement: A tooltip's description follows the words of its message

The web SHALL point a tooltip's anchor at its panel by an id that hashes the words of the lowered panel, in the
server's lowering and in the client's, so a message that is a component SHALL describe its own anchor, and a panel
of plain text SHALL keep the id it has today.

#### Scenario: Two tooltips whose messages are components

- **WHEN** a page holds two tooltips whose messages are app components drawing "Saves the draft" and "Discards the
  draft"
- **THEN** each anchor's `aria-describedby` names a panel of its own, holding its own words, and the server's ids
  are the ones the client writes on hydration

#### Scenario: A plain message keeps its id

- **WHEN** a tooltip is given `"Saves the draft"`
- **THEN** its panel's id is the hash of "Saves the draft", as before this change
