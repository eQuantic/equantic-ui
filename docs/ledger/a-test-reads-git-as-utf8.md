- **2026-12-10 · A test reads git's output as the UTF-8 git writes, on Windows too**: a Bug under #2069
  ([#2172](https://github.com/eQuantic/equantic-ui/issues/2172)). On a Windows host five cases of `CodeDiffSourceTests`
  and `CodePatchTests` failed: `ChildProcess.Run`, handed no encoding, read git's output in the console's code page
  (437), so a file's "—" arrived as "ΓÇö", and the cases that diff what git showed them read the patch mangled twice.
  CI's Windows job skips those cases, its checkout too shallow to hold the commits they read. `ChildProcess.Git` now runs
  git with both streams read as UTF-8, every one of the fourteen git calls in the suites goes through it, and
  `ChildProcessTests` fails on a test that runs git any other way. `scripts/roadmap_board.py` stopped on the same host
  for the same reason, reading `gh` in cp1252, and now reads `gh` and `git` as UTF-8. Proposed and archived through
  OpenSpec, with no requirement of the product moving.
