## Prior art

Flutter's arithmetic was read in its 3.50.3 source for task 0.2 ("What was measured"), .NET MAUI's layouts and
handlers in its source at 11.0.20, and Blazor's `Virtualize` in ASP.NET Core's at v10.0.16, as `docs/PRIOR-ART.md`
lists them for scrolling ("Scrolling, slivers and virtualization"). What each costs the people who use it is this
design's judgement from that reading. Only the ideas are taken, never their code.

### Flutter

The question is about two of Flutter's three trees, and which one decides each half of the design.

- **The render tree owns the window.** `RenderSliverGrid` is a `RenderSliverMultiBoxAdaptor`: in `performLayout` it
  asks its delegate for a `SliverGridLayout` from the `SliverConstraints`, finds the first child for
  `scrollOffset + cacheOrigin` (`getMinChildIndexForScrollOffset`) and the last for the end of the cache
  (`getMaxChildIndexForScrollOffset`), lays the children out with tight constraints of the tile's two extents, and
  answers `computeMaxScrollOffset(childCount)` as its scroll extent. `SliverGridRegularTileLayout` is the one concrete
  layout: `crossAxisCount`, `mainAxisStride`, `crossAxisStride`, `childMainAxisExtent`, `childCrossAxisExtent`, and a
  `reverseCrossAxis` for right-to-left. Its indices are by ROW: the first index is `crossAxisCount × floor(offset /
  mainAxisStride)`, so a window always starts at a row's first tile (read in Flutter 3.50.3, task 0.2: the first index is
  `crossAxisCount * (scrollOffset ~/ mainAxisStride)` and the last `crossAxisCount * ceil(scrollOffset / mainAxisStride) - 1`).
- **The widget tree owns the configuration.** `SliverGrid.builder(gridDelegate:, itemBuilder:, itemCount:)` and its
  two delegates are immutable configuration: `SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount,
  mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent)` and
  `SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent, …)` with the same four. A tile's main-axis extent is
  `mainAxisExtent ?? childCrossAxisExtent / childAspectRatio`, and the defaults are an aspect ratio of 1 and spacings
  of 0. `shouldRelayout` lets a new delegate equal to the old skip layout. `GridView.count` and `GridView.extent` are
  a scroll view of one such sliver, as `ListView` is of one list.
- **The element tree is where Flutter builds lazily, in layout.** `SliverMultiBoxAdaptorElement.createChild` builds a
  child when the render object asks for it in the middle of `performLayout`. This SDK does not build during layout
  (`docs/ELEMENT-TREE-PLAN.md` §3.2): the window is found in the scroll view's build pass from the offset and the
  viewport the realized frame reported, as the `RenderSliver` row of `docs/FLUTTER-PARITY.md` states. The grid follows
  that row, not Flutter's mechanism.
- **The cross-axis extent is the viewport's size.** `RenderViewport` knows its own size from its box constraints and
  hands `crossAxisExtent` to every sliver in its `SliverConstraints`; no callback is involved because the sliver is
  laid out inside the viewport's layout. Here the slivers lay out in a build, so the size has to be REPORTED, and the
  only report the scroll view has today carries one number.
- **The maximum-extent count.** Read in Flutter 3.50.3 (task 0.2): `crossAxisCount = max(1, ceil(crossAxisExtent /
  (maxCrossAxisExtent + crossAxisSpacing)))`, with no clamp on the tile, while the member's own documentation says the
  tile's extent "is at most" the maximum. Measured below, that count draws tiles WIDER than the maximum whenever
  the width lies within one spacing above a multiple of `maximum + spacing`: at 630 points, a maximum of 200 and a
  spacing of 10, three tiles of 203.33 points.

