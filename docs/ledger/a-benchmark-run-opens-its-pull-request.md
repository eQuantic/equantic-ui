- **2026-12-26 · A benchmark run opens the pull request that publishes it**: a Task of the benchmark's feature
  ([#2314](https://github.com/eQuantic/equantic-ui/issues/2314)). A full run ended in an artifact that a person copied into the
  tree by hand. The workflow now opens a pull request with the run's folder and the report the harness writes from it, on a
  branch named after the run, and the numbers reach `main` when a person has read and merged it. A quick run opens none, nor
  does one whose parity failed. Only the job that opens the pull request may write, and it builds nothing. The servers' logs
  stay in the artifact, which now holds `REPORT.json` too (`openspec/specs/benchmarks`).
