## ADDED Requirements

### Requirement: A list-detail's titles are the developer's content, built per shape

`ListDetail` SHALL take `Title` and `ListTitle` as builders (`Func<VisualNode>?`), passed to its constructor as
`listTitle` and `title` after `detail`, which the factory mirrors. It SHALL call each builder once
for every shape that shows its pane, the compact and the wide, and hand each call's tree to that pane's `AppBar` as
its title, so the bar's title type, one line, colour and level-1 heading apply to whatever the app built. A null
builder, or a builder that returns no node, SHALL draw no bar, as a null string did. No node of the built tree SHALL be reachable by two paths.

#### Scenario: A string title, through the builder

- **WHEN** an app writes `ListDetail(list, listTitle: () => "Inbox")`
- **THEN** the list pane's bar holds the words as the level-1 heading in each shape that shows it (an `h1` on the
  web, `StaticText "Inbox"` at level 1 on Photon), and the transpiled module converts the string through the twin's
  `VisualNode.fromString`

#### Scenario: A title of the app's own

- **WHEN** an app writes `ListDetail(list, listTitle: () => Row(gap: Space.S1, children: [Icon(Icons.Mail), "Inbox"]))`
- **THEN** on both targets the bar draws the glyph and the text as its title, one heading named "Inbox"

#### Scenario: A stateful title mounts once per shape

- **WHEN** the title builder returns a stateful component of the app's own, with an item chosen
- **THEN** on the web each shape mounts its own instance of the title, each built once, and on Photon the shape that
  is laid out builds one, and no instance is reachable by two paths

#### Scenario: A builder that returns no title

- **WHEN** an app writes `ListDetail(list, listTitle: () => open?.Subject)` and the string is null
- **THEN** neither shape draws the list's bar, on either target, as a null `ListTitle` drew none
