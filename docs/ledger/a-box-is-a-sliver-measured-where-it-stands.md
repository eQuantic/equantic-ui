- **2026-12-22 · A box is a sliver of a scroll view, measured where it stands**: `SliverToBoxAdapter(child)` puts any box
  between the slivers of a `CustomScrollView` or a `SliverMainAxisGroup`, as tall as its content, and nobody states a
  number. The slivers after it are built from the height it measured, and again when it changes: an image that loads, a
  disclosure that opens, a window made narrower. A box that resizes above the offset moves the offset with it, so what is
  being read stays put, where Flutter's adapter lets it jump (`docs/FLUTTER-PARITY.md`). Two additions to the vocabulary
  carry it and serve an app on their own: `Measured(child, onChanged)` reports the `Size` its child is laid out at, on the
  web and on Photon, and `ScrollView.OffsetCorrection` is the running total a view moves its offset by. A sliver of the
  app's own that holds others hands each its place with `SliverContext.At`. On the web no frame shows the box moved, read
  frame by frame in chromium and in firefox; on Photon one frame does, held by a test. Slice C of
  [#1557](https://github.com/eQuantic/equantic-ui/issues/1557),
  [#2067](https://github.com/eQuantic/equantic-ui/issues/2067). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
