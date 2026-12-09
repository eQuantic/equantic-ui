- **2026-12-09 · The build lock ends with its command**: a Bug under #160
  ([#1570](https://github.com/eQuantic/equantic-ui/issues/1570)). `scripts/one-build-at-a-time.py` handed the locked file
  to the command it ran, so the compiler server and the reusable MSBuild nodes a build leaves running inherited it and
  kept the lock after the build had ended, under parent 1, until someone killed them: six to eight builds of the
  sessions stalled behind one on 2026-12-02, 2026-12-05 and 2026-12-07. The wrapper now runs a holder that keeps the
  locked file for exactly the command's run and starts the command with every other descriptor closed. Measured with a
  real `dotnet build` and neither `MSBUILDDISABLENODEREUSE` nor `UseSharedCompilation=false`: on main's wrapper `lsof`
  named a node with parent 1 holding the lock once the build had ended, and on the fixed one nothing did, the node still
  running. The self-test's new case, a command that leaves a detached process behind, fails on main's wrapper. Proposed
  and archived through OpenSpec (`openspec/specs/session-pipelines`).
