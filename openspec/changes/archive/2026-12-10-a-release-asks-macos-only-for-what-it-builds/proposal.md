# Proposal

Closes #2184, a Task under #160.

## Why

A release stops whenever GitHub's hosted macOS arm64 pool gives no runner to one of its jobs. The tag run of
`v0.2.0-preview.80` (48576014993) published nothing: `test (macos-latest)` and `build-packages` were cancelled
with "The job was not acquired by Runner of type hosted even after multiple attempts", beside GitHub's notice
that macOS arm64 runners are short of capacity. In the same minutes main's push run of the same commit
(48575871151) lost its three macOS jobs the same way, and so had main's run 48409037218 a day earlier.
`v0.2.0-preview.79`'s runs were rerun by hand.

Part of it is demand the release makes itself. The tag's run asks for six macOS jobs (the macOS runtimes,
`test (macos-latest)`, `samples`, `build-packages`, the macOS leg of `gate-templates` and `publish-nuget`) in the
very minutes main's push run of the same commit asks for its own. A job the pool cannot place is cancelled after
about fifteen minutes, not queued, as one the plan's limit holds back would be: the tag run's second and third
attempts lost their jobs with no other run of ours waiting. So every macOS job a release asks for is one more the
pool can fail to place. Two of the six repeat, on the same commit, what the merge queue's run and main's run
already proved, and one needs no Mac at all.

## What Changes

- **A tag reads the macOS proof of its own commit and does not run it again.** On a tag, `test (macos-latest)`
  and `samples` keep their ids and check names, run on Linux, and run one step: `scripts/commit-proof.sh` with
  the job's check name. It reads the CI runs of the same commit on main, in the merge queue and by hand on a
  branch, waits while one is going, and passes only when one of them passed the job of that name. It fails loudly, naming what it read,
  when the commit has no such run, when every such run ended without the job passing and a grace for a rerun
  ran out, and when a read fails other than with a 5xx, which it tries again. Off a tag both jobs are as they
  were.
- **`publish-nuget` runs on Linux.** It downloads the packages, logs in through trusted publishing and runs
  `scripts/publish-packages.sh`, which `publish-release.yml` already runs on Linux. nuget.org's policy names the
  workflow file and the `nuget` environment, not the runner.
- **A job no runner took runs again on its own.** `.github/workflows/rerun-starved-jobs.yml` runs when a CI run
  of a push or of a run by hand fails, and `scripts/rerun-starved-jobs.sh` reruns its failed jobs only when every
  one of them was starved, nothing published, the run is below its fourth attempt, and a run on main is of
  main's head.
- Both scripts prove every path against a stub of `gh` with `--self-test`, run by CI's `publish-packages` job on
  every pull request.

With this, a tag asks macOS for three jobs, the ones that build: the macOS runtimes, `build-packages` and the
macOS leg of the template gate.

Nothing a developer using the SDK writes, sets or meets changes: no package, template, SDK or runtime moves, and
neither the public surface nor the developer surface does. What changes is how a release of the SDK reaches
nuget.org.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `working-agreement`: "A pull request merges on its own CI, against the current main" no longer runs the four
  macOS jobs on a tag: there `test (macos-latest)` and `samples` read their commit's proof on Linux. "A hung
  samples job ends within its limit" holds the 60 minutes wherever the job builds the samples, and gives a
  tag's job, which builds nothing, the proof reader's 240.
- `release-publishing`: a tag's run asks macOS only for what it builds, and a job no runner took runs again on
  its own.

## Impact

- **CI**: `.github/workflows/ci.yml` (`test-macos`, `samples`, `publish-nuget`, and the `publish-packages` job,
  which runs the two self-tests), the new `.github/workflows/rerun-starved-jobs.yml`, and the new scripts
  `scripts/commit-proof.sh` and `scripts/rerun-starved-jobs.sh`. Comments of `scripts/publish-packages.sh` and
  `scripts/check-publish-packages.sh` that said the tag published from macOS.
- **The rules of docs/PRINCIPLES.md**: 9, both halves of it. The structural fix: the tag stops asking for
  runners it does not need, rather than waiting longer for them. The instrument that fails: the proof reader
  fails loudly and never passes on reading nothing, and the rerun helper fails on a read it could not make.
  6 is answered in design.md: the framework has nothing to say about CI, and Flutter's CI service bounds its
  retries as the helper does.
- **Public surface and developer surface**: none.
