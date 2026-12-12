- **2026-12-12 · A header pins or collapses over its scroll view, on the web and on Photon**: a User Story under #191
  ([#1558](https://github.com/eQuantic/equantic-ui/issues/1558)). `CustomScrollView` gains `SliverPersistentHeader`, a
  header that occupies `maxExtent` and collapses to `minExtent`, pinned or scrolling away; `SliverMainAxisGroup`, a
  section whose pinned header lets go at the section's end; and `SliverAppBar` with `FlexibleSpaceBar` and
  `CollapseMode`, an app bar that collapses into a toolbar that stays at the top, its one title shrinking into it. The
  look of a collapse is declared as `BoxStyle.Collapsed` beside `Scrolled` and followed in the frame already drawn,
  with nothing built again, on both targets; a header that collapses is a `Pinned` with a `CollapseExtent`. The sliver
  protocol widens: a sliver's `Layout` and `Build` take a `SliverContext` beside the constraints, and
  `SliverConstraints` and `SliverGeometry` gain `Overlap`, `MaxScrollObstructionExtent` and `Inner`. Photon pins as the
  web's sticky does: a header is released at the end of its parent, one nested in another pins inside it, and the pin
  holds at every offset. `AppBar.Scrolled` goes, with its migration line in Upgrading: the bar's box declares its
  scrolled look from the theme. Floating and snap are #2158 and #2159. Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`, `openspec/specs/interaction-states`).
