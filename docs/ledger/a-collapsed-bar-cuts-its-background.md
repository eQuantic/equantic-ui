- **2026-12-23 · A collapsing app bar cuts its background at its own edges, and the rows under it take their presses**:
  the background of a `FlexibleSpaceBar` moves down inside the bar as the bar goes up, and nothing cut it at the bar's
  end. In the field guide, a bar of 200 points over a toolbar of 56, it was painted over the rows halfway through the
  collapse, and once collapsed it was transparent and still over 108 points of them, so the rows just under the bar
  answered no press in chromium or in firefox. It was found by a test of something else, whose pointer landed on the bar.
  The background now stands in a box of the bar's size that cuts it, on the web and on Photon, where Flutter has its
  `ClipRect`. The bar's own box does not cut: in a browser that would make it the scroller its toolbar pins against.
  Proposed and archived through OpenSpec (`openspec/specs/scrolling`),
  [#2774](https://github.com/eQuantic/equantic-ui/issues/2774).
