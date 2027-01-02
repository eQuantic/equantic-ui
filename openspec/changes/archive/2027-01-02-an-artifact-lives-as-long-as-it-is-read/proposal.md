# A CI artifact is kept for as long as something reads it

## Why

No workflow said how long an artifact is kept, so GitHub kept each one for 90 days. On 2 January 2027 the repository held 15,864 of them,
739 GB, after a first clean-up by hand (#3437). 683 GB were the per-OS runtime packages, which one job, `pack`, reads in the run that made
them, and `pack` never runs on a pull request's own run: a pull request uploaded 230 MB on every push that nothing read.

## What Changes

- A pull request's own run uploads no runtime package. It still packs them, which is what its required checks prove.
- Every upload says how long it is kept: 3 days for what one job hands to another, 7 for a failure's pictures and logs, 30 for a
  benchmark's data, and 90 for the packages and the extension of a release tag's run, which `publish-release.yml` reads later.
- `ArtifactRetentionTests` reads every workflow and local action, and fails on an upload that says nothing.

## Impact

- `ci.yml`, `benchmarks.yml` and the `pack-runtime` action.
- `working-agreement`: a requirement on the lifetime of an artifact.
- Running only the failed jobs of a run again works for 3 days. After that the whole run is run again.
- An app a developer writes is not affected.
