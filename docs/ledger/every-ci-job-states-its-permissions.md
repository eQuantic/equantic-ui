- **2026-12-24 · Every job of CI says what its token may do**: eight jobs of `ci.yml` stated no `permissions`, so their
  token could do whatever the repository's settings said, outside the tree
  ([#2855](https://github.com/eQuantic/equantic-ui/issues/2855)). Seven of them read the tree at most, `test` reads a merge
  group's pull requests too, and `gate-templates`, which installs from the run's own artifacts, has none. A guard reads
  every workflow and names a job that states none.
