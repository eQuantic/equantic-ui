## MODIFIED Requirements

### Requirement: An app bar takes its title, its leading and its actions as nodes

`AppBar` SHALL take `title` as a `VisualNode`, and `leading` (`VisualNode?`) and `actions`
(`IReadOnlyList<VisualNode>?`, any number of them) as constructor parameters its factory mirrors, in the order
`(title, leading, actions, style, headingLevel)`. It SHALL hand the title, on the box it already draws around it, the title's role,
the record's title type and one line, and hand the bar's contents, on the bar's own box, the title colour as their ink
and the 24dp icon size. The title SHALL be ONE heading, through a `MergeSemantics` inside that box, named by whatever the
title holds, of the level `headingLevel` says: 1 by default, the screen's own, and 2 to 6 for a bar over a part of the
screen. A number outside 1 to 6 SHALL be refused by the constructor with an `ArgumentOutOfRangeException` that names the
parameter. The level SHALL change nothing that is drawn. No `Text` of the title SHALL be a heading of its own, and the
leading and the actions SHALL stay outside the heading. On the web a text title SHALL be the heading element of its
level, an `h1` by default.

#### Scenario: A string title

- **WHEN** an app writes `AppBar("Inbox")`
- **THEN** on both targets the title reads `StaticText "Inbox" (level 1)`, drawn in the title type on one line in the
  title colour, and the web's heading is one `h1`

#### Scenario: A title of two texts is one heading

- **WHEN** an app writes `AppBar(Row(gap: Space.S1, children: ["Acme", Text("beta", TypeRole.Caption)]))`
- **THEN** on both targets there is exactly one heading, named "Acme beta", which the web writes as
  `div[role=heading][aria-level=1]` and no `h1`

#### Scenario: A title that is an image

- **WHEN** an app writes `AppBar(Image(logo, label: "Acme"))`
- **THEN** on both targets the screen's one level-1 heading is named "Acme"

#### Scenario: A glyph beside the title text

- **WHEN** the title is `Row(gap: Space.S2, children: [Icon(Icons.Mail), "Acme"])`
- **THEN** the glyph is drawn at 24dp in the title colour and the text in the title type, on both targets

#### Scenario: An action that is not an icon button

- **WHEN** an app writes `AppBar("Inbox", actions: [new IconButton(new Icon(Icons.Search), "Search"), "Help"])`
- **THEN** the icon button draws in its own tint as before, and "Help" is drawn in the bar's title colour after it,
  outside the heading

#### Scenario: Four actions draw

- **WHEN** an app writes `AppBar("X", actions: [a, b, c, d])` with four nodes
- **THEN** nothing throws, and all four are drawn after the title in the order given, on both targets

#### Scenario: A bar over a part of the screen

- **WHEN** an app writes `AppBar("Message", headingLevel: 2)`
- **THEN** on both targets the title is one level-2 heading named "Message", an `h2` on the web, and every class of the
  bar is the one `AppBar("Message")` draws with

#### Scenario: A level that is no heading's

- **WHEN** C# writes `new AppBar("Inbox", headingLevel: 0)` or `7`
- **THEN** the constructor throws an `ArgumentOutOfRangeException` for `headingLevel`

### Requirement: A list-detail's titles are the developer's content, built per shape

`ListDetail` SHALL take `Title` and `ListTitle` as builders that may return no node (`Func<VisualNode?>?`), passed to
its constructor as `listTitle` and `title` after `onBack`, which the factory mirrors. It SHALL call each builder once
for every shape that shows its pane, the compact and the wide, after that pane's own builder, and hand each call's tree
to that pane's `AppBar` as its title, so the bar's title type, one line, colour and heading apply to whatever the app
built. The wide
shape shows the detail's pane with nothing chosen too, so the detail's title is built then as well, over the
placeholder. A null builder, or a builder that returns no node, SHALL draw no bar, as a null string did. No node of
the built tree SHALL be reachable by two paths.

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

#### Scenario: A title that says what its pane just found

- **WHEN** the list's builder counts its rows into a field and the title is `listTitle: () => $"Inbox ({_shown})"`
- **THEN** on both targets, in each shape and from the first frame, the title reads the count of the rows drawn under it

#### Scenario: A builder that returns no title

- **WHEN** an app writes `ListDetail(list, listTitle: () => open?.Subject)` and the string is null
- **THEN** neither shape draws the list's bar, on either target, as a null `ListTitle` drew none, and the lambda
  compiles with no nullable warning

#### Scenario: An onBack passed by position

- **WHEN** an app writes `ListDetail(list, detail, () => _openId = null)` over a `string?` field
- **THEN** the lambda is the way back, never a title, and building the list-detail does not run it

## ADDED Requirements

### Requirement: One title of a list-detail names the screen

At every width a `ListDetail` SHALL have at most one title at the level that names the screen, `headingLevel`, 1 by default
and taken by its constructor and its factory. The compact shape's one title SHALL be at that level. In the wide shape the
list's title SHALL be at that level and the detail's at the next one down, 6 at most, and where the list draws no title,
with no builder or with one that returns nothing, or draws a text with no words,
the detail's SHALL be at that level. A number outside 1 to 6 SHALL be
refused by the constructor. Headings the app writes inside the panes SHALL keep the level the app gave them.

#### Scenario: Both panes on screen

- **WHEN** `ListDetail(list, detail, listTitle: () => "Inbox", title: () => "Message detail")` is read on a wide window
- **THEN** on both targets "Inbox" is the one level-1 heading and "Message detail" is a level-2 heading, an `h1` and an
  `h2` on the web

#### Scenario: One pane on screen

- **WHEN** the same list-detail is read on a phone, with the item open and with nothing chosen
- **THEN** the title of the pane on screen is the one level-1 heading, "Message detail" and "Inbox"

#### Scenario: A list with no title

- **WHEN** the list's title builder returns nothing and the detail's returns "Message detail", on a wide window
- **THEN** "Message detail" is the one level-1 heading

#### Scenario: A list title with no words

- **WHEN** the list's title builder returns `""` and the detail's returns "Message detail", on a wide window
- **THEN** the list's bar is drawn, and "Message detail" is the one level-1 heading

#### Scenario: Under a bar of the app's own

- **WHEN** an app writes `AppBar("Mail")` over a `ListDetail(…, headingLevel: 2)` on a wide window
- **THEN** the list's title is a level-2 heading and the detail's a level-3 one, and "Mail" is the one level-1 heading
