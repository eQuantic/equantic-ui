- **2026-12-19 · A grid is a sliver of a scroll view, and builds only the rows a person can see**: `SliverGrid(count,
  gridDelegate, itemBuilder)` lays tiles of one size in a `CustomScrollView` beside other slivers and builds only the
  whole rows in view and in the overscan, where the `Grid` node built every tile it held and `GridTrack.AutoFill`
  knew nothing of a viewport. Flutter's two delegates are C# types, `SliverGridDelegateWithFixedCrossAxisCount` and
  `SliverGridDelegateWithMaxCrossAxisExtent`, and an app derives its own. The scroll view now reports the viewport's
  `Size`, and `SliverConstraints.CrossAxisExtent` hands every sliver the width it lays across. Two breaks in preview:
  `ScrollView.OnViewportChanged` is `Action<Size>?` where it was `Action<float>?`, and `SliverConstraints` takes
  `CrossAxisExtent` as its last constructor parameter. The maximum-extent delegate counts
  `max(1, ceil((W + s) / (M + s)))` so a tile is never wider than its maximum, spacing included, where Flutter 3.50.3
  counts `max(1, ceil(W / (M + s)))`: at 630 points, a maximum of 200 and a spacing of 10 it draws four columns of 150
  where Flutter draws three of 203.33 (`docs/FLUTTER-PARITY.md`). On the web a tile whose child is wider than its
  column widens that column, where Photon holds it, which is
  [#2554](https://github.com/eQuantic/equantic-ui/issues/2554). Slice B of
  [#1557](https://github.com/eQuantic/equantic-ui/issues/1557),
  [#2066](https://github.com/eQuantic/equantic-ui/issues/2066). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
