# Tasks

## 1. The writer

- [x] 1.1 `REPORT.json`'s records and the writer, on `System.Text.Json` with camelCase names and enum values, each number
      with its raw value, unit and state, and a headline figure with its failed loads counted
- [x] 1.2 `ReportPublisher` writes it beside `REPORT.md` in the three places: the run's folder, the published report and
      the pending one
- [x] 1.3 Tests: the file of no run is pending everywhere; a published sample fills every value with its figure and unit
      and names its raw data; a run's folder holds its JSON; a headline whose loads all failed is `failed` with its
      count; a figure no round produced is `missing`; the committed file is the writer's output, which failed before the
      pending file was written and passes after
- [x] 1.4 Check against the real thing: a `--quick` smoke run writes `REPORT.json` in its folder, and the site's page
      renders it (never committed)

## 2. The rest

- [x] 2.1 The pending `benchmarks/REPORT.json`, written by the harness's `pending` command
- [x] 2.2 `benchmarks/README.md` documents the file; a ledger entry under `docs/ledger/` citing #2274
- [x] 2.3 `scripts/ci-changes.sh --self-test` passes, and the harness's tests pass
- [x] 2.4 Archive this change (`openspec archive the-report-is-read-by-the-site --yes`) in this pull request, before it
      merges
