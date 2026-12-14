- **2026-12-09 · A button's, a field's and a revealed action's glyph take the developer's node.** `Button`'s leading,
  `IconButton`'s icon and selected icon, `TextInput`'s and `FormInput`'s leading, `CultureSwitcher`'s icon and
  `SwipeableRow`'s action icon each take a `VisualNode`, as a parameter of the constructor the factory mirrors, read
  back through a property with no public setter, the shape #2122 settles for every knob. Each component states the size and
  the colour it gave the glyph on the box around the node, so `Icon(Icons.X)` with no look of its own draws as the glyph
  did, on Photon and on the web, and an icon that names its own colour keeps it, which the icon button used to throw
  away. The seven `glyph` entries left the catalog's baselines, and the variant matrix moved only by the box around
  each icon, at the icon's own bounds. A glyph does not convert to a node, so each call that handed one writes
  `Icon(...)`, as Flutter asks, and the Upgrading page has the lines
  ([#2091](https://github.com/eQuantic/equantic-ui/issues/2091)).
