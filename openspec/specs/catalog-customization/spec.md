# catalog-customization Specification

## Purpose
What a component of the catalog owes a developer who customizes it: its content as a node, a builder for
what it repeats and its family's slot record as its own style (CLAUDE.md, "Every component is composed, and
takes the developer's content, builders and style"). This capability holds the guard that keeps the catalog
to it: what still takes text, and which components still lack a style, is a list per family that only
shrinks. The family slices add the requirements of each family's content, builders and style here.

## Requirements

### Requirement: The catalog's text content is a list that only shrinks

`CatalogCustomizationTests` SHALL fail when a component of the catalog, or an item type of the catalog that a
component takes through a constructor parameter or a property, has a member that carries text and that no
family's file under `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` lists. A member carries text
when it is a settable property the catalog declares, or a constructor parameter that no settable property of
its name carries, and its type is a `string`, a sequence of text, or a delegate that answers text. The failure
SHALL name the member and the family's file it belongs in. A member that takes a `VisualNode`, or a builder
that answers one, SHALL never be listed.

#### Scenario: A component gains a text property

- **WHEN** `Card` gains `public string? Footer { get; init; }` and no family's file lists `Card.Footer`
- **THEN** the test fails naming `Card.Footer  text` and `lists-and-tables.baseline.txt`

#### Scenario: A member that takes a node

- **WHEN** a component takes `VisualNode child` and `Func<int, VisualNode> rowBuilder`
- **THEN** the census names neither

### Requirement: Every component takes a style of its own, or is listed

The test SHALL fail when a component of the catalog has no constructor parameter `style` and property `Style` of
one type that is a slot record of the theme (a type `IAppTheme` answers, with a static `Merge` over two of it),
and no family's file lists the component's `style` entry. A `Style` the constructor cannot reach SHALL count as
none, because the factory mirrors the constructor.

#### Scenario: The family's record as the instance's style

- **WHEN** a component's constructor takes `ButtonTheme? style` and its `Style` property is a `ButtonTheme?`
- **THEN** the census lists no `style` entry for it

#### Scenario: A style only an initializer reaches

- **WHEN** a component has `public MarkdownTheme? Style { get; init; }` and no constructor parameter `style`
- **THEN** the census lists its `style` entry

### Requirement: Every component belongs to one family

Each family's file SHALL name, on `# owns:` lines, the components it holds and the item types that carry text or a
glyph through them. The test SHALL fail when a component of the catalog, or an item type with an entry, is owned by
no family or by more than one, when an entry sits in a file that does not own its type, and when a file owns a name
that is neither a component nor an item that carries text or a glyph.

#### Scenario: A new component nobody placed

- **WHEN** the catalog gains a component `Gauge` that no `# owns:` line names
- **THEN** the test fails naming `Gauge`, before it reads any entry

#### Scenario: An entry in another family's file

- **WHEN** `Card  style` is moved from `lists-and-tables.baseline.txt` to `navigation.baseline.txt`
- **THEN** the test fails naming `navigation.baseline.txt` and `Card  style`

### Requirement: Every entry is decided, and the list never grows by itself

An entry's reason SHALL name the issue that removes it (`#N`) or begin with `kept:` and a reason; any other
reason SHALL fail. An entry the census no longer measures SHALL fail until the list is regenerated. Regenerating
(`EQ_UPDATE_CATALOG_CUSTOMIZATION=1`) SHALL remove such entries, and owned names that are no longer measured,
keep every other line as written and where it was, and never add an entry.

#### Scenario: An undecided reason

- **WHEN** an entry's reason is `not looked at yet`
- **THEN** the test fails naming the entry

#### Scenario: A member that took a node

- **WHEN** a file lists `Card.Ghost  text  #1551` and `Card` has no such member
- **THEN** the test fails naming it, and regenerating removes that line and leaves the file otherwise as it was

### Requirement: The scan reaches every library that ships a component

The catalog SHALL be derived from the build output: every assembly beside the test that references the
vocabulary and ships a public, non-abstract `UiComponent`. The test SHALL fail when the scan does not reach
`eQuantic.UI.Components`, `eQuantic.UI.Charts` and `eQuantic.UI.Spreadsheets`, or finds 55 components or fewer.

#### Scenario: The libraries of today

- **WHEN** the test runs on main
- **THEN** the scan reaches the three libraries and more than 55 components

