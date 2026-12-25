- **2026-12-22 · A list, a list-detail, a table's cell and a tree take every knob through their factory.** `ListItem`'s
  slots, their width, its subtitle's lines and its selected and disabled states, `ListView`'s size and overscan,
  `ListDetail`'s placeholder, list width and breakpoint, `TableViewCell`'s span, role, states and glide, `Navigable`'s
  label, role, header row, active cell and type-ahead, and every callback and value of `TreeView`, its width included,
  are constructor parameters after the ones each had, and the factories mirror them, so a screen writes
  `ListItem(name, address, leading: Avatar(name))` and never an initializer. The properties are read-only, the ones that
  were already constructor parameters included, no factory of the family sets anything but the node's key after `new`,
  every call site in the tree, the `dotnet new` templates included, passes the knobs by name, the vocabulary's
  `Navigable` and `TableViewCell` take them in the C# order, and the 13 lines leave `factory-knobs.baseline.txt`.
  Nothing draws differently: the parity fixture and the variant matrix did not move
  ([#2145](https://github.com/eQuantic/equantic-ui/issues/2145)).
