- **2026-11-28 · The navigation family takes a style of its own and builders for what it repeats**: `Tabs`, `AppBar`,
  `BottomNavigation`, `NavigationRail`, `Breadcrumb`, `Pagination` and `PageIndicator` take `style:`, a
  `NavigationTheme` laid over the theme's with its `Merge`, as the inputs take `InputTheme`. `Tabs` takes
  `tabBuilder`, the bottom bar and the rail take `destinationBuilder` and `Breadcrumb` takes `crumbBuilder`, each a
  `Func<int, VisualNode>` over the part's index, drawn inside the component's own chrome with the part's text kept
  as its accessible name. `Breadcrumb`, `Pagination` and `PageIndicator` gain the `UI` factories they lacked, which
  shadow their types' names where the declarative surface is imported. Each widened constructor replaced its old
  one, as a preview allows
  ([#1610](https://github.com/eQuantic/equantic-ui/issues/1610), under
  [#1549](https://github.com/eQuantic/equantic-ui/issues/1549)). Proposed and archived through OpenSpec
  (`openspec/specs/catalog-customization`).
