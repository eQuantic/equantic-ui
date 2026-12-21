- **2026-12-17 · The sheet's perf gates count what a key, a character and a step change, on both engines**: a Bug
  under #2498 ([#2510](https://github.com/eQuantic/equantic-ui/issues/2510)). After #2508 counted the summary, the
  spreadsheet's other gates still bound wall-clock time: on the web a keystroke and a character under 150 ms and a
  scroll step under 5 ms, on Photon the fastest of forty under 60 and 12 ms. The clocks are gone, and what they caught
  is counted. The web's half reads the page's own record of its mutations: forty keys, forty characters and two hundred
  steps keep every cell they built, add and remove no node, and write fewer attributes and texts each than the window
  holds cells. Photon's half keeps the cells in the window and the layout nodes a frame walks, and holds what each
  frame measures to the texts it shows: a step at most once each, a key or a character, which builds the sheet again,
  at most twice and as much as the one before. Both halves count the questions each frame asks the sheet's own spans,
  `SheetSpans.Asked`, and hold them under 10,000 with the window ninety thousand rows down, where a step, a key and a
  character ask a few thousand. With the first row found by a walk from row 0, they ask 270,058 to 1,896,452 and all
  six fail; with every text measured twice, every cell written, every cell keyed anew or forty rows and columns past
  the window, the case that guards it fails. A test decides on what happened, never on the clock (#2085).
