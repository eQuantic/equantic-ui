- **2026-12-17 · Photon's table and harness gates count what a frame does, and no clock**: a Bug under #2498
  ([#2511](https://github.com/eQuantic/equantic-ui/issues/2511)). After #2508 and #2510, Photon's perf harness still
  held the dense scene's realize time under 33 ms at its p95, and the table's steps under 12 ms and its rebuilds under
  100 ms on the fastest. The clocks are gone, and what they caught that the cells and the layout nodes could not is
  counted too. Work per node: every frame measures each text it shows at most once, through a measurer that counts.
  Work outside the tree: the table's spans count the questions a step asks them, which stay under a hundredth of the
  sheet's rows and columns. The dense scene's steady frame measures its 72 texts and walks the same 249 nodes as the
  frame before it, and a table step asks its spans 2,530 questions, a rebuild 6,722. With every text measured twice,
  the dense scene and both table steps fail; with forty rows and columns past the window, the rebuild builds 5,870 cells
  against 1,500; with the first row found by a walk over the rows, a step asks 1,051,105 questions. Each fails. A test
  decides on what happened, never on the clock (#2085).
