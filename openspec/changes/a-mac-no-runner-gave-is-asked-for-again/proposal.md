# Proposal

Refers to #2678, which it closes, under the continuous integration's epic.

## Why

GitHub's hosted macOS arm64 pool gives a job no runner about four times in ten. The job waits 15 to 25 minutes
and ends cancelled, with "The job was not acquired by Runner of type hosted even after multiple attempts". One such job
fails its whole merge group, and the queue drops the pull request with every other job green. `scripts/rerun-starved-jobs.sh`
runs a starved job again on a push and by hand, and leaves a merge group alone, since its entry has already left the queue.

Read from GitHub's API, every macOS job of the 226 merge-group runs from 2026-12-20 15:00Z to 2026-12-23 17:11Z:

- 293 jobs got a Mac, in a median of 4 to 9 minutes by day, and 136 were given up. The other 293 were dropped with their
  group while they waited.
- Counting the dropped as asks that were still open, a job got a Mac 58% of the time from the 21st on, 46% on the 23rd and
  30% on the 23rd after 10:00Z. A group that needs three passes 20%, 9% and 3% of the time.
- An ask made after another gave up gets a Mac as often as a first one, and as often whether few or many of ours run.

## What Changes

- **The Mac is asked for again inside the run.** `test (macos-latest)` and `samples` are each asked for up to five times,
  the next time only when no runner took the one before it. A test that failed, a job out of time and a Mac lost halfway are
  answers, and are never asked for twice.
- **The names the ruleset requires stay as they are**, each now a Linux job that reads what the Mac answered.
- **The packages are built on Windows**, and `build-packages` checks them on Linux and hands them on. The iOS shell's
  workload installs on Windows, which the comment that kept the job on a Mac did not know, so a merge group needs two Macs
  rather than three, and a tag one rather than two.
- **What a package holds no longer depends on the machine that packed it**, but for line endings in files no app reads as
  text. The two SDK packages carried `eqc` and `eqicon`, the packing Mac's own launchers, which nothing runs: they leave.
- **A run whose asks all went without says so in GitHub's words**, so the rerun of a push or of a run by hand still finds
  it. When a Mac came at a later ask every check passes, though GitHub still calls the run failed.

Nothing an app meets changes, and neither the public surface nor the developer surface moves.

## Impact

- `.github/workflows/ci.yml`, `scripts/mac-asks.sh` (new, with its self-test), `scripts/rerun-starved-jobs.sh`.
- `src/eQuantic.Build` and `src/eQuantic.UI.Native.Build`, which build no launcher, and `src/eQuantic.UI.Templates`, whose
  stamp keeps the line endings of the template.
- Specs: `working-agreement` and `release-publishing`.
- `CLAUDE.md` and `AGENTS.md`, which counted three macOS jobs, and the pull request template.

PRINCIPLES: an instrument that fails beats one that warns. The self-test reads `ci.yml` and fails when an ask differs from
the first, and a pull request runs it, since the asks themselves run in the merge queue alone.
