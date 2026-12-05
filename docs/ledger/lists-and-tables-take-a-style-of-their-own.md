- **2026-12-02 · Lists and tables take a style of their own, and a table builders for its headings and cells**: a Task
  under #1551 ([#1614](https://github.com/eQuantic/equantic-ui/issues/1614)). `Accordion`, `Divider`, `List`,
  `ListDetail`, `ListItem` and `SwipeableRow` take a `ListTheme`, `Card` a `CardTheme`, and `Table` and `DataTable` a
  `TableTheme`, each laid over the theme's slot with the record's `Merge`. A `List` and a `ListDetail` hold what the
  developer built, so they lay their style over the theme's list slot for their subtree through a `Theme`, the first
  component of the SDK to place one, and a row's own style still wins. `Table` takes a header and a cell builder, and
  `DataTable` a header builder, which draw the content while the table keeps its chrome and a column's name stays the
  name its sort press is read by. `TableView` has no look of its own and keeps none. Placing a `Theme` showed two
  bugs no component had reached, fixed in the same pull request: a tree drawn once built the components under one
  with the outer theme ([#2081](https://github.com/eQuantic/equantic-ui/issues/2081)), and now draws with the
  subtree's theme, as a frame does; and a call to `theme.With(…)` crossed to the browser as a member its theme does
  not have ([#2082](https://github.com/eQuantic/equantic-ui/issues/2082)), so `AppThemeExtensions` is the runtime's.
