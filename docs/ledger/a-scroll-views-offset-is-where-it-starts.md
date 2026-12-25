- **2026-12-24 · A scroll view's offset is where it starts, on Photon and on the web**: a Bug under #2498
  ([#2641](https://github.com/eQuantic/equantic-ui/issues/2641)). `ScrollView.Offset` says it is read when the view is
  first drawn and never again, and Photon read it on every layout until something scrolled the view, so an app that built
  the view again with another offset moved it there. The web did the same to a view drawn at 0, from wherever the reader
  had scrolled it, because it knew a view only once it had an offset. The first frame writes it on the view's
  position, as Flutter's scroll position takes its pixels from `initialScrollOffset`, and `ScrollRegion.Fallback` goes. A
  view opened past the end of what it holds stands at that end and stays there when more arrives, and one that turns to the
  other axis starts again at the offset it is built with, on both targets. On the web a view whose element is replaced, as
  when the window crosses a threshold, stands where the reader had it, which Photon always did, and the scroll views of
  the page a navigation brings start at their own offsets, where a layout's stay where they stand.
  Proposed and archived through OpenSpec (`openspec/specs/scrolling`).