### Requirement: Buttons, selection controls and progress take their family's style

`Button`, `FormSubmit`, `IconButton`, `Chip`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`, `ProgressBar`,
`PullToRefresh` and `Skeleton` SHALL each take a constructor parameter `style` and a property `Style` of their
family's slot record (`ButtonTheme` for the first two, `IconButtonTheme`, `ChipTheme`, `SelectionControlsTheme`
for the four selection controls, `ProgressTheme` for the last three), and their factories SHALL mirror it. Each
SHALL resolve its slot as the record's `Merge` of the theme's slot under its own `Style`, on the web, in the
browser's twin and on Photon alike: a member the instance names wins, and a member it leaves null is the
slot's. A `ProgressBar` retained across its parent's builds SHALL adopt the style its parent hands it.

#### Scenario: The instance's member wins over the slot's

- **WHEN** a theme's `SelectionControls` slot names a checkbox box of 29 and a `Checkbox` is built with
  `style: new SelectionControlsTheme { Box = new DensityPair { Comfortable = 33 } }`
- **THEN** the checkbox's box is 33 wide on the web and on Photon, and no box of it is 29 wide

#### Scenario: A member the instance leaves null is the slot's

- **WHEN** a theme's slot names a radio ring of 29 and a `RadioGroup` is built with a style that names only its
  dot, 13
- **THEN** the group draws a ring of 29 and a dot of 13

#### Scenario: The submit button hands its style on

- **WHEN** a `FormSubmit` is built with `style: new ButtonTheme { MinWidth = 191 }` under a theme whose `Button`
  slot names 173
- **THEN** the button it builds is at least 191 wide, and nothing is 173

#### Scenario: A retained bar adopts a new style

- **WHEN** a `ProgressBar` built with a bar height of 7 adopts a configuration whose style names 11
- **THEN** its next build draws a bar 11 tall

### Requirement: A radio group's options take a builder

`RadioGroup` SHALL take `optionBuilder`, a `Func<int, VisualNode>` over an option's index, which draws what the
option shows in place of its name. The group SHALL keep its chrome: the ring, the row a press lands on, the one
Tab stop, and each option's name in `options` as that option's accessible name. A content that names no colour
SHALL take the option's colour, the primary text, or the muted text while the group is disabled. With no
builder, the group SHALL draw each option's name, as before.

#### Scenario: The builder draws, the name stays the radio's name

- **WHEN** a `RadioGroup(["Standard", "Express"], …, optionBuilder: i => new Text(shown[i]))` is drawn
- **THEN** the drawn texts are the builder's and not the names, and the radios a reader meets are named
  "Standard" and "Express", on the web and on Photon

#### Scenario: The content takes the option's colour

- **WHEN** the same group is disabled
- **THEN** the builder's text, which names no colour, is drawn in the theme's muted text

### Requirement: An input or a picker takes its family's record as its style

Each of `TextInput`, `SearchField`, `Select`, `FormInput`, `NumberInput`, `MoneyInput`, `FileUpload`, `DatePicker`,
`TimePicker` and `DateTimePicker` SHALL take `style`, an `InputTheme`; `Calendar` SHALL take a `CalendarTheme`;
`SegmentedControl`, `Stepper` and `CultureSwitcher` SHALL take a `SegmentedTheme`. The component SHALL lay the record over its
theme's slot with the record's `Merge`, so a member the instance sets wins and a member it leaves null is the
theme's. A component that composes another SHALL hand its style down. With no style, the output SHALL be what
it was.

#### Scenario: A field with the brand's border

- **WHEN** a theme's input border is gray and a `TextInput` is given `style: new InputTheme { BorderColor = Brand }`
- **THEN** that field's border is the brand's color, on the web and on Photon, and every other field's stays gray

#### Scenario: A form field hands its style to its input

- **WHEN** a `FormInput` is given an `InputTheme` with a fill
- **THEN** the `TextInput` it draws takes that fill

#### Scenario: A typed input hands its style to its input

- **WHEN** a `NumberInput` or a `MoneyInput` is given an `InputTheme` with a border colour
- **THEN** the `TextInput` it draws takes that border, and a sibling with no style keeps the theme's

### Requirement: A calendar picker takes its panel's record beside its field's

`DatePicker` and `DateTimePicker` SHALL take `calendarStyle`, a `CalendarTheme`, laid over the theme's calendar
slot for the panel they open, beside `style` for the field.

#### Scenario: A date picker's panel in another fill

- **WHEN** a `DatePicker` is given `calendarStyle: new CalendarTheme { PanelFill = Surface }` and opened
- **THEN** its panel is drawn in that fill, and its field keeps the theme's input look

### Requirement: A select and a segmented control draw their parts with a builder

`Select` SHALL take `optionBuilder`, and `SegmentedControl` SHALL take `segmentBuilder`, each a
`Func<int, VisualNode>` over the part's index. The component SHALL draw the builder's node as the part's
content inside the part's own chrome, and the part's text SHALL stay its accessible name. A select's index SHALL
be the one `selectedIndex` and `onChanged` count, the ungrouped options first and then each group's in order.

#### Scenario: Options with a flag

- **WHEN** a `Select` of three currencies is given an `optionBuilder` that answers a row with a flag and the
  currency's name, and is opened
- **THEN** each option shows that row, its accessible name is the currency's name, and choosing the second
  calls `onChanged(1)`

#### Scenario: A grouped select counts across its groups

- **WHEN** a `Select` has one ungrouped option and a group of two, and an `optionBuilder`
- **THEN** the builder is asked for indexes 0, 1 and 2, the group's options being 1 and 2

### Requirement: A navigation component takes its family's record as its style

Each of `Tabs`, `AppBar`, `BottomNavigation`, `NavigationRail`, `Breadcrumb`, `Pagination` and `PageIndicator`
SHALL take `style`, a `NavigationTheme`, as a constructor parameter its factory mirrors. The component SHALL lay
the record over its theme's navigation slot with the record's `Merge`, so a member the instance sets wins and a
member it leaves null is the theme's, and every part it draws SHALL read the merged record. With no style, the
output SHALL be what it was.

#### Scenario: A taller tab strip

- **WHEN** a theme's navigation slot sets `TabHeight = 48` and a `Tabs` is given
  `style: new NavigationTheme { TabHeight = 56 }`
- **THEN** that strip is 56 high, on the web and on Photon, and every other strip stays 48

#### Scenario: A rail without its trailing edge keeps the theme's other members

- **WHEN** a theme's navigation slot sets `RailBorderWidth = 1` and `RailWidth = 88`, and a `NavigationRail` is
  given `style: new NavigationTheme { RailBorderWidth = 0 }`
- **THEN** that rail draws no trailing edge and is still 88 wide

#### Scenario: A pagination's style reaches its page cells

- **WHEN** a `Pagination` of five pages is given `style: new NavigationTheme { PageCellSize = 40 }`
- **THEN** every page number's cell and the ellipsis' are 40 by 40, not only the gaps between them

#### Scenario: Breadcrumb, Pagination and PageIndicator are reached by their factories

- **WHEN** a page that imports the declarative surface writes `Breadcrumb(crumbs, style: s)`,
  `Pagination(70, 3, onChanged, style: s)` and `PageIndicator(5, 1, style: s)`
- **THEN** each builds the node `new` builds with the same arguments

### Requirement: A tab strip, a destination bar, a rail and a breadcrumb draw their parts with a builder

`Tabs` SHALL take `tabBuilder`, `BottomNavigation` and `NavigationRail` SHALL take `destinationBuilder`, and
`Breadcrumb` SHALL take `crumbBuilder`, each a `Func<int, VisualNode>` over the part's index in the list the
component was given. The component SHALL draw the builder's node as the part's content inside the part's own
chrome (a tab's indicator and pressed fill, a destination's pill with its glyph, badge and selection, a
breadcrumb's separators and its ancestors' links), and SHALL hand that content the colour and the type the
part's own text was drawn with. The part's text SHALL stay its accessible name. With no builder, the part SHALL
draw its text as before.

#### Scenario: Tabs drawn by a builder

- **WHEN** a `Tabs` of three labels is given a `tabBuilder` that answers a row with an icon and the label's text
- **THEN** each tab shows that row above the indicator, the selected tab keeps its indicator, each tab's
  accessible name is its label, and pressing the second calls `onSelect(1)`

#### Scenario: A builder's text takes the part's look

- **WHEN** a `Tabs` is given `tabBuilder: i => Text(labels[i])`, a text that names no colour and no type
- **THEN** the selected tab's text is drawn in the selected tab's colour and weight, and the others in the
  inactive colour and weight, as the strip with no builder draws them

#### Scenario: A destination keeps its pill

- **WHEN** a `BottomNavigation` or a `NavigationRail` of three `NavItem`s is given a `destinationBuilder`
- **THEN** each destination shows its glyph in the pill and the builder's node under it, the selected one keeps
  its pill's fill, and each destination's accessible name is its item's `Label`

#### Scenario: Crumbs drawn by a builder keep their links

- **WHEN** a `Breadcrumb` of `Crumb("Home", "/")`, `Crumb("Payments", "/payments")` and `Crumb("Refund 42")` is
  given a `crumbBuilder` that answers an icon for the first crumb and a text for the others
- **THEN** the separators still stand between the crumbs, the first two are links to `/` and `/payments` named
  `Home` and `Payments`, and the last is not a link

### Requirement: Dialogs, menus and notices take their family's style

`Avatar`, `Badge`, `EmptyState`, `Banner`, `Toast`, `CookieConsent`, `Dialog`, `BottomSheet`, `Drawer`, `Menu`,
`ContextMenu`, `Popover` and `Tooltip` SHALL each take a constructor parameter `style` and a property `Style` of
their family's slot record (`BadgeTheme` for the first three, `NoticeTheme` for the next three, `ModalTheme` for
the three surfaces, `MenuTheme` for the last four), and their factories SHALL mirror it. Each SHALL resolve its
slot as the record's `Merge` of the theme's slot under its own `Style`, on the web, in the browser's twin and on
Photon alike: a member the instance names wins, and a member it leaves null is the slot's. A `Menu` or a
`ContextMenu` retained across its parent's builds SHALL adopt the style its parent hands it.

#### Scenario: The instance's member wins over the slot's

- **WHEN** a theme's `Modal` slot names a dialog of at most 301 and a `Dialog` is built with
  `style: new ModalTheme { DialogMaxWidth = 333 }`
- **THEN** the dialog's card is 333 wide on the web and on Photon, and nothing of it is 301

#### Scenario: A member the instance leaves null is the slot's

- **WHEN** a theme's `Badge` slot names an empty state's glyph of 31 and an `EmptyState` is built with a style that
  names only its well, 79
- **THEN** the empty state draws a well of 79 and a glyph of 31

#### Scenario: An open menu's panel takes the menu's own width

- **WHEN** a theme's `Menu` slot names a minimum width of 211 and a `Menu`, or a `ContextMenu`, built with
  `style: new MenuTheme { MenuMinWidth = 233 }` is opened
- **THEN** its panel is 233 wide

#### Scenario: A retained menu adopts a new style

- **WHEN** an open menu, kept across its parent's rebuild, is handed a configuration whose style names a minimum
  width of 233 where the slot names 211
- **THEN** its panel is 233 wide after the rebuild

### Requirement: A menu's items take a builder

`Menu` and `ContextMenu` SHALL take `itemBuilder`, a `Func<int, VisualNode>` over an item's index, which draws what
the item shows in place of its glyph and its label. The menu SHALL keep the row: its height, the keyboard's
highlight, the press and the menu item's role, and each item's `Label` as that item's accessible name. A content
that names no colour SHALL take the item's colour, the destructive one for a destructive item and the primary
text otherwise. With no builder, the menu SHALL draw each item's glyph and label, as before.

#### Scenario: The builder draws, the label stays the item's name

- **WHEN** a menu of the items "Rename" and "Delete", built with `itemBuilder: i => new Text(shown[i])`, is opened
- **THEN** the drawn texts are the builder's and not the labels, and the menu items a reader meets are named
  "Rename" and "Delete", on the web, in the browser and on Photon

#### Scenario: The content takes the item's colour

- **WHEN** the item the builder draws is destructive
- **THEN** the builder's text, which names no colour, is drawn in the theme's destructive colour, and an ordinary
  item's is not

### Requirement: An input or a picker takes the developer's content as nodes

`TextInput`, `FormInput`, `NumberInput`, `MoneyInput`, `DatePicker`, `TimePicker` and `FileUpload` SHALL take
their title as a `VisualNode` named `title`, and `DateTimePicker` its two as `dateTitle` and `timeTitle`. The
fields SHALL take `helper` and `error` as nodes, `Select` SHALL take `hint` as a node for what its closed field
shows before a choice, and `FileUpload` SHALL take `hint` as a node. Each part SHALL hand its content the look the
component drew its text in (the role, the line limit, the colour), so a `string` or a bare `Text` SHALL be drawn as
the component's own text was, and a node that names its own look SHALL keep it.

#### Scenario: A string title draws as before

- **WHEN** a `TextInput` is given `title: "Email"`
- **THEN** the title is drawn in the `Label` role and the secondary colour, as the label string was, on the web and
  on Photon

#### Scenario: A select's hint with an icon

- **WHEN** a `Select` with no choice is given `hint: Row(children: [Icon(Icons.Search), "Choose a country"])`
- **THEN** its closed field draws the row in the field's role and the muted colour, and the field is named by it

#### Scenario: A select with no hint

- **WHEN** a `Select` with no choice is given no hint
- **THEN** its closed field shows the SDK's localized word for choosing, in the app's culture

### Requirement: A field's title names it and its helper describes it

A field's title SHALL name its entry, and its helper or error SHALL describe it, through the part that names or
describes the nearest nameable, resolved by the realizers after the tree is built, so a title that is a component
of the developer's own SHALL still name the field. Beside a title, the prefix and suffix SHALL be read where they
stand.

#### Scenario: A title that is a component

- **WHEN** a `TextInput` is given a title that is an app's own component drawing the words "Billing email"
- **THEN** a screen reader on the entry hears "Billing email", on the web and on Photon

#### Scenario: An error describes the field

- **WHEN** a `TextInput` is given `error: "Required"`
- **THEN** the entry is described by "Required", and the line below it announces it once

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

### Requirement: A button, a chip or a selection control takes the developer's content as nodes

`Button`, `FormSubmit` and `Chip` SHALL take what they show as a `VisualNode` named `child`, and `Checkbox` and
`RadioGroup` SHALL take theirs as a `VisualNode` named `title`. `Chip` SHALL take an `avatar`, a node drawn before
its child, in whose place a selected filter chip SHALL draw its check. Each component SHALL hand its content the look
it drew its text in (the role or type style, the line limit, the colour, and for a button or a chip the icon size),
so a `string` or a bare `Text` SHALL be drawn as the component's own text was, and a node that names its own look
SHALL keep it.

#### Scenario: A string child draws as before

- **WHEN** a `Button` is given `"Save"` as its child
- **THEN** the words are drawn in the size table's label style, on one line, in the variant's colour, as the label
  string was, on the web and on Photon

#### Scenario: A child with a badge

- **WHEN** a `Button` is given `Row(children: ["Inbox", Badge(count: 3)])` as its child
- **THEN** the button draws the row in its label's look, and the badge keeps its own

#### Scenario: A chip with an avatar

- **WHEN** an unselected filter chip is given `avatar: Avatar("AS")`, and then is selected
- **THEN** it draws the avatar before its child, and once selected the check in the avatar's place, at the same
  width

### Requirement: A control is named by its content

A `Button`, a `FormSubmit`, a pressable `Chip` and a `Checkbox` SHALL be named by the words of their content, as
both targets name a control that states no label, so a child that is a component of the developer's own SHALL still
name the control. A `Checkbox`'s title SHALL name it through a naming part inside it, so a part beside it SHALL NOT
take its name. A `RadioGroup`'s title SHALL name the group through the part that names the nearest nameable, and only
where the group stands: a disabled group, one with no handler and one with no options SHALL leave their heading as
text.

#### Scenario: A child that is a component

- **WHEN** a `Button` is given a child that is an app's own component drawing the words "Pay now"
- **THEN** a screen reader on the button hears "Pay now", on the web and on Photon

#### Scenario: A group named by its heading

- **WHEN** a `RadioGroup` is given `title: "Shipping"`
- **THEN** a screen reader on the group hears "Shipping", on the web and on Photon

#### Scenario: A heading beside titled checkboxes

- **WHEN** a `Group` holds a heading part "Notifications" and two checkboxes titled "Email" and "SMS"
- **THEN** the checkboxes are named "Email" and "SMS" and the group "Notifications", on the web and on Photon, with
  nothing refused

#### Scenario: A radio group that is no group

- **WHEN** a `Group` holds a heading part "Delivery" and a disabled `RadioGroup` titled "Shipping"
- **THEN** the group is named "Delivery" alone, on the web and on Photon

### Requirement: Lists and tables take their family's style

`Accordion`, `Divider`, `List`, `ListDetail`, `ListItem`, `SwipeableRow`, `Card`, `Table` and `DataTable` SHALL each
take a constructor parameter `style` and a property `Style` of their family's slot record (`ListTheme` for the first
six, `CardTheme` for the card, `TableTheme` for the tables), and the factories that mirror their constructors SHALL
take it too. Each SHALL resolve its slot as the record's `Merge` of the theme's slot under its own `Style`, on the
web, in the browser's twin and on Photon alike: a member the instance names wins, and a member it leaves null is the
slot's. An `Accordion` or a `DataTable` retained across its parent's builds SHALL adopt the style its parent hands it.
A `List` and a `ListDetail` SHALL lay their style over the theme's `List` slot for everything they hold, and a row's
own style SHALL win over its list's.

#### Scenario: The instance's member wins over the slot's

- **WHEN** a theme's `List` slot names a one-line row of 53 and a `ListItem` is built with
  `style: new ListTheme { ItemHeight = 61 }`
- **THEN** the row is 61 tall on the web and on Photon, and nothing of it is 53

#### Scenario: A member the instance leaves null is the slot's

- **WHEN** a theme's `Table` slot names a row of at least 47 and a `Table` is built with a style that names only its
  cell padding
- **THEN** the table's rows are at least 47 tall and padded as its style says

#### Scenario: A list's style reaches the rows it holds

- **WHEN** a `List` of two rows is built with `style: new ListTheme { ItemHeight = 61 }`, one row naming no style and
  the other `style: new ListTheme { ItemHeight = 71 }`
- **THEN** the first row is 61 tall and the second 71, and the divider between them takes the list's style

#### Scenario: A retained data table adopts a new style

- **WHEN** a `DataTable`, kept across its parent's rebuild, is handed a configuration whose style names a header
  fill the slot does not
- **THEN** its header is drawn in that fill after the rebuild

### Requirement: A table's headings and cells take builders

`Table` SHALL take `headerBuilder`, a `Func<int, VisualNode>` over a column's index, and `cellBuilder`, a
`Func<int, int, VisualNode>` over a row's and a column's index, and `DataTable` SHALL take `headerBuilder`. A builder
SHALL draw what a heading or a cell shows in place of its string. The table SHALL keep the grid, the cell's padding
and alignment, the hover, and on a data table the sort press, its chevron, the column's move and its resize handle;
a column's name SHALL stay the name its sort press and its moved column are read by. A content that names no colour
SHALL take the heading's colour, the sorted one for the sorted column. With no builder, the table SHALL draw the
strings, as before.

`Table` SHALL state the look its content takes once, on the box of the row that holds the cells and on the box of
the header that holds the headings, and SHALL place a text a builder returns as the grid's item itself, with no node
between the grid and the text, on the server, in the browser and on Photon, unless the text is cut to two or more lines
or filled with a gradient, whose drawing follows its own box. Those two and any other content SHALL keep their own size
at the start of their cell, whatever the width of the column and the height of the row, so a control is pressed where it
is drawn, a text cut to two lines shows two, and a gradient runs over the lines it fills. A body cell's content that names no
look SHALL be drawn in `BodyM` on one line, and a heading's in `Label` on one line in the heading's colour, as before.
A builder's single line of text wider than its column SHALL end in an ellipsis inside the column, on the web as on Photon,
as the table's own strings do, and every row's cells SHALL stand under the headings of their columns.

#### Scenario: The builder draws, the column's name stays the press's

- **WHEN** a `DataTable` whose "Amount" column sorts is built with `headerBuilder: i => new Text(shown[i])`
- **THEN** the drawn heading is the builder's text and not "AMOUNT", and the press a reader meets is named "Sort by
  Amount", on the web, in the browser and on Photon

#### Scenario: A cell builder draws the cells

- **WHEN** a `Table` of one row is built with `cellBuilder: (r, c) => new Icon(Icons.Check)` for its second column
  and its strings elsewhere
- **THEN** the second cell holds the icon and the others their strings

#### Scenario: The sorted heading's colour reaches the builder's content

- **WHEN** the column a builder draws is the sorted one
- **THEN** the builder's text, which names no colour, is drawn in the sorted heading's colour, and an unsorted
  heading's is not

#### Scenario: A builder's cell is the grid's item

- **WHEN** a `Table` of two columns and one row is built with `cellBuilder: (r, c) => new Text("alpha")` and
  `headerBuilder: c => new Text("Who")`, and lowered on the server and in the browser
- **THEN** each element the row's grid holds is the text's own element, written as `eq-type-bodym` and cut to one
  line, each element the header's grid holds is the heading's text, written as `eq-type-label`, and no element stands
  between a grid and a text, on both lowerings alike

#### Scenario: A control in a cell keeps its place

- **WHEN** a `Table` whose `cellBuilder` returns a `Checkbox` in its first column is served to a browser, and an editor
  opened in another cell of a row makes that row taller
- **THEN** the checkbox is pressed over the square it draws and nowhere else in the cell, and it stands where it stood
  before the editor opened, beside the words of its row, and on Photon its bounds are the same in a tall row as in a
  short one

#### Scenario: A text whose drawing follows its box keeps its height

- **WHEN** a `Table`'s `cellBuilder` returns a text with `maxLines: 2` and more words than two lines hold, and one filled
  with a gradient that runs down, in a row another cell makes 160 tall, and the table is served to a browser
- **THEN** the first is as tall as two of its lines with nothing drawn under them, and the second as tall as its one line,
  so the whole gradient shows in it

#### Scenario: The look a builder's content takes

- **WHEN** the same table is laid out on Photon
- **THEN** each cell's text is measured in `BodyM` on one line and each heading's in `Label` on one line, drawn in
  the heading's colour, and no box stands between a grid and a text

#### Scenario: A long cell stays in its column

- **WHEN** a `Table` of three equal columns, 400 wide, is built with a `cellBuilder` whose first cell of the first row
  is a single line wider than the table, and served to a browser
- **THEN** the three columns of every row are each a third of the width left after the gaps, the first cell's text
  ends in an ellipsis inside its column, every row's cells start where their headings start, and Photon lays the same
  columns at the same widths

### Requirement: Lists take the developer's content as nodes

`ListItem` SHALL take its `title` and `subtitle` as nodes, `AccordionItem` its `Title` and `SwipeableRow` its
`actionTitle` (in place of `actionLabel`), and the factories that mirror their constructors SHALL take them too. Each component SHALL state the look it hands that content on the box around
it, so a string or a `Text` that names no look SHALL be drawn as it was drawn when the content was a string, and a
node of the developer's own SHALL keep its own look.

#### Scenario: A row's title that is a node of the developer's own

- **WHEN** a `ListItem` is given `title: Row(children: [Text("Inbox"), Badge(3)])`
- **THEN** the row draws the text and the badge where its title was, on the web and on Photon

#### Scenario: A string draws as it did

- **WHEN** a `ListItem`, an `AccordionItem` and a `SwipeableRow` are given strings
- **THEN** their title, subtitle, header and action are drawn in the type, the colour and the number of lines they
  were drawn in when those were strings, on Photon and on the web

### Requirement: A list's controls are named by their content

A pressable `ListItem`, an `Accordion`'s header and a `SwipeableRow`'s revealed action SHALL state no `Label`, and SHALL
be named on both targets by the words of their content. A pressable row SHALL be read by its title's and its
subtitle's words, in that order.

#### Scenario: A row whose title is a component

- **WHEN** a pressable `ListItem`'s title is an app's own component that draws the words "Inbox", and its subtitle is
  "3 new"
- **THEN** a screen reader on the row hears "Inbox 3 new", on the web and on Photon

#### Scenario: An accordion header and a revealed action

- **WHEN** an `Accordion`'s item is titled by a component drawing "Shipping", and a `SwipeableRow`'s `actionTitle` is
  "Archive"
- **THEN** the header is named "Shipping" and the action "Archive", on the web and on Photon

### Requirement: The catalog's glyph content is a list that only shrinks

`CatalogCustomizationTests` SHALL fail when a component of the catalog, or an item type of the catalog that a
component takes through a constructor parameter or a property, has a member that carries a glyph and that no
family's file under `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/` lists as `glyph`. A member carries
a glyph when it is a settable property the catalog declares, or a constructor parameter that no settable property of
its name carries, and its type is an `Icons`, an `IconGlyph`, an `Icon` node or an `IconButton`, nullable or not, a
sequence of them, a map whose values are, or a delegate that answers one. The failure SHALL name the member and the
family's file it belongs in. A member that takes a `VisualNode`, or a builder that answers one, SHALL never be listed.

#### Scenario: A component gains a glyph property

- **WHEN** `Card` gains `public Icons? Leading { get; init; }` and no family's file lists `Card.Leading`
- **THEN** the test fails naming `Card.Leading  glyph` and `lists-and-tables.baseline.txt`

#### Scenario: Icon buttons and an icon node

- **WHEN** a component takes `IReadOnlyList<IconButton>? Actions` and `Icon? Illustration` as settable properties
- **THEN** the census names `Actions` and `Illustration` as `glyph`

#### Scenario: An item that carries only a glyph

- **WHEN** a component takes a list of an item type whose only content is an `IconGlyph`
- **THEN** the census names the item's member as `glyph`, under the item's type, and a family owns the item

#### Scenario: A member that takes a node

- **WHEN** a component takes `VisualNode? leading` and a get-only `Icons Shape`
- **THEN** the census names neither

### Requirement: Dialogs, notices, the empty state, the tooltip and the avatar take the developer's content as nodes

`Dialog` SHALL take its `title` and its `content` as `VisualNode`s, and each `DialogAction` SHALL take its button's
content as a `VisualNode` named `Child`. `Toast` SHALL take its `content` and its `action` as nodes, `Banner` its
`title` and `content`, `EmptyState` its `icon`, `title` and `content`, `Tooltip` its `message`, and `Avatar` an optional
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

### Requirement: A glyph slot takes the developer's node

`Button`'s `leading`, `IconButton`'s `icon` and `selectedIcon` (in place of `glyph` and `SelectedGlyph`), `TextInput`'s
and `FormInput`'s `leading`, `CultureSwitcher`'s `icon` and `SwipeableRow`'s `actionIcon` SHALL each take a
`VisualNode` as a parameter of the component's constructor, read back through a property with no public setter, and the
factories that mirror those constructors SHALL take it too. Each component SHALL state, on the box around the
node, the icon size and the colour it gave the glyph the member took, so an `Icon` that names no size and no colour
SHALL be drawn as that glyph was drawn, and a node that names its own SHALL keep it.

#### Scenario: An icon with no look of its own draws as the glyph did

- **WHEN** a `Button` is led by `Icon(Icons.Plus)`, an `IconButton` shows `Icon(Icons.Close)`, a `TextInput` is led by
  `Icon(Icons.Search)` and a `SwipeableRow`'s action shows `Icon(Icons.Check)`
- **THEN** each glyph is drawn at the size and in the colour the component gave its glyph when the member took one,
  at the same bounds, on Photon and on the web

#### Scenario: A node of the developer's own is drawn whole

- **WHEN** an `IconButton` is given an `Icon` that names its own colour, and a `TextInput` is led by a `Row` holding a
  `Text`
- **THEN** the icon button draws the icon in that colour, and the field draws the row where its leading glyph was, on
  Photon and on the web

#### Scenario: A selected icon button swaps its node

- **WHEN** an `IconButton` with a `SelectedIcon` is selected
- **THEN** it draws the selected node in the selected tint, and draws its `icon` when it is not selected

#### Scenario: A loading button keeps its spinner

- **WHEN** a `Button` led by a node is loading
- **THEN** the spinner takes the leading slot and the node is not drawn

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

### Requirement: A table is told what its rows are

A `Table` SHALL know a row by what `rowKey` answers for its index, so rows handed in another order are the same rows moved,
with what they hold. It SHALL keep a row as it was drawn while what `rowValue` answers for its index, the number of columns
and the table's style are equal to the ones before. Told neither, it SHALL draw every row each time it builds, and what it
draws SHALL be the same either way.

#### Scenario: An edit of one cell

- **WHEN** a table told its rows' keys and values builds again with one row's value changed
- **THEN** the cells of that row alone are drawn, on every target

#### Scenario: A sort

- **WHEN** the same table builds again with its rows in another order
- **THEN** no cell is drawn, and the keyboard stays in the row it was in
