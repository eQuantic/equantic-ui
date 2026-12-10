- **2026-12-10 · A release asks macOS only for what it builds, and a job no runner took runs again**: a Task under
  #160 ([#2184](https://github.com/eQuantic/equantic-ui/issues/2184)). `0.2.0-preview.80`'s tag run (48576014993)
  published nothing: GitHub's macOS arm64 pool never placed `test (macos-latest)` or `build-packages` on a runner,
  and main's push run of the same commit (48575871151) lost its three macOS jobs the same way. A job the pool cannot
  place is cancelled, not queued, so each of the six macOS jobs the tag asked for was one more it could lose. On a
  tag, `test (macos-latest)` and `samples` now run on Linux and read the proof of their commit's run on main, in
  the merge queue or by hand on a branch (`scripts/commit-proof.sh`), waiting while it runs and failing loudly when
  there is none or it ended without the job; `publish-nuget` runs on Linux, as `Publish a release` does. A tag now
  takes three macOS runners. A new workflow reruns the failed jobs of a push's run or a run by hand only when every
  failed one carries the not-acquired annotation, nothing published, the attempt is below 4 and a run on main is
  of main's head (`scripts/rerun-starved-jobs.sh`). Both scripts prove every path against a stub of `gh` on every
  pull request, 17 and 19 cases, and taking out any one of their 23 decisions fails them; read against the real
  runs, the reader names 48575871151's cancelled job and the helper refuses it because main moved on. The same tag
  run's Windows template gate then stopped on "unzip: command not found" after every web shape had built and
  published, since some `windows-latest` images no longer carry unzip in their bash; the gate reads the Server
  package's runtime with the image's 7-Zip where unzip is missing, and on `windows-latest` both read the same
  1,735,683 bytes. Proposed and archived through OpenSpec (`openspec/specs/release-publishing`,
  `openspec/specs/working-agreement`).
