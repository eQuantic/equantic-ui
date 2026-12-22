## ADDED Requirements

### Requirement: An app bar takes its title, its leading and its actions as nodes

`AppBar` SHALL take `title` as a `VisualNode`, and `leading` (`VisualNode?`) and `actions`
(`IReadOnlyList<VisualNode>?`, any number of them) as constructor parameters its factory mirrors, in the order
`(title, leading, actions, style)`. It SHALL hand the title, on the box it already draws around it, the title's role,
the record's title type and one line, and hand the bar's contents, on the bar's own box, the title colour as their ink
and the 24dp icon size. The title SHALL be the screen's ONE level-1 heading through a `MergeSemantics(title, headingLevel: 1)` inside that box, named by whatever the title holds; no `Text` of the title SHALL be a heading of its
own, and the leading and the actions SHALL stay outside the heading. On the web a text title SHALL stay an `h1`.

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

### Requirement: A destination takes its icon and its selected icon as nodes

`NavItem` SHALL take `Icon` as a `VisualNode` and `SelectedIcon` as a `VisualNode?`, and keep `Label` (the
destination's name) and `BadgeCount` as they are. `BottomNavigation` and `NavigationRail` SHALL draw the selected icon
inside the pill when the destination is selected and one is given, and the icon otherwise, handing it on the pill's
own box the selection's tint and the slot's icon size. A node that names its own colour SHALL keep it. The badge, the
pill's fill, the pressed preview and the selection SHALL stay the component's, and the destination's accessible name
SHALL stay its `Label`. `NavigationRail` SHALL take `leading` as a constructor parameter after `destinationBuilder`.

#### Scenario: A curated glyph draws as the glyph did

- **WHEN** an app writes `BottomNavigation([new(Icon(Icons.Person), "Home"), new(Icon(Icons.Mail), "Inbox")
  { BadgeCount = 2 }, new(Icon(Icons.Search), "Search")], 1)`
- **THEN** each glyph is drawn at the slot's icon size, the selected one in `OnSubtle` and the others in
  `TextMuted`, the badge "2" sits over the second, and the Photon and semantic trees are the ones the variant pin
  records

#### Scenario: A pack glyph and a node of the developer's own

- **WHEN** a destination's icon is `Icon(packGlyph)` for a pack's `IconGlyph`, and another's is
  `Icon(Icons.Heart, color: brand)`
- **THEN** the pack glyph is drawn tinted by the selection, and the second keeps `brand` whether selected or not

#### Scenario: The selected icon is drawn only when selected

- **WHEN** a destination has `Icon = Icon(Icons.Heart)` and `SelectedIcon = Icon(Icons.HeartFilled)`
- **THEN** the pill draws `HeartFilled` while it is selected and `Heart` otherwise, on both targets

#### Scenario: One list in both arms of an adaptive shell

- **WHEN** one `NavItem` list, written once and built for each arm, is handed to a `BottomNavigation` and a
  `NavigationRail` inside an `AdaptiveNode`, as the `equantic-native` template's tabs shell does, and the
  selection changes in one arm
- **THEN** both arms draw every glyph on the web, each in the tint of its own arm's selection, Photon draws the arm
  its window selects, and every destination is pressable and named by its label

### Requirement: The navigation family's baseline keeps only its kept entries

After this change `navigation.baseline.txt` SHALL hold no entry owed to #1549: `Crumb.Destination`, `Crumb.Label`,
`NavItem.Label` and `Tabs.Labels` stay, each `kept:` with its reason.

#### Scenario: The title is no longer listed

- **WHEN** `CatalogCustomizationTests` runs without `EQ_UPDATE_CATALOG_CUSTOMIZATION`
- **THEN** it passes with `AppBar.Title` absent from the baseline, and fails naming `AppBar.Title` when the title is
  put back to `string`
