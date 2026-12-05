- **2026-12-05 · A list row, an accordion section and a revealed action take the developer's own content**: a Task under
  #1551 ([#1615](https://github.com/eQuantic/equantic-ui/issues/1615)). `ListItem`'s title and subtitle, `AccordionItem`'s
  title and `SwipeableRow`'s revealed action are nodes, each drawn in the look its component states on the box around
  it, so a string or a bare `Text` draws as it did. The action's `actionLabel` is `actionTitle`, since a label is the
  accessible name in this vocabulary. The row, the header and the action state no `Label`, so both targets name each
  by the words of its content, and a pressable row is read by its title and its subtitle together, as Flutter's
  `ListTile` merges them.
