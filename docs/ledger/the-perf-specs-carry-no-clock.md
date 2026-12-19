- **2026-12-19 · The runtime's perf specs carry no clock, the limit a test runs under included**: a Bug under #2498
  ([#2544](https://github.com/eQuantic/equantic-ui/issues/2544)). #2513 counted the spreadsheet's gates, but each of its
  tests still ran under vitest's default limit of 5 s, which is a clock: a merge queue's run that took 9.3 s over the
  file's work, about 2 s on a quiet machine, failed the typed entry with every count in bounds and ejected #2503. And
  `table-viewport-perf.spec.ts`, the web twin of the Photon tests #2512 counted, still bound a scroll step under 5 ms and a
  rebuild under 150 ms. Both specs now run under a limit of 120 s that says it is no gate and only ends a hang, and the
  table's step is held by counts as the sheet's is: the cells it built, the nodes it added or removed and the attributes
  and texts it wrote, the frame and the microtask the step leaves behind included. With six seconds spent in every
  setup, main's specs fail five tests on the 5 s limit and these pass. A step that leaves the built cells fails the
  build count, and with that count set aside, 1,447 nodes against none.
