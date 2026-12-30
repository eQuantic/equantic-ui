- **2026-12-27 · A list's rows and a table's draw in their middle, and what fills a box is as tall as its least height**: a
  browser reads `min-height` and `max-height` as no height, so a row that fills a box of a least height was as tall as what it
  held, at the top: 8 over a list's line and 24 under it, 8 and 16 in a `Table`
  ([#3108](https://github.com/eQuantic/equantic-ui/issues/3108)). A scroller two boxes down a capped one grew to its 300 under a
  cap of 100 and scrolled nothing ([#3171](https://github.com/eQuantic/equantic-ui/issues/3171)). Such a box is a grid of one row
  that shares its height for the child that fills it, in both producers, measured in Chromium, Firefox and WebKit, and the same
  boxes are held to the same numbers on Photon. Proposed and archived through OpenSpec (`openspec/specs/box-layout`,
  `openspec/specs/catalog-rows`)
