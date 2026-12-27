## ADDED Requirements

### Requirement: A picker's panel and its options are part looks of the field's slot

`InputTheme.Options` SHALL state the panel a `Select` and a `TimePicker` open: its `Container`, an option's `Row`,
`Label` and `Check` at rest, the sets laid over the option the keys stand on (`Highlighted`) and the chosen one
(`Selected`), a group's label, the gap to the field, the height it scrolls within, and how it enters and leaves.
Hover, pressed and disabled SHALL be the row's own diffs. `InputTheme` SHALL hold no loose member for a panel.

#### Scenario: A chosen option, and the one the keys stand on

- **WHEN** a theme states `Options = new() { Selected = new() { Row = new() { Background = tone } }, Highlighted =
  new() { Row = new() { Background = wash } } }` and a `Select` is open with one option chosen and the keys on
  another
- **THEN** the first row is on `tone` and the second on `wash`, on the web and on Photon, in a `TimePicker` too

#### Scenario: A theme with no check

- **WHEN** a theme's `Selected.Check` states a width and a height of zero
- **THEN** a chosen option has no check and no gap where it stood

#### Scenario: An instance's style

- **WHEN** a `Select` is given `style: new InputTheme { Options = new() { MaxHeight = 200 } }`
- **THEN** that select's panel scrolls within 200, and another select on the page is as the theme states

### Requirement: A calendar's day is a mark in a cell, and today and selected are laid over it

`CalendarTheme` SHALL state the calendar's parts (`Title`, `Weekday`, `Cell`, `Day`) at rest and the sets laid over
today's and the chosen day's, in that order. `Cell` SHALL state the grid's pitch and `Day` the mark. Where no layer
states a size for `Day`, the cell SHALL be the mark, one box; where one does, the mark SHALL be a box centred in the
cell and the whole cell SHALL be what is pressed. A day out of range SHALL take `Day`'s disabled look.
`CalendarTheme` SHALL hold no loose member.

#### Scenario: Today, the chosen day, and today chosen

- **WHEN** a theme states an outline in `Today.Day`, a fill and no outline in `Selected.Day`, and a month shows
  today, a chosen day, and then today chosen
- **THEN** today has the outline, the chosen day the fill, and today chosen the fill with no outline, on both
  targets

#### Scenario: A mark smaller than its cell

- **WHEN** a theme states `Rest = new() { Cell = new() { Width = 48, Height = 48 }, Day = new() { Width = 40, Height
  = 40, Shape = ShapeScale.Full } }`
- **THEN** the grid is 336 wide, each mark is a circle of 40 centred in its 48, and a press anywhere in the 48
  chooses the day

#### Scenario: A day out of range

- **WHEN** a calendar has a `max` and a theme states `Day = new() { Disabled = new PartDiff { Foreground = faint } }`
- **THEN** the days after `max` are in `faint`, take no press, and are not dimmed further

### Requirement: A file upload's drop area and rows are part looks, and a carried file lays a set over the area

`InputTheme.Upload` SHALL state the drop area, its title and hint, the announcement, and a file's row with its
name, status and reason, at rest; the set laid over while a file is carried over the area (`DraggedOver`); and the
set laid over a row whose upload failed (`Failed`). A disabled area SHALL take `Area`'s disabled look. The drop
area SHALL read nothing of the field's container.

#### Scenario: A dashed area that changes under a file

- **WHEN** a theme states `Rest.Area.Border = new ThemeBorder(1, ColorRole.BorderStrong, BorderLine.Dashed)` and
  `DraggedOver.Area = new PartStyle { Background = tone, Border = new ThemeBorder(2, accent) }`
- **THEN** the area is drawn with a dashed 1dp border, and with a solid 2dp border in `accent` on `tone` while a
  file is carried over it, on both targets

#### Scenario: A field's fill does not reach the area

- **WHEN** a theme states a fill for its fields' container and none for the upload
- **THEN** the drop area is drawn as `Default` states it

### Requirement: The pickers' defaults are what the components draw today, and Material's are its author's

`InputTheme.Default`'s `Options` and `Upload` and `CalendarTheme.Default` SHALL state, in roles, what the
components drew before the records existed, so the variant matrix and the goldens do not move under `PhotonTheme`.
`MaterialTheme` SHALL state the calendar from `DatePickerModalTokens` and `DatePicker.kt` and the options from
`MenuTokens` and `md.comp.outlined-select`.

#### Scenario: Photon's pickers are unchanged

- **WHEN** the variant matrix and the goldens of the six components are run under `PhotonTheme`
- **THEN** no pin and no golden moves

#### Scenario: Material's calendar

- **WHEN** a calendar showing today and a chosen day is drawn under `MaterialTheme`
- **THEN** both targets draw days in Body large, 48 apart, each mark 40 across; today with a 1dp outline and a
  numeral in the primary colour; and the chosen day on the primary colour under its on-colour

#### Scenario: Material's select

- **WHEN** a `Select` with a chosen option is open under `MaterialTheme`
- **THEN** its panel stands on `SurfaceContainer` with extra small corners at level 2, its rows are 48 tall in
  Label large, and the chosen row stands on `SurfaceVariant` with no check
