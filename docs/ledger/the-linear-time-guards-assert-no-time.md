- **2026-12-19 · The runtime's linear-time guards assert no time of their own**: a Bug under #2498
  ([#2545](https://github.com/eQuantic/equantic-ui/issues/2545)). The trim of white space and the date reader proved
  they read in linear time with a stopwatch, under 500 ms and 200 ms, which a loaded runner can miss with nothing
  wrong. Each now asserts only its answer, over a line sized so that the one clock left, vitest's limit of 10 s, stands
  far from both: a loop and a pattern that reads once take about a millisecond, and the quadratic readers the guards
  stand against took 117 s (`/^\s+|\s+$/g` over a run of white space before a character) and 88 s (two runs of white
  space either side of an optional zone), each failing on the limit. The date guard also reads the wire's text: since
  #850 `parse` reads by hand, and the pattern CodeQL flagged is `fromJson`'s, which the guard no longer reached. The
  trim's line now holds a run of white space before a character, which is where the quadratic pattern backtracks.