Why Flutter got there, and what it costs: a delegate is a value an app replaces without subclassing the render
object, and `SliverGridLayout` is the seam a package (`flutter_staggered_grid_view`'s quilted and woven layouts)
plugs into. The cost is that a tile's extent must be known before the tile is built: a grid of tiles that size
themselves is not a `SliverGrid`, it is a masonry package's render object.

Parity rows today: `RenderSliver` SAME (run in the build), `CustomScrollView` SAME, `SliverList` PARTIAL, and
`SliverGridDelegateWithMaxCrossAxisExtent` (line 76) DIFFERENT, answered by `GridTrack.AutoFill(min)`, which bounds
the MINIMUM of a track as CSS `repeat(auto-fill, minmax(min, 1fr))` does, and is not virtualized. No row for
`SliverGrid` or the fixed-count delegate yet; this change adds them.

### .NET MAUI

`CollectionView` takes an `ItemsLayout`, and `GridItemsLayout(span, orientation)` lays its items out in `span`
columns (or rows), with `VerticalItemSpacing` and `HorizontalItemSpacing`. Virtualization is the platform's own: a
`UICollectionView` on iOS and the Mac (`GridViewLayout`, or `LayoutFactory2.CreateGrid` in the newer handler), a
`RecyclerView` with a `GridLayoutManager` on Android (`MauiRecyclerView`), and a list view base over WinUI's own on
Windows (`FormsGridView`), so the window, the recycling and the measurement are three implementations the app cannot see.
The span is a fixed count; a count that follows the width is the app's own code, a binding or a size-changed handler
that sets `Span`. An item's size is measured from the item itself (`ItemSizingStrategy`, the first item or all of
them), which is what lets a template size itself and what makes the scroll extent an estimate. The cost to its
users: no maximum-width grid without code-behind, spacing and sizing that differ by platform, and an extent that
jumps as items are measured.

### Blazor

