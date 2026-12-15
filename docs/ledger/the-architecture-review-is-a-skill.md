- **2026-12-14 · The architecture review is a project skill, with two instruments, revised by its trial round**: a Task
  under #2353 ([#2355](https://github.com/eQuantic/equantic-ui/issues/2355)). Before 1.0 is tagged, the SDK's developer
  surface is reviewed end to end in one pass, once every delivery that shapes a contract is on `main` (#2354). The
  procedure is `.claude/skills/architecture-review/SKILL.md`, so the same review runs again before each major instead
  of being rebuilt from memory. It takes the version and the feature issue as arguments, builds through the host's
  lock, reads the `PublicAPI` files in a stated order, bounds the wiki to the pages its sidebar lists for app authors,
  and asks twelve questions, the surface class first. Its report gives each finding its evidence, prior art, lane,
  points and state, and passes the docs guards. A trial round may run early when the maintainer asks, filing nothing.
  The 1.0 review's trial round ran it early, and what it found wrong is fixed here. `scripts/surface-inventory.cs`
  reads the built contract assemblies, every project found by its file and its assembly's real name, so the three Font
  Awesome packs are no longer skipped. It lists 67 classes and records open with nothing to override, where it listed
  63, since a record's copy constructor no longer reads as an extension point. It sets apart the eight types no app can
  derive from, which it listed as open: five whose constructors are `private protected`, and three records closed by a
  `private protected abstract` member a subclass would have to implement. It also lists the extension points, the
  setters, the static state, the async members without a `CancellationToken`, the tuples, the extension methods, and
  the types no sample, template or wiki page names, and it writes its reading to a file the review commits.
  `scripts/registration-probe.cs` calls every `IServiceCollection` extension of the contract assemblies once and
  twice, with a timeout on every resolution. Against the trial's Release build it reproduces, in about twenty seconds,
  the resolution of the authorization result handler that never returns after a second `AddUI`. Both find the projects
  through one small library, `scripts/instruments`, and CI compiles them.
  `docs/PRIOR-ART.md` gains the upstream files the review reads, by its question. The Workflow section of `CLAUDE.md`
  and `AGENTS.md`, and `CLAUDE.md`'s Version Management, now say that a release opening a stable major line is preceded
  by the review, and that its tag waits while a contract finding is open (`openspec/specs/working-agreement`).
