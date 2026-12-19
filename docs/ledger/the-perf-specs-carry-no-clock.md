- **2026-12-19 · The runtime's perf specs carry no clock, the limit a test runs under included**: a Bug under #2498
  ([#2544](https://github.com/eQuantic/equantic-ui/issues/2544)). #2513 counted the spreadsheet's gates, but each of its
  tests still ran under vitest's default limit of 5 s, which is a clock: a merge queue's run that took 9.3 s over the
  file's work, about 2 s on a quiet machine, failed the typed entry with every count in bounds and ejected #2503. And
  `table-viewport-perf.spec.ts`, the web twin of the Photon tests #2512 counted, still bound a scroll step under 5 ms and a
  rebuild under 150 ms. Both specs now run under a limit of 120 s that says it is no gate and only ends a hang, and the
  table's step and rebuild are held by counts as the sheet's are: the cells they built, the nodes they added or removed,
  the attributes and texts they wrote, the frame and the microtask a step leaves behind included, and the questions they
  ask the table's spans, under 10,000. With six seconds spent in every setup, main's specs fail five tests on the 5 s
  limit and these pass. A step that leaves the built cells fails the build count, and with that count set aside, 1,447
  nodes against none. A table that sums its rows' extents each time it finds its window asks 1,048,583 questions a step
  and fails both of the table's tests and three of the sheet's.