`Virtualize<TItem>` windows ONE column: an `ItemSize` estimate (50 pixels by default), an `OverscanCount` (3 by
default), and two spacer elements before and after the rendered items that an `IntersectionObserver` watches
(`Virtualize.ts`); it corrects its estimate from the heights it measures after rendering. A grid is the app's CSS
around rows the app chunks itself (one `Virtualize` item per row of N cards, N chosen in C# or by a media query the
C# cannot read). The cost: the column count lives in CSS or in a JavaScript measurement the component model does not
see, and the windowing and the grid disagree the moment the CSS changes the count.

### What this design does better or differently

- **The count is computed once, in C#, and both targets draw the answer.** The delegate runs on Photon and, transpiled,
  in the browser; the web lowers a `Grid` of `CrossAxisCount` equal tracks, never `repeat(auto-fill, …)`. Blazor's
  and MAUI's apps compute the count in one place and lay out in another; here the window and the grid read the same
  `SliverGridLayout`, so they cannot disagree.
- **The maximum is a maximum.** Flutter's count can draw tiles wider than `maxCrossAxisExtent` (measured below);
  this delegate counts the trailing spacing and never does. One number apart from Flutter, stated in the parity row.
- **The extent is the app's statement, never measured**, as `SliverList`'s is: the scroll extent is exact from the
  first frame the width is known, where MAUI and Blazor estimate and correct it.
- **The sliver composes**: after a `SliverList`, inside a `SliverMainAxisGroup` under a pinned header, in one scroll
  view, which `CollectionView` and `Virtualize` cannot do with a list beside a grid.

## Context

The general capability: **a uniform grid of tiles, in a scroll view of slivers, that builds only the rows in
reach**, with its columns given as a count or as a maximum tile width. A photo wall after a list of albums is one test
of it, not its shape.

What the tree has (main at 8e59406c0, and PR #2426 at fbd72ae7a, read in its worktree):

- **The protocol.** `Sliver.Layout(SliverConstraints, SliverContext)` answers a `SliverGeometry` (`ScrollExtent`,
  `PaintExtent`, `FirstBuilt`, `LastBuilt`, `MaxScrollObstructionExtent`, `Inner`) and `Sliver.Build` writes a node of
  its whole extent, spacers for what it does not build. `SliverSequence` lays slivers out one after the other for
  `CustomScrollView` and `SliverMainAxisGroup`. `CustomScrollView` builds again only when a geometry's built range
  moves (`BuildsTheSameAs`) or the viewport changes.
- **`SliverList`** windows by arithmetic: from `ScrollOffset − CacheExtent` to `ScrollOffset + RemainingCacheExtent`,
  the last index found at `to − 0.001` so an item that starts exactly at the end of the cache is not built. The grid
  copies this, by rows.
- **The viewport report.** `ScrollView.OnViewportChanged` is `Action<float>`: Photon reports the scroll axis's bound
  every frame (`EmitVisitor.EmitScrollView`), the web reports `clientHeight` (or `clientWidth` on a horizontal view)
  when it changed, watched by a `ResizeObserver` (`scroll-viewports.ts`). `TableViewport.OnViewportChanged` is already
  `Action<Size>` on both targets, its twin typed `{ width, height }`.
- **`Grid`** (`Primitives/Nodes/Grid.cs`): column tracks, `Gap`, `RowGap`, auto-flow; CSS Grid on the web, a
  track-sizing pass on Photon. `GridTrack.Fixed(dp)` is one fixed track.

## Goals / Non-Goals

**Goals:**

- `SliverGrid` with Flutter's two delegates, windowed by rows, on both targets from one C# source.
- The cross-axis extent in the sliver constraints, from a viewport report of both extents.
- A sample of a list followed by a grid in one scroll view, on the web and on Photon, and the parity rows.

**Non-Goals:**

- Tiles that size themselves (a masonry or staggered grid). It needs a child laid out before its extent is known,
  which waits with building in layout, as the self-measuring list does (`SliverList`'s PARTIAL).
- A layout an app writes beyond the regular tile layout (`SliverGridLayout` subclassed, Flutter's quilted grids). The
  delegate is open; the layout it answers is a sealed record (decision 4).
- A horizontal `CustomScrollView`. The view scrolls vertically today; the constraints' names are the axis-neutral
  ones, so a horizontal view later hands its height as the cross-axis extent with no rename.
- Keyed tiles. A window that moves by a row hands each built tile's position to another index, as `SliverList` does
  today; keying the built children by index is one change for both slivers, not this one's (open question 4).
- A reader hearing "tile 5 of 1000" (Flutter's `addSemanticIndexes`): neither sliver states it yet.

## Decisions

### 1. A grid is a `Sliver`, and windows by rows in the build

`SliverGrid : Sliver`, sealed, beside `SliverList`. `Layout` asks the delegate for a `SliverGridLayout`, and:

| quantity | value |
|---|---|
| rows | `count == 0 ? 0 : (count − 1) / CrossAxisCount + 1` (integer division) |
| scroll extent | `rows == 0 ? 0 : max(0, rows × MainAxisStride − mainAxisSpacing)` |
| paint extent | `clamp(extent − ScrollOffset, 0, RemainingPaintExtent)` |
| from, to | `ScrollOffset − CacheExtent`, `ScrollOffset + RemainingCacheExtent` (as `SliverList`) |
| built | none when `count == 0`, `MainAxisStride <= 0`, `RemainingCacheExtent <= 0` or `from >= extent` |
| first row | `RowAt(max(0, from))` = `floor(offset / MainAxisStride)`, clamped to `rows − 1` |
| last row | `RowAt(min(extent, to) − 0.001)` |
| `FirstBuilt` | `firstRow × CrossAxisCount` |
| `LastBuilt` | `min(count − 1, (lastRow + 1) × CrossAxisCount − 1)` |

`Build` writes a full-width `Column`: a spacer of `firstRow × MainAxisStride`, a `Grid` of the built tiles, and a
spacer of `(rows − lastRow − 1) × MainAxisStride`. The three sum to the scroll extent exactly: the built block is
`builtRows × MainAxisStride − mainAxisSpacing` tall, and the spacing it lacks is the leading spacing the trailing
spacer covers.

Why rows: a window that starts mid-row would shift every tile's column on the next scroll. Flutter's indices are by
row for the same reason. Alternative rejected: windowing by tiles and padding the first row with empty cells; it
writes nodes for nothing and puts the column arithmetic in two places.

### 2. The viewport reports its `Size`, and the constraints carry `CrossAxisExtent`

`ScrollView.OnViewportChanged` widens from `Action<float>?` to `Action<Size>?`: both extents of the room inside the
scroller, reported when either changes. `SliverConstraints` gains `CrossAxisExtent` as its LAST member, with no
default value.

Last, and not beside `ViewportExtent`, because the C# compiler is not the only reader of a positional record. Its
twin's constructor gives every parameter a default (`crossAxisExtent: any = 0`), so a hand-written TypeScript spec
that builds constraints with the six arguments it passes today still compiles. With the member in the middle, its
sixth argument, the cache extent, would bind to `crossAxisExtent` and the cache would read 0, silently. At the end, every
existing call keeps its meaning, the C# sites fail to compile until they pass the width, and the TypeScript specs
that need a width say so by name.

Alternatives, with what each costs:

- **A second callback** (`OnViewportSizeChanged`) beside the float one: two channels for one fact, and a reader must
  learn which is live. Refused by principle 13.
- **A `LayoutBuilder` around the view** to learn its width: it measures the room OUTSIDE the scroller, so a classic
  scrollbar's width is counted on the web and the last column overflows, and on Photon it builds the view inside the
  layout pass. Refused.
- **A default of 0 for `CrossAxisExtent`**: a group or an app's sliver that forgets to pass it compiles and draws one
  column of nothing. A member with no default makes the compiler list every construction site. Refused for the
  instrument that fails.

The `TableViewport` already reports a `Size`, so the shape is a sibling's, and both twins already know it.

### 3. The maximum-extent delegate bounds the MAXIMUM, as Flutter's name says

`SliverGrid`'s maximum-extent delegate follows Flutter's semantics, not `GridTrack.AutoFill`'s. The issue names
Flutter's delegate; an app that ports a `GridView.extent` expects tiles no wider than the number it wrote, and the
`AutoFill` row exists precisely because its minimum is a different promise. `AutoFill` stays what a non-virtualized
`Grid` takes, and the two parity rows point at each other.

The count keeps the promise with spacing: `max(1, ceil((W + s) / (M + s)))` columns, since `n` tiles of width `w`
and `n − 1` spacings fill `W` when `w = (W − (n − 1)s) / n`, and `w <= M` holds exactly when `n >= (W + s) / (M + s)`.
Flutter's count (read in 3.50.3, `ceil(W / (M + s))`) is the same except within one spacing above a
multiple of `M + s`, where it draws tiles up to `s / n` wider than the maximum. Measured in single precision (below):
at 630, 200, 10, Flutter's draws 3 tiles of 203.33 and this one 4 of 150. Task 0.2 read that Flutter does not count
the spacing, so this decision stands and the parity row says DIFFERENT.

How both targets compute the same count: the delegate is C#, it runs on Photon as written and in the browser as its
transpiled twin, and every `float` is a single on both (`SinglePrecision` rounds each operation in the twin as
RyuJIT does). The count is decided once, from the same reported width, before either realizer sees a node.

### 4. The delegate is open, the layout is a record

`public abstract class SliverGridDelegate` with `public abstract SliverGridLayout GetLayout(SliverConstraints
constraints, SliverContext context)`; the two concrete delegates are sealed classes with Flutter's parameter names
and defaults, refusing a bad argument where it is written, as `SliverList` refuses its own. The context is passed
although Flutter's `getLayout` takes only the constraints: a delegate whose spacing is a theme step (open question
1) resolves it there, and adding it later would change every delegate an app wrote.

`SliverGridLayout` is a sealed record of Flutter's regular tile layout (`CrossAxisCount`, `MainAxisStride`,
`CrossAxisStride`, `ChildMainAxisExtent`, `ChildCrossAxisExtent`) with the row arithmetic as its members. It takes
Flutter's abstract name for the one layout that exists: a second layout (quilted tiles) would make it abstract and this
record one case, a break that is free in preview and that this change does not need to pay for in advance.

Tiles are tight, as Flutter's are: each built tile is a `Box` of exactly the two child extents around what the
builder returned, so a tile with a wide child neither widens its column nor grows its row.

### 5. What the web lowers it to: a `Grid` of the tracks the C# counted

Two designs were weighed for what `Build` writes.

- **A. One `Grid` of `CrossAxisCount` equal `GridTrack.Flex()` tracks**, `gap` the cross spacing and `rowGap` the main
  spacing, each tile a `Box` that fills its track's width and is `ChildMainAxisExtent` tall. On the web: `display:
  grid; grid-template-columns: repeat(4, 1fr); column-gap: 10px; row-gap: 10px`, the count written by the C#. On
  Photon: the grid's track pass dividing the same width the same way. Cost: one node per built row block, no change
  to `Grid`. Fixed tracks of `ChildCrossAxisExtent` were the first choice and are refused by task 0.3's measurement:
  the reported width is rounded, so tracks that sum to it overflow the scroller by the rounding.
- **B. A `Column` of `Row`s**, each a row of fixed `Box`es with a `Gap` between them. Cost: one more node per row,
  the row spacing spelled as spacers between rows, and the same overflow question.

A is chosen: one node holds the block, it is what the realizers already lower for a grid, and it names what the
content is. Neither asks the browser to count: `GridTrack.AutoFill`'s `repeat(auto-fill, minmax(…))` is not used,
because the count must equal the one the window was computed with. The browser divides its true width among the
C#'s count, so a tile's width can differ from `ChildCrossAxisExtent` by less than the rounding of the reported
width, and its height, the window and the count are the C#'s.

Neither design changes `Grid`'s or `GridTrack`'s signatures. #2468 makes `Grid`'s gaps a `Space` with an implicit
conversion from `float`, so `new Grid(columns, gap: crossSpacing, rowGap: mainSpacing)` compiles before and after it.

### 6. Before the viewport is reported

`CustomScrollView` builds its first frame against a viewport guess (`ViewportGuess`, 800 points, or `ListView`'s
dozen rows) until the realized frame reports one, and that is how a `SliverList` serves its first window from the
server. The grid serves its own the same way: for the cross axis the view takes its `Width` when it is a fixed size,
and otherwise a guess of its own, `CrossAxisGuess` (800 points, internal and set at construction as `ViewportGuess`
is). A page rendered on the server therefore holds the first window's tiles, and the client corrects the column count
on its first frame, once the viewport is reported. A fixed-count delegate never depends on the guess for its count, so
its served columns are its client's.

Refused: building nothing until the width is reported. It drew an honest first frame with no jump, but a page served
with an empty grid where the same page's list serves its rows, and a grid is as much a page's content as a list is.
A wrong guess costs one correction of the count, the same kind of correction a wrong `ViewportGuess` makes to a
list's window. Decided by the Release 1.0 coordinator, 2026-12-19.

### 7. Spacing is `float` points, Flutter's `double`

The delegates' spacings and extents are `float`, as `SliverList`'s extents are and as Flutter's are. The arithmetic
of decision 3 needs the number. Whether a delegate's spacing should take a `Space` once #2468 lands is open question
1; the `SliverContext` in `GetLayout` is what would resolve it.

## What was measured

`dotnet fsi`, .NET 10, `float32` throughout, the count of decision 3 against Flutter's remembered one. The script, in
full: `let n (e: float32) m s = max 1 (int (ceil (e / (m + s))))` beside `max 1 (int (ceil ((e + s) / (m + s))))`, and
the tile `(max 0.0f (e - s * float32 (n - 1))) / float32 n`:

| W | M | s | `ceil(W/(M+s))`: columns, tile | `ceil((W+s)/(M+s))`: columns, tile | `W/(M+s)` |
|---|---|---|---|---|---|
| 630 | 200 | 10 | 3, 203.333328 | 4, 150 | 3 |
| 620 | 200 | 10 | 3, 200 | 3, 200 | 2.9523809 |
| 600 | 200 | 0 | 3, 200 | 3, 200 | 3 |
| 300.3 | 100.1 | 0 | 3, 100.099998 | 3, 100.099998 | 3 (exact in single) |
| 1000 | 180 | 16 | 6, 153.333328 | 6, 153.333328 | 5.10204077 |
| 799 | 200 | 0 | 4, 199.75 | 4, 199.75 | 3.99499989 |
| 0 | 200 | 0 | 1, 0 | 1, 0 | 0 |

The first row is the case the spec's scenario and the A/B use. `300.3 / 100.1` was measured because a single-precision
quotient a hair above 3 would add a column; in `float32` it is exactly 3. The twin must give the same: task 3.5 puts
these cases in the conformance suite, executed on both sides.

Flutter 3.50.3 (the stable tag of 2026-12-10, commit 493b58a7f), `packages/flutter/lib/src/rendering/sliver_grid.dart`,
read for task 0.2:

- `SliverGridDelegateWithMaxCrossAxisExtent.getLayout`: `crossAxisCount = max(1, ceil(crossAxisExtent /
  (maxCrossAxisExtent + crossAxisSpacing)))`, `usableCrossAxisExtent = max(0, crossAxisExtent - crossAxisSpacing *
  (crossAxisCount - 1))`, `childCrossAxisExtent = usableCrossAxisExtent / crossAxisCount`, and no clamp to the
  maximum. Its documentation says the tile's extent "is at most" `maxCrossAxisExtent`, which the code does not keep
  when there is spacing: the case of decision 3.
- `SliverGridDelegateWithFixedCrossAxisCount.getLayout`: the same usable extent and tile, with the count as given.
- Both: `childMainAxisExtent = mainAxisExtent ?? childCrossAxisExtent / childAspectRatio`, the strides the extents
  plus the spacings, and the defaults `mainAxisSpacing = 0`, `crossAxisSpacing = 0`, `childAspectRatio = 1`,
  `mainAxisExtent = null`, each asserted non-negative (`childAspectRatio` and the maximum positive).
- `SliverGridRegularTileLayout`: the first index for an offset is `crossAxisCount * (scrollOffset ~/ mainAxisStride)`
  (0 for a stride under the precision tolerance), the last `max(0, crossAxisCount * ceil(scrollOffset /
  mainAxisStride) - 1)`, and the scroll extent `mainAxisStride * rows - mainAxisSpacing`, with `rows = (count - 1) ~/
  crossAxisCount + 1` and 0 for no child. A right-to-left cross axis only mirrors each tile's cross offset.

Task 0.3, in Chromium 156 (the desktop app's own browser, `Chrome/156.0.8078.129`, a device pixel ratio of 2), on a
scroller 801.5 CSS pixels wide with `overflow: auto` holding a CSS grid of fixed tracks that, with their gaps, sum to
its `clientWidth`:

- `clientWidth` reports 802, rounded from the laid-out 801.5 (`getBoundingClientRect().width`).
- For 4 tracks with a gap of 10 (193 each), 3 with 10 (260.67) and 4 with 0 (200.5), the last track ends 0.49 to
  0.5 pixels past the scroller's edge, and the scroller scrolls horizontally by 0.5 (`scrollLeft` set to 50 reads 0.5).
  `scrollWidth > clientWidth` reads false, because both are rounded, so it is the wrong instrument for this overflow.
  macOS draws overlay scrollbars, so no bar showed there. A system with classic scrollbars would draw one.

Fixed tracks are therefore refused (decision 5). Firefox and a device pixel ratio of 1 were measured for task 5.2, by
the permanent e2e assertion (`tests/e2e/tests/sliver-grid.spec.ts`; no workflow runs the e2e, so it is run by hand), on
the sample's page with its scroller 801.5 wide:

- With the flexible tracks this change writes, the last plate ends inside the 801.5 edge and `scrollLeft` set to 50
  reads 0, in chromium 145 and firefox 146, at a device pixel ratio of 1 and of 2.
- With six fixed tracks that sum, gaps included, to the reported 802, the last plate ends at 801.97 in chromium and at
  802 in firefox, at both ratios: past the edge, which is what the assertion catches. `scrollLeft` reads 0 there too, so
  on this page it is the plate's edge, and not the scroll, that tells the two apart.

The same browser, for the flex tracks decision 5 keeps: a grid 400 pixels wide, a gap of 10, four tracks, and a child
300 pixels wide in the first. Written `1fr` four times, as both web lowerings write `GridTrack.Flex()`, the tracks are
300, 23, 23 and 23 wide: CSS reads `1fr` as `minmax(auto, 1fr)`, so a track is never narrower than what its child
needs. Written `minmax(0, 1fr)`, they are 93 each, which is what Photon's `MeasureGrid` gives (each flexible track its
weighted part of the rest). That is a plain `Grid`'s case, whose items need not fill their column: filed as #2554, and
fixed on main by #2597.

It is NOT a `SliverGrid`'s, which an earlier version of this section said without measuring it. A tile is a `Box` that
fills its track, and the web writes what fills with a minimum width of 0. Measured on the sample's page, with the
tracks still written `1fr`: a child of 300 in the first of four plates leaves them 140 each, and with that minimum
taken away they are 300, 87, 87 and 87. Task 5.2's e2e holds the tile to it.

Task 3.1, on Photon: under a right-to-left `Directionality`, tile 0 is drawn at x 0, where the web's grid draws it on
the right. No Photon layout mirrors yet (`MeasureVisitor.MeasureGrid` places columns from the left, and
`TextDirectionPhotonTests` states it for all of them); #197 brings the text direction through Photon's layout. The case
pins what Photon draws today and is the test #197 flips. Nothing is filed against `Grid`.

Not measured, each with the task that measures it:

- Whether Photon presents the first frame, the one built against the cross-axis guess before the viewport report, in
  a window, and how the count's correction looks when the guess was wrong: UNMEASURED, task 5.4 (by eye in the Studio,
  and the host's frame count in the Photon test).

## What the review of the pull request found

Three defects of this change, each measured or read before it was fixed, and each with a test that fails without its fix:

- **A scrollbar that takes space made the grid build for ever.** Chromium with a scrollbar of 15 pixels, the wall's
  scroller 680 wide and 12900 tall: its content is 13046 tall laid out in 680 and 12776 in 665, so the bar came with the
  first and went with the second, and each was reported. 91200 mutations in 1.5 seconds with nobody touching the page.
  `reportViewport` now settles on the narrower width when the room goes back to what it was with the view's own box
  unchanged. `scrollbar-gutter: stable` was refused: it keeps a strip of every windowed list empty on every system
  whose scrollbars take space, for a case few contents meet.
- **A grid made wider at its end stood empty for a frame.** 590 to 680 at the end, in chromium: 0 plates in view in the
  frame after the resize, 30 in the next. The offset was past the new end until the browser's scroll event. The view now
  lays its slivers out at the farthest offset there is when the content ends before the one it has.
- **A delegate that answered no column divided by zero**, naming nothing. It is refused where its layout arrives.

## Risks / Trade-offs

- **A width change rebuilds the view.** Every report that moves the width by half a point builds again, as a height
  change does today. A window being resized by a drag builds on each step; the grid's build is a window of tiles, not
  the whole grid, so the cost is bounded by a screenful.
- **The breaking change reaches seven call sites** (`TreeView`, `CodeBlock`, `CodeEditor` ×2, `CodeDiff` ×3) and the
  runtime's specs. Each reads one extent of the size; the compiler lists every one.
- **PR #2426 merges first** and this change rebases on it (task 0.1). If it does not, the protocol members it names
  (`SliverContext`, `Overlap`) are not on main and this change waits.
- **#2468 lands on either side.** No signature of `Grid` moves here, and the grid's call compiles through the implicit
  conversion either way; whichever merges second rebases.

## Migration Plan

`ScrollView.OnViewportChanged = h => …` becomes `OnViewportChanged = viewport => … viewport.Height …`
(`viewport.Width` on a horizontal view). An app that constructs `SliverConstraints` itself passes the
`CrossAxisExtent` it was handed. The Upgrading page and the release notes carry both, from the `*REMOVED*` lines of
Primitives' and Components' public API files.

## Decided Questions

Decided by the Release 1.0 coordinator on 2026-12-19, and put before the maintainer, who can overrule them:

- **The maximum-extent delegate keeps the maximum** (decision 3): `max(1, ceil((W + s) / (M + s)))`. The member is
  named and documented as a maximum, so a tile of 203.33 under a maximum of 200 breaks the contract its name states.
  The parity row says DIFFERENT, with that reason and the line of Flutter's source task 0.2 reads, and a test pins the
  case of a width of 630, a maximum of 200 and a spacing of 10: four columns of 150, where Flutter's count draws three
  of 203.33.
- **A served page holds the grid's first window** (decision 6), as it holds a list's.

The rest, as recommended below:

1. **Should the delegates' spacings take a `Space` once #2468 lands?** Recommendation: not in this change. Flutter's
   are numbers, the arithmetic needs one, and `GetLayout` already receives the `SliverContext` that would resolve a
   step, so #2468's later slices can widen them without changing the delegate's abstract member.
2. **A new sample page, or the field guide's last section?** Recommendation: a page of its own (a list of recent finds
   followed by a wall of specimen plates), linked into the Studio as `FieldGuide.cs` is. Folding a grid into the field
   guide would move its collapse fixture and its tests, which pin #1558's behaviour.
3. **A server-rendered page whose grid has no fixed width.** Decided above: it serves the first window against
   `CrossAxisGuess`, and the client corrects the count.
4. **Keyed tiles.** Filed as #2525, a follow-up for both slivers, keying each built child by its index so a tile's
   state follows its index when the window moves, as Flutter's element children do.
