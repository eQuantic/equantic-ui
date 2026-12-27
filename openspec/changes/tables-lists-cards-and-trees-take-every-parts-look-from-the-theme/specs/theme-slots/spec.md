## ADDED Requirements

### Requirement: The table, list and card slots hold a record per component, whose parts are part looks

`TableTheme` SHALL hold a `TableLook` for `Table` and one for `DataTable`; `ListTheme` SHALL hold a record for the
list row, the divider, the accordion, the swipeable row and the tree; `CardTheme` SHALL hold a part look per
`CardKind`. Each record SHALL name its parts as `PartStyle`s, in a set at rest and a set for each condition the
component can be in, and its distances as numbers. A component SHALL lay them in one order: layer by layer (the
SDK's `Default`, the theme's slot, the nearest `Theme`'s, the instance's `style:`) the set at rest, then each
condition the part is in, in the order its record declares them, each across the layers. Hover, focus, pressed and
disabled SHALL be the part's own diffs. The three slots SHALL hold no loose member.

#### Scenario: A header from a design

- **WHEN** a theme states `Table = new TableTheme { DataTable = new() { Rest = new() { HeaderCell = new() { Type =
  new TypeStyle(11.5f, 14, FontWeight.ExtraBold, 0.6f, TypeScaling.Platform), Case = TextCase.Uppercase } } } }` and a
  page draws a `DataTable`
- **THEN** every heading is set 11.5 over 14 at weight 800 with a tracking of 0.6, in capitals, on the web and on
  Photon, a heading its `headerBuilder` draws included

#### Scenario: A selected row

- **WHEN** a theme states `Selected = new() { Row = new() { Background = green } }` for the `DataTable` and a page
  draws one selected row and one that is not
- **THEN** the first row is green and the second is not, on both targets

#### Scenario: A condition and a state at once

- **WHEN** the same theme states `Selected.Row.Hover = new PartDiff { Background = pale }`
- **THEN** a selected row under the pointer is pale, and a row that is not selected keeps its resting hover

#### Scenario: A list row's lines pick its set

- **WHEN** a theme states a container 56 tall in `Item.Rest`, 72 in `Item.TwoLine` and 88 with a padding of 12 above
  and below in `Item.ThreeLine`
- **THEN** a row with no subtitle is at least 56 tall, one with a subtitle of one line 72, and one with a subtitle
  of two lines 88 with 12 above and below

#### Scenario: A card's kinds

- **WHEN** a theme states `Card = new CardTheme { Container = new() { All = new() { Shape = ShapeScale.Medium },
  Filled = new() { Background = tone } } }`
- **THEN** every card has medium corners and only the filled one stands on `tone`

#### Scenario: An instance's style

- **WHEN** a `DataTable` is given `style: new TableTheme { DataTable = new() { RowMinHeight = 40 } }` under a theme
  whose rows are 52
- **THEN** that table's rows are at least 40 tall, every other look is the theme's, and another table on the page is
  drawn at 52

### Requirement: A header cell that sorts shows its own states, and the sorted look is laid over it

A `DataTable` heading whose column sorts SHALL show `HeaderCell`'s hover, focus and press, and a heading whose
column does not SHALL show none. The sorted column's `HeaderCell`, `SortIcon` and `Cell` SHALL take `Sorted` laid
over the set at rest, so a sorted heading under the pointer shows the hover of the sorted look.

#### Scenario: Hovered, sorted, and both

- **WHEN** a theme states `Rest.HeaderCell.Hover = new PartDiff { Background = wash }`,
  `Sorted.HeaderCell = new PartStyle { Foreground = ink, Hover = new PartDiff { Background = deep } }`, and a table
  has a sorted column, a column that sorts and one that does not
- **THEN** the sorted heading is in `ink` and turns `deep` under the pointer, the other heading that sorts turns
  `wash`, and the third does not change

### Requirement: A list says where the rule between its rows runs

`DividerTheme.BetweenRows` SHALL say where a `List` draws the rule under a row: `Content`, from where that row
starts its text to the end; `Padding`, inside the row's own padding at each end; `Full`, from edge to edge. A row's
leading `Icon` that names no size SHALL be measured at the size `Leading` states.

#### Scenario: The same list under two rules

- **WHEN** a list of rows with a leading icon of 24, a padding of 16 and a gap of 16 is drawn under `Content` and
  under `Padding`
- **THEN** the rule starts 56 from the start and runs to the end under the first, and starts 16 from the start and
  ends 16 from the end under the second, on both targets and right to left from the other side

### Requirement: A recipe names a role for each mode

`ThemeColor.ByMode(light, dark)` SHALL resolve to a colour whose light legs are `light`'s and whose dark legs are
`dark`'s, the contrast legs of each included, and SHALL cross to the browser in the theme's JSON.

#### Scenario: A border in dark only

- **WHEN** a card's look states `Border = new ThemeBorder(1, ThemeColor.ByMode(new ColorToken(Color.Transparent),
  ColorRole.Border))`
- **THEN** the card has no visible border in light, the theme's border colour in dark, and the theme's
  higher-contrast border colour in dark when the person asks for more contrast, on both targets

### Requirement: Each slot's default is what the components draw today, and Material's is its author's

`TableTheme.Default`, `ListTheme.Default` and `CardTheme.Default` SHALL state, in roles, what the nine components
drew before the records existed, and `PhotonTheme` SHALL answer them, so the variant matrix and the goldens do not
move. `MaterialTheme` SHALL state the data table from `md.comp.data-table`, the list item from `ListTokens` and
`ListItem.kt`, the divider from `DividerTokens`, and the three cards from their token files.

#### Scenario: Photon's tables, lists and cards are unchanged

- **WHEN** the variant matrix and the goldens of the nine components are run under `PhotonTheme`
- **THEN** no pin and no golden moves

#### Scenario: Material's elevated card

- **WHEN** an elevated card is drawn under `MaterialTheme`
- **THEN** both targets draw it on `SurfaceContainerLow` with medium corners at elevation level 1, with no outline
  in light or in dark

#### Scenario: Material's selected list item

- **WHEN** a selected `ListItem` with a subtitle and a leading icon is drawn under `MaterialTheme`
- **THEN** it stands on `SecondaryContainer`, its title is in Body large and its subtitle in Body medium, and the
  title, the subtitle and the icon are on `OnSecondaryContainer`

#### Scenario: Material's data table

- **WHEN** a `DataTable` with a selected row is drawn under `MaterialTheme`
- **THEN** its header is 56 tall with headings in Title small on `OnSurfaceVariant`, as written, its rows are 52
  tall with a 1dp `OutlineVariant` rule between them, and the selected row stands on `SurfaceVariant`
