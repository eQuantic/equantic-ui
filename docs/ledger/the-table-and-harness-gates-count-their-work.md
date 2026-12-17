- **2026-12-17 · Photon's table and harness gates count what a frame does, and no clock**: a Bug under #2498
  ([#2511](https://github.com/eQuantic/equantic-ui/issues/2511)). After #2508 and #2510, Photon's perf harness still
  held the dense scene's realize time under 33 ms at its p95, and the table's steps under 12 ms and its rebuilds under
  100 ms on the fastest. The clocks are gone, and what they caught that the counts already held could not, work per
  node, is counted too: every frame measures each text it shows once, through a measurer that counts. The dense
  scene's steady frame measures its 72 texts once and walks the same 249 nodes as the frame before it, and a table step
  measures what is in view once. With every text measured twice, the dense scene measures 144 and both table steps
  fail, and with forty rows and columns past the window the rebuild builds 5,870 cells against 1,500. A test decides on
  what happened, never on the clock (#2085).
