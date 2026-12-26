# Tasks

- [x] 1.1 `benchmarks/publish-run.sh` names the run to publish, writes the report in a checkout of the branch it goes to, and opens the pull request. Verify: `./benchmarks/publish-run.sh --self-test`
- [x] 1.2 The report it writes is the harness's own. Verify: publishing `main`'s own run again in a clone without it leaves the four published files byte for byte as `main` has them
- [x] 1.3 The workflow calls it in three jobs, and only the last may write. Verify: `actionlint .github/workflows/benchmarks.yml`
- [x] 1.4 A change to the workflow runs the self-test in CI. Verify: `./scripts/ci-changes.sh --self-test`
- [x] 1.5 The whole chain opens a pull request on GitHub, proved on a throwaway branch that measures nothing and publishes `main`'s own run
- [x] 1.6 The benchmark's README says how a run is published, and the ledger has its entry
