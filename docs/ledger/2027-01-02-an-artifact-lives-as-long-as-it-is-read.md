- **2027-01-02 · A CI artifact is kept for as long as something reads it**: no upload said how long it is kept, so GitHub kept each for
  90 days, and the repository held 15,864 of them, 739 GB, 683 of which were runtime packages one job reads in the run that made them. A
  pull request's run no longer uploads those, and every upload says its days: 3 between jobs, 7 for a failure's evidence, 30 for a
  benchmark's data, 90 for a release's packages. `ArtifactRetentionTests` fails on one that says nothing
  ([#3437](https://github.com/eQuantic/equantic-ui/issues/3437)). Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
