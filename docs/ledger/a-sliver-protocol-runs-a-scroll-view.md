- **2026-12-01 · A sliver protocol runs a scroll view, and a list is its first sliver**: `CustomScrollView` lays its
  slivers out in order from its scroll view's offset and viewport, each handed a `SliverConstraints` and answering a
  `SliverGeometry`, and each builds only what it shows with the cache extent around it, so a list after a list in one
  scroll view builds its own window. `SliverList` takes its items' extent fixed or from an extent builder, and finds
  its window by arithmetic. An app writes its own sliver by deriving from `Sliver`. `ListView` is a scroll view of one
  list. The protocol runs in the build pass, where the catalog's windowed lists already ran, and the `RenderSliver`
  row of the parity table reads SAME with that difference
  ([#2065](https://github.com/eQuantic/equantic-ui/issues/2065), the first slice of
  [#1557](https://github.com/eQuantic/equantic-ui/issues/1557)).
