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

Each family's file SHALL name, on `# owns:` lines, the components it holds and the item types that carry text
through them. The test SHALL fail when a component of the catalog, or an item type with an entry, is owned by no
family or by more than one, when an entry sits in a file that does not own its type, and when a file owns a name
that is neither a component nor an item that carries text.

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

### Requirement: An input or a picker takes its family's record as its style

Each of `TextInput`, `SearchField`, `Select`, `FormInput`, `FileUpload`, `DatePicker`, `TimePicker` and
`DateTimePicker` SHALL take `style`, an `InputTheme`; `Calendar` SHALL take a `CalendarTheme`;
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
