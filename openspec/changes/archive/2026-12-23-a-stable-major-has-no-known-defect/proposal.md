# A stable major goes out with no known defect on what it promises

## Why

The maintainer decided on 2026-12-23 that what matters for 1.0 is its quality, not its date (#2811). On that day 88 open
bugs of the web, the compiler, the runtime, the server and the components sat outside the 1.0.0 milestone. The one rule
that held the tag was the architecture review's (#2355), which holds it for the review's own contract findings. The tag
could have gone out with all 88 open, and nothing would have said so.

## What Changes

- Every open issue of type Bug holds the tag of a release that opens a stable major line, whatever its milestone. It
  stops holding it when it is fixed, or when the owner accepts it in writing as a known limitation.
- Three labels say why an open bug holds nothing: `native`, `tooling` and `known limitation`.
- `scripts/check-known-defects.sh <version>` names what holds the release and fails while there is one. Nothing is
  published, on nuget.org or on GitHub Packages, until it passes.
- The bug form files its issues with the type Bug, and an issue labelled `bug` with no type counts as one.
- The architecture review files a defect an app can meet as a Bug, so this rule holds it too.

## Design

**Every bug holds it, and a label is the exception.** The other way round, a bug holds the tag when it is in the
milestone, is what failed: 88 of them were not, and a bug nobody has read looks the same as one somebody decided about.

**The milestone is not read.** It plans the work, and it moves. A bug taken out of it to make a forecast shorter would
have let the tag through.

**The check is a job both publishing jobs of `ci.yml` wait for**, after the tag and before a key is asked for. A tag is a person's act on
their machine, which nothing here can refuse, so what is refused is publishing. The agreement has the person run the same
script first.

**A release that stopped halfway is still finished.** `publish-release.yml` hands the script the tag's own run. When that
run's check had passed, its answer stands, so a bug filed since does not leave half of the packages on nuget.org.

**A question that finds nothing is no pass.** GitHub not answering, or answering no bug at all, open or closed, fails
with an exit of its own.

## Impact

- Specs: `working-agreement`.
- Files: `scripts/check-known-defects.sh`, `.github/workflows/ci.yml`, `.github/workflows/publish-release.yml`,
  `.github/ISSUE_TEMPLATE/bug_report.yml`,
  `CLAUDE.md`, `AGENTS.md`, `.claude/skills/architecture-review/SKILL.md`.
- An app sees nothing of it. No release before 1.0.0 is held.
