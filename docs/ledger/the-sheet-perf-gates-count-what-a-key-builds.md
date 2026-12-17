- **2026-12-17 · The sheet's perf gates count what a key, a character and a step change, on both engines**: a Bug
  under #2498 ([#2510](https://github.com/eQuantic/equantic-ui/issues/2510)). After #2508 counted the summary, the
  spreadsheet's other gates still bound wall-clock time: on the web a keystroke and a character under 150 ms and a
  scroll step under 5 ms, on Photon the fastest of forty under 60 and 12 ms. The web's half now reads the page's own
  record of its mutations: forty keys, forty characters and two hundred steps keep every cell they built, add and
  remove no node, and write fewer attributes and texts each than the window holds cells. With a key that writes every
  cell the keystroke writes 732 and the character 1,436 against 612 cells, and with one that keys every cell anew both
  lose their cells; each fails. Photon's half keeps the counts it held, the cells in the window and the layout nodes a
  frame walks, drops its clocks, and counts the work per node the clocks had caught: a step measures each text it shows
  at most once, and a key or a character, which builds the sheet again, at most twice and as much as the one before
  (325 for 188 texts). With forty rows and columns past the window both fail at 4,425 cells, and with every text
  measured twice all three fail by their measurements. A walk over the sheet's own spans is not counted. A test decides
  on what happened, never on the clock (#2085).
