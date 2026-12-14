- **2026-12-12 · The benchmark's report is written for a program to read, and the site's page is built from it**: a User
  Story under #2194 ([#2274](https://github.com/eQuantic/equantic-ui/issues/2274)). The harness's report writer writes
  `benchmarks/REPORT.json` wherever it writes `REPORT.md` (a run's own folder, the published report, and the pending
  file before any run): the run, the main profile and every table of the report, each number with its raw value, its
  unit and its state, `pending`, `missing`, `failed` with the count of failed loads, or `measured`, the four things the
  Markdown's cells say. The pending file is committed, and a test fails when it is not the writer's output. The site's
  `/benchmarks` page (eQuantic/equantic-ui-web) reads it when it builds, from `main`, and fails its build when it
  cannot. Proposed and archived through OpenSpec (`openspec/specs/benchmarks`).
