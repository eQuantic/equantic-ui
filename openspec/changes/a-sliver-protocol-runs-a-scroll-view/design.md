## Context

`ListView` (`src/eQuantic.UI.Components/ListView.cs`) windows in its build: it keeps the `ScrollView`'s offset and
viewport from `OnScrolled` and `OnViewportChanged`, computes the first and the last visible row with an overscan,
builds those rows between two spacers, and builds again only when that range moves. `TableView`, `TreeView` and
`CodeBlock` window the same way. No node builds during layout: `docs/ELEMENT-TREE-PLAN.md` reserves that for an
element kind of its own, and a node holds at most one deferred slot.

## How Flutter solves it

A `CustomScrollView` hands its viewport a list of slivers. The viewport lays them out in order, giving each a
`SliverConstraints` (its `scrollOffset`, the `remainingPaintExtent`, the `crossAxisExtent`, and a cache extent built
beyond the edges) and reading back a `SliverGeometry` (`scrollExtent`, `paintExtent`, `maxPaintExtent`); a
`SliverList` creates its children during that layout as they come into the cache extent. `ListView` is a
`CustomScrollView` of one `SliverList`. `docs/FLUTTER-PARITY.md`'s `RenderSliver` row points at that protocol.

## Decisions

### 1. The protocol runs in the build pass

Flutter's slivers create their children in layout. Here nothing builds in layout yet, and the windowers already
run in the build from what the realized frame reports. So `CustomScrollView` runs the protocol in its build, on the
`ScrollView`'s offset and viewport, exactly as `ListView` does: the first frame builds against a guess, the realized
frame reports the true viewport and offset, and the next frame builds the corrected windows. Every target runs the
same transpiled code, and no realizer changes. That is the difference the `RenderSliver` row states: the contract
is Flutter's, and windowing happens in the build, not in layout.

### 2. The protocol's types

- `SliverConstraints(scrollOffset, remainingPaintExtent, remainingCacheExtent, viewportExtent, cacheExtent)`: how
  far the view has scrolled past the sliver's start (zero while the sliver starts below the top), how much viewport
  remains from where the sliver appears, how much of the viewport and of the cache beyond its far edge remains from
  there, the viewport's whole extent, and how far beyond each edge the view keeps content built. The remaining cache
  is Flutter's `remainingCacheExtent`, measured from the scroll offset: without it, a sliver that starts below the
  viewport could not tell 100 points past the edge from 10,000, and would build into a cache it lies beyond.
- `SliverGeometry(scrollExtent, paintExtent, firstBuilt, lastBuilt)`: the extent the sliver occupies, the part of it
  in view, and the range of its children it builds (empty for a sliver that builds none). The built range is ours:
  it is how the scroll view knows a scroll moved no window, and builds nothing, as `ListView` does today.
- `Sliver`, abstract, with `Layout(SliverConstraints) -> SliverGeometry` and `Build(SliverConstraints) ->
  VisualNode`, whose built node spans the sliver's whole scroll extent (what is not built is a spacer).

These are components, transpiled, so an app's own sliver crosses to the browser as the catalog's do. The
cross-axis extent joins the constraints with #2066, the grid that needs it.

### 3. `SliverList` answers its geometry by arithmetic

A list of a fixed `itemExtent` places item `i` at `i * itemExtent`; one of an `itemExtentBuilder` keeps the prefix
sums of the extents it has asked for, so the first item in view is a binary search and the scroll extent is the last
sum. Neither measures a child: the extents are the app's statement, as Flutter's `itemExtent` and
`itemExtentBuilder` are. A list whose items measure themselves needs measurement in layout and waits with it.

### 4. `ListView` keeps its shape

`ListView(count, itemExtent, itemBuilder)` builds a `CustomScrollView` of one `SliverList` with its overscan, width
and height, and its pinned tests stay as they are: ten thousand rows cost a screenful, the scrollbar sees the whole
list, and pixels scroll without a build until the window moves.

## Risks / Trade-offs

- **One frame against a guess.** As `ListView` today, the first frame builds a spare screenful before the viewport is
  known. A sliver list after a tall one starts outside the guess and builds nothing until the report arrives, which
  the next frame corrects.
- **An extent builder is called for every index once.** The prefix sums cost the count once, then a search per
  scroll; a list of a million variable extents pays that million once.
