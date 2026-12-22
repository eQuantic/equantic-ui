## Context

#1580's decisions 5 to 7 give every family the same shape: the instance's `style` is the family's slot record,
resolved as `XTheme.Merge(theme.X, Style)`, a repeated part has a builder named after it, and both are constructor
parameters. #1606 and #1612 applied it to components that draw everything they show. This family has two that draw
what the developer built: a `List` holds `ListItem` components, and a `ListDetail` holds panes the app builds.

## Decisions

### 1. A container lays its style over the subtree it holds

A `List`'s look is its rows' and its dividers'. Its dividers are its own, but its rows are components the developer
built, each reading the theme's `List` slot where it stands (`context.Theme` is positional, E5). So the list does what
§3.10 gives a subtree: it builds under `Theme(theme.With(list: ListTheme.Merge(theme.List, Style)), …)`. Every row
and every divider below reads the list's style laid over the slot, and a row's own `Style` is laid over that in turn,
so a row still wins. With no style, the list builds no `Theme`, and its tree is today's.

A `ListDetail` does the same for its panes: its look is the hairline between them, and the lists the app puts in
them take its style too, as Flutter's `ListTileTheme` reaches every tile below it.

Rejected: a list that copies each row with its style merged in. A `ListItem` is a component the developer may keep and
hand to two lists; copying it means listing every member it has, and the next member added would be forgotten.
Rejected: a list whose style reaches only its dividers. `List(items, style: new ListTheme { ItemHeight = 60 })` would
then do nothing to the rows, a knob that does nothing.

### 2. A table's builders draw content, the table keeps the chrome

As #1612's menu items: the builder takes the index (a row and a column for a cell) and returns what the heading or
the cell shows. The table keeps the grid and its tracks, the cell's padding and alignment, the hover, and on a data
table the sort press, the chevron, the column's move and its resize handle. The column's `Header` stays the name a
reader hears for the press ("Sort by Amount") and for the moved column, so `DataColumn.Header` is the column's
name, as `MenuItem.Label` is the item's. The content takes the heading's colour, the sorted one for the sorted column,
through `BoxStyle.Foreground`, and the heading's type through `BoxStyle.Content`, so a `Text` in it that names no look
reads as the heading did. The upper case the slot asks for is the string's: a builder's content is drawn as the
builder wrote it.

### 3. A virtualised table has no look of its own

`TableView` builds only the cells in view, each one the app's cell builder returns, in a viewport that draws no fill,
no padding and no line. `ListView`, its list sibling, is in the baseline as `kept:` for that reason, and `TableView`
joins it rather than taking a style nothing would read.

### 4. The first component to place a `Theme`

A `List` with a style is the first component of the SDK to place a `Theme`, and it met two paths no app had
reached. The server draws a page through a frame, whose positions read the theme above them, but a tree drawn once
(`WebRealizer.Lower`, which `VisualNodeComponent` and the parity fixture's comparison use) built the components under a
`Theme` with the outer theme. It now lowers the subtree with a context that holds the theme, as it already does for
an `InFlow`, so the markup drawn once is the frame's. And `theme.With(…)` in code that crosses to the browser went as
a member of the theme, which the browser's theme does not have. `AppThemeExtensions` is marked `[RuntimeProvided]`,
so the call goes to the twin the runtime already exports, with the theme first, as `VisualNodeExtensions` goes.

