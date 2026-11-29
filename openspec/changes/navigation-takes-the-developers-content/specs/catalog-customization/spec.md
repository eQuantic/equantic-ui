## ADDED Requirements

### Requirement: An app bar takes its title, its leading and its actions as nodes

`AppBar` SHALL take `title` as a `VisualNode`, and `leading` (`VisualNode?`) and `actions`
(`IReadOnlyList<VisualNode>?`) as constructor parameters its factory mirrors, in the order
`(title, leading, actions, style)`. It SHALL hand the title, on the box it already draws around it, the title's role,
the record's title type, one line and heading level 1, and hand the bar's contents, on the bar's own box, the title
colour as their ink and the 24dp icon size, without inserting a box of its own around any of them. It SHALL refuse a
fourth action where the list is assigned. A `string` title SHALL draw as the string title drew before this change: the
same Photon tree, the same semantic tree and the same CSS, with the colour class written on the box that hands it.

#### Scenario: A string title draws as before

- **WHEN** an app writes `AppBar("Inbox")`
- **THEN** the web lowers one `h1` reading "Inbox" in the title type on one line, the semantics announce
  `StaticText "Inbox" (level 1)`, and Photon lays out the same boxes the variant pin records

#### Scenario: A title that is a node

- **WHEN** an app writes `AppBar(Row(gap: Space.S2, children: [Icons.Mail, "Acme"]))`
- **THEN** on the web and on Photon "Acme" is the one level-1 heading, drawn in the title type and colour, and the
  glyph beside it is drawn at 24dp in the title colour and is not part of the heading

#### Scenario: A text in its own role inside the title is not a heading

- **WHEN** the title is `Row(children: ["Acme", Text("beta", TypeRole.Caption)])`
- **THEN** only "Acme" is a heading, and "beta" is drawn in `Caption`

#### Scenario: An action that is not an icon button

- **WHEN** an app writes `AppBar("Inbox", actions: [new IconButton(new Icon(Icons.Search), "Search"), "Help"])`
- **THEN** the icon button draws in its own tint as before, and "Help" is drawn in the bar's title colour after it

#### Scenario: A fourth action is refused where it is written

- **WHEN** an app writes `AppBar("X", actions: [a, b, c, d])` with four nodes
- **THEN** the constructor throws `ArgumentException` naming the three-action limit, before any build

### Requirement: A destination takes its icon and its selected icon as nodes

`NavItem` SHALL take `Icon` as a `VisualNode` and `SelectedIcon` as a `VisualNode?`, and keep `Label` (the
destination's name) and `BadgeCount` as they are. `BottomNavigation` and `NavigationRail` SHALL draw the selected icon
inside the pill when the destination is selected and one is given, and the icon otherwise, handing it on the pill's
own box the selection's tint and the slot's icon size. A node that names its own colour SHALL keep it. The badge, the
pill's fill, the pressed preview and the selection SHALL stay the component's, and the destination's accessible name
SHALL stay its `Label`. `NavigationRail` SHALL take `leading` as a constructor parameter after `destinationBuilder`.

#### Scenario: A curated glyph draws as before

- **WHEN** an app writes `BottomNavigation([new(Icons.Person, "Home"), new(Icons.Mail, "Inbox") { BadgeCount = 2 },
  new(Icons.Search, "Search")], 1)`
- **THEN** each glyph is drawn at the slot's icon size, the selected one in `OnSubtle` and the others in
  `TextMuted`, the badge "2" sits over the second, and the Photon and semantic trees are the ones the variant pin
  records

#### Scenario: A pack glyph and a node of the developer's own

- **WHEN** a destination's icon is a pack's `IconGlyph`, and another's is `Icon(Icons.Heart, color: brand)`
- **THEN** the pack glyph is drawn tinted by the selection, and the second keeps `brand` whether selected or not

#### Scenario: The selected icon is drawn only when selected

- **WHEN** a destination has `Icon = Icons.Heart` and `SelectedIcon = Icons.HeartFilled`
- **THEN** the pill draws `HeartFilled` while it is selected and `Heart` otherwise, on both targets

#### Scenario: One list in both arms of an adaptive shell

- **WHEN** one static `NavItem` list is handed to a `BottomNavigation` and a `NavigationRail` inside an
  `AdaptiveNode`, as the `equantic-native` template's tabs shell does
- **THEN** both arms draw every glyph on the web, and Photon draws the arm its window selects, each destination
  pressable and named by its label

### Requirement: The navigation family's baseline keeps only its kept entries

After this change `navigation.baseline.txt` SHALL hold no entry owed to #1549: `Crumb.Destination`, `Crumb.Label`,
`NavItem.Label` and `Tabs.Labels` stay, each `kept:` with its reason.

#### Scenario: The title is no longer listed

- **WHEN** `CatalogCustomizationTests` runs without `EQ_UPDATE_CATALOG_CUSTOMIZATION`
- **THEN** it passes with `AppBar.Title` absent from the baseline, and fails naming `AppBar.Title` when the title is
  put back to `string`
