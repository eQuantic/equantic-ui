## Why

Closes #2066, the B slice of #1557 (a scroll view is composed of slivers, and a list and a grid inside it build only
what is visible), under #191 (the layout protocol), in the 1.0.0 milestone. It builds on the protocol #2065 put on
main and on the widening #1558 (PR #2426) brings: `Sliver.Layout` and `Sliver.Build` take a `SliverContext`, and
`SliverConstraints` carry an `Overlap`.

The capability is general: **a grid of tiles of one size, in a scroll view beside other slivers, that builds only the
rows a person can see**. Today an app that wants a photo wall, a product catalogue or an icon picker after a list has
two answers and both are wrong: the `Grid` node lays out every tile it holds (ten thousand tiles cost ten thousand
nodes on both targets), and `GridTrack.AutoFill` is a CSS idea that knows nothing of a viewport. #1557's done-when, a
list followed by a grid in one scroll view on both targets, cannot be met without it.

A grid that counts its columns from a maximum tile width needs the WIDTH it has. The scroll view reports only its
extent along the scroll axis today (`ScrollView.OnViewportChanged` is an `Action<float>`), so no sliver can know it.
Flutter hands it to every sliver as `SliverConstraints.crossAxisExtent`; this change does the same.

## What Changes

- **`SliverGrid(count, gridDelegate, itemBuilder)`**, Flutter's `SliverGrid.builder`: `count` tiles, laid out by a
  `SliverGridDelegate`, built by index, and only the rows in view and in the overscan are built. Its scroll extent is
  every row's, so the scrollbar measures the whole grid.
- **Flutter's two delegates**, as C# types:
  - `SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount, mainAxisSpacing, crossAxisSpacing, childAspectRatio,
    mainAxisExtent)`: that many columns sharing the width;
  - `SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent, mainAxisSpacing, crossAxisSpacing,
    childAspectRatio, mainAxisExtent)`: as many columns as keep each tile no wider than the maximum.
  Each tile's height is the `mainAxisExtent` when one is given, and its width over `childAspectRatio` otherwise.
  `SliverGridDelegate` is abstract, so an app derives a delegate of its own (a count by breakpoint, say).
- **`SliverGridLayout`**, what a delegate answers: the column count, each tile's two extents and the two strides, and
  the arithmetic that turns a scroll offset into a row and a row into its tiles, written once for both targets.
- **`SliverConstraints.CrossAxisExtent`**: the width a sliver has across the view's axis, handed by
  `CustomScrollView` and by `SliverMainAxisGroup` to every sliver. It has no default, so a construction site that
  forgets it does not compile.
- **`ScrollView.OnViewportChanged` reports the viewport's `Size`**, both extents of the room inside the scroller, as
  `TableViewport.OnViewportChanged` already does. The `Action<float>` shape goes.
- **A sample**, one file compiled into the dashboard and into PhotonDesktop's Studio, scrolls a list into a grid in
  one `CustomScrollView`.
- **`docs/FLUTTER-PARITY.md`** gains the `SliverGrid` row and the delegate rows, and the `GridTrack.AutoFill` row
  points at the delegate that now answers Flutter's `SliverGridDelegateWithMaxCrossAxisExtent`.

What a developer writes:

```csharp
CustomScrollView(
[
    new SliverList(recent.Count, i => RecentRow(recent[i]), itemExtent: 56),
    new SliverGrid(photos.Count,
        new SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 200, mainAxisSpacing: 8,
            crossAxisSpacing: 8, childAspectRatio: 4f / 3),
        i => PhotoTile(photos[i])),
], height: SizeValue.Fill)
```

**BREAKING (preview).** `ScrollView.OnViewportChanged` was `Action<float>?` and is now `Action<Size>?`. Migration
line: `OnViewportChanged = h => …` becomes `OnViewportChanged = viewport => … viewport.Height …` (`viewport.Width` on
a horizontal view). `SliverConstraints`' constructor gains `crossAxisExtent`; an app that wrote a sliver and
constructs constraints itself (a group of its own) passes the cross-axis extent it was handed.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: the sliver constraints carry the cross-axis extent, the scroll view reports its viewport's size, and a
  grid is a sliver that builds only the rows in view, with Flutter's two delegates.

## Impact

- **Primitives (the vocabulary)**: `ScrollView.OnViewportChanged` widens to `Action<Size>?`. `PublicAPI` moves
  (`*REMOVED*` for the `Action<float>` accessors, the `Action<Size>` ones added), in a branch-named
  `PublicAPI.Unshipped.feat-a-grid-is-a-sliver-of-a-scroll-view.txt`.
- **Components (write-once, transpiled)**: `SliverConstraints` (one positional member), `SliverSequence`,
  `CustomScrollView` (reports and guesses the cross-axis extent), `SliverMainAxisGroup` (passes it on), the new
  `SliverGrid`, `SliverGridDelegate`, its two delegates and `SliverGridLayout`; every `ScrollView.OnViewportChanged`
  call site (`TreeView`, `CodeBlock`, `CodeEditor`, `CodeDiff`). `CodeBlock.OnViewportChanged` keeps its own
  `Action<float>`, the code's visible height, and reads it from the size. `PublicAPI` moves for Components.
- **The runtime**: the transpiled twins regenerated (`src/eQuantic.UI.Runtime/src/shared/components/`, never
  hand-edited); the hand-written `ScrollView` twin in `vocabulary.ts` and `nodes.ts`; `scroll-viewports.ts` reports
  `clientWidth` and `clientHeight` together, and again when either changes.
- **The web realizer**: nothing new to lower. A built grid is a `Grid` of equal flex tracks whose count the
  transpiled C# computed, so the browser divides the width but never counts columns (`repeat(auto-fill, …)` is not
  used).
- **Photon**: `EmitVisitor.EmitScrollView` reports the viewport's bounds as a `Size`. The `Grid` node's track pass
  already divides flex tracks.
- **`Grid` and `GridTrack`**: no signature changes. The grid only constructs a `Grid` with `GridTrack.Flex` tracks and
  a `float` gap, which #2468's implicit `float` to `Space` conversion keeps compiling whichever merges first.
- **Samples**: a new screen in `samples/DefaultUIDashboard/Screens/`, linked into `samples/PhotonDesktop`'s Studio.
- **Not touched**: eqc, the SDKs, the templates, `developer-surface.baseline.txt` (no MSBuild property, setting or
  template parameter moves).

## Principles

- **1, no platform artifact.** A delegate is a C# type, and no app writes CSS to get columns.
- **4, written once.** The column count, the tile sizes and the window are computed in one C# class that runs on
  Photon and, transpiled, in the browser. The web lowers the answer, not the question, which is how both targets
  draw the same number of columns.
- **5, no target's language, and 6, Flutter first.** Every name is Flutter's (`SliverGrid`, `SliverGridDelegate…`,
  `crossAxisExtent`, `childAspectRatio`). None of them would be missing if the web did not exist.
- **9, the structural fix and the instrument that fails.** The cross-axis extent is a member without a default, so a
  sequence that forgets to pass it is a compile error rather than a grid of one column.
- **13, break freely.** `OnViewportChanged` widens and the float shape goes; no second callback is kept beside it.
- **Bent, and said:** the maximum-extent delegate keeps its tiles at or under the maximum when there is spacing, where
  Flutter's arithmetic can exceed it by up to the spacing (design, decision 3). It is one number, and the parity row
  states it.
