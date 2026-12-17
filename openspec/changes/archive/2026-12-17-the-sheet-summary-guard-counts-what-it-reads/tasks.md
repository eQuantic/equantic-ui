# Tasks

## 1. The controller counts

- [x] 1.1 `SheetController.SummaryReads`, an `int`, grown by one for each cell the summary walks or reads. Verify: the public surface declares `SheetController.SummaryReads.get -> int` and nothing else
- [x] 1.2 The twin transpiled again (`EQ_UPDATE_TRANSPILED=1`). Verify: the twin counts with `| 0`, and the component pins pass

## 2. The guards read the count

- [x] 2.1 `SheetSummaryTests`' whole sheet and drag read `SummaryReads` in place of a `Stopwatch`. Verify: with the cache taken out, with the summary walking whatever the ranges cover, and with it reading the cells in use whatever they cover, each case fails by its count
- [x] 2.2 The twin's half in `spreadsheet-perf.spec.ts` reads `summaryReads`. Verify: with the twin's cache taken out it reads 200,000 and fails
- [x] 2.3 The served runtime's growth measured (`EQ_UPDATE_RUNTIME_BUDGET=1`). Verify: it grew by 0 bytes, the twin of the sheet being no part of the core, and the budget's tests pass

## 3. Proof

- [x] 3.1 The ledger entry under `docs/ledger/`, citing #2508
- [x] 3.2 The full local suites
