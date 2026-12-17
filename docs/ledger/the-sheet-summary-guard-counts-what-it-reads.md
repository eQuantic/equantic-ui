- **2026-12-17 · The sheet summary's guards count the cells it reads, on both engines**: a Bug under #2498
  ([#2508](https://github.com/eQuantic/equantic-ui/issues/2508)). The guards of the status bar's summary timed it
  with a `Stopwatch`, and the read a key that moves nothing answers from the cache took 7.691 ms against a 5 ms bound
  on a shared Linux runner, which ejected an unrelated pull request from the merge queue. The controller now counts the
  cells the summary reads, `SheetController.SummaryReads`, and both halves read it: a whole sheet selected over 100,000
  cells in use reads 100,000 and a key that moves nothing reads none, and fifty moves of a drag read the 5,175 cells
  their ranges cover. Without the cache both halves read 200,000; with the summary walking whatever the ranges cover
  the whole sheet reads 104,857,600, and with it reading the cells in use whatever they cover the drag reads
  50,000,000. Each fails by its count. A test decides on what happened, never on the clock (#2085). Proposed and
  archived through OpenSpec (`openspec/specs/spreadsheet`).
