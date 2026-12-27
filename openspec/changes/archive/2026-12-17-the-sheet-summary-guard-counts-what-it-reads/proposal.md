# Proposal

Closes #2508, a Bug under #2498.

## Why

The status bar summary's guards timed it. `SheetSummaryTests.AWholeSheetSelected_CostsWhatItHolds_AndAKeyThatMovesNothingReadsNothing` held the summary of a whole sheet selected to 1,000 ms, and the read that a key moving nothing answers from the cache to 5 ms, each with a `Stopwatch`. On 2026-12-17 that cached read took 7.691 ms on a shared Linux runner, in the merge queue's run of #2487, which touches no part of the sheet, and the queue ejected #2487.

A wall-clock bound answers to the machine's load, and a test decides on what happened, never on the clock (#2085). The same file timed fifty moves of a drag against 500 ms (`ARangeOverALargeSheet_CostsWhatItCovers`), and the twin's half in `spreadsheet-perf.spec.ts` timed the whole sheet's summary against 3,000 ms and its cached read against 5 ms.

## What Changes

- **The controller counts what the summary reads.** `SheetController.SummaryReads` is an `int`, like `BuildOwner.Comparisons` (#2476), so the twin counts with an integer. It grows by one for each cell of the ranges the summary walks, or each cell in use it reads, whichever it chose. There is no test-only branch.
- **The guards read that count, never a clock.**
  - A whole sheet selected over 100,000 cells in use reads 100,000 cells, and a key that moves nothing reads none.
  - Fifty moves of a drag read the cells each range covers, 5,175 in all.
  - The twin's half reads `summaryReads` for the whole sheet and for the cached read.
- **Each fails without what it guards.**
  - With the cache taken out, both halves read 200,000 and fail.
  - With the summary walking whatever the ranges cover, the whole sheet reads 104,857,600 and fails.
  - With it reading the cells in use whatever the ranges cover, the drag reads 50,000,000 and fails.
- **The served runtime does not grow.** The counter lives in the sheet's twin, which is no part of the core the Server answers with, and the budget's guard measures 0 bytes, so there is no delta to record.

## Capabilities

### Modified Capabilities

- `spreadsheet`: the status bar's summary reads again only when the ranges or the document change, and the controller counts the cells it reads.
