- **2026-12-22 · A pinned header is over the headers its siblings pin**: two Bugs of the scroll views and one met while
  proving them. On the web every pinned header stood at `z-index: 100`, so a section's header that was pushed off was
  drawn over the bar it was pinned under ([#2337](https://github.com/eQuantic/equantic-ui/issues/2337)). The runtime now
  counts what each header stands under once the page is written, one for every box above its own that holds a header, and
  the theme's sheet lowers it by that, which is the order Photon paints in, and lifts it while a dialog, a menu or a tooltip
  written inside it is open. A stacking context for each section would have trapped the overlays written in it, and a
  `:has()` rule for each level had not finished sixty appends to a column of 3,000 rows in a minute and a half, where one
  took 1.0 ms without it. On Photon a header a component builds was painted under the rows, and is raised now as one
  written there is ([#2748](https://github.com/eQuantic/equantic-ui/issues/2748)). A scroll view of a fixed height
  builds its first window against that height and not against the 800-point guess, so a tall one is served whole
  ([#2690](https://github.com/eQuantic/equantic-ui/issues/2690)). Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
