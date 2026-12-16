- **2026-12-15 · The release rules name the architecture review, and its two instruments share one library**: a Task
  under #2353 ([#2404](https://github.com/eQuantic/equantic-ui/issues/2404)) that carries the review round of #2393.
  Workflow step 5, alike in `CLAUDE.md` and `AGENTS.md`, and `CLAUDE.md`'s Version Management now say that a release
  opening a stable major line is preceded by the architecture review, run from its skill, and that its tag waits while
  a contract finding is open, and the working-agreement requirement names that text
  (`openspec/specs/working-agreement`). `scripts/surface-inventory.cs` and `scripts/registration-probe.cs` find the
  projects through one library, `scripts/instruments`, which reads a build as stale by what MSBuild says its project
  compiles, linked files included, and evaluates the projects a few at a time; `test-runtime` compiles both on a pull
  request's own run. The inventory counts an interface's implementers through their bases, with the interfaces that
  extend it apart, and counts a record's copy constructor as a way in: of the eight types it closes to an app on the
  1.0 trial's Release build, five are closed by their constructors and three records by a `private protected abstract`
  member. The probe counts its deadline from the projects found, a failure of its own still writes its report and
  removes its folder, and the deadline never removes the folder while a builder is being created on it.
