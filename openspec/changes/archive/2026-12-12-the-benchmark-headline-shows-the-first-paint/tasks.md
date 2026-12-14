# Tasks

## 1. The writer

- [x] 1.1 `HeadlineRow` gains `FirstPaint`, the median FCP of the cold loads of `/`, through the headline's own
      failure count
- [x] 1.2 The README's table, which is also `REPORT.md`'s headline, gains the column
- [x] 1.3 Tests: a published sample's headline holds its first paint (600 ms, the median of 400 and 800); a headline
      whose loads all failed is `failed` in its three figures; the README's row and the placeholder row have three
      figures; the committed files are the writer's output, which failed before they were regenerated and pass after

## 2. The rest

- [x] 2.1 `REPORT.json`, `REPORT.md`, the run's own reports and the README's section regenerated from run
      `20261212-193053-62f1faf7` with `report --publish`
- [x] 2.2 `benchmarks/README.md` documents the headline's figures; a ledger entry under `docs/ledger/` citing #2316
