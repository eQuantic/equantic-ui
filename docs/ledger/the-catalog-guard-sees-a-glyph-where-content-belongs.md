- **2026-12-05 · The catalog guard sees a member that takes only a glyph where content belongs**: a Task under #1545
  ([#2001](https://github.com/eQuantic/equantic-ui/issues/2001)). `CatalogCustomizationTests` named text and missing
  styles, and a member typed as a glyph, where Flutter takes whatever the developer builds, passed it unseen:
  `AppBar.Actions` and `NavItem.Icon` were two. It now measures a `glyph` kind beside `text`, an `Icons`, an
  `IconGlyph`, an `Icon` node or an `IconButton` in any shape a member can take, by the same walk text is measured
  by. It found fourteen on main, each listed with its reason: seven name a new Task,
  [#2091](https://github.com/eQuantic/equantic-ui/issues/2091), four the family slices that already promise them
  (#1611, #1613), and three are kept, the defaults an item's or a row's builder replaces and the glyph a tree draws
  beside a new item's name field.
