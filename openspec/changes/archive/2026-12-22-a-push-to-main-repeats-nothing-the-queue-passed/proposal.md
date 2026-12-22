# Proposal

Refers to #2679, which it closes.

## Why

The merge queue runs the whole CI on the commit main then fast-forwards to, and the push to main ran all of it again, on
the same commit. Measured on main's 25 push runs from 2026-12-19 to 2026-12-22 11:00Z:

- 22 were of a commit a green merge-group run had already proved. The other three were merges of 2026-12-20 that no queue
  run covers.
- Together they took 81 macOS jobs (1,015 minutes), 347 Linux jobs (1,026 minutes) and 109 Windows jobs (892 minutes), right
  after each merge, when the next group asks for the same machines. GitHub Free runs 20 jobs at once, 5 of them on macOS,
  and in those days nine merge groups failed because a macOS job got no runner.
- What the run was kept for, the packages of the convenience feed, it did not give: each of the three `publish-github` logs
  read had every package refused as already pushed. A version is published once, so only the push that bumps it publishes,
  and that one publishes a release before its gate has run.

## What Changes

- The `changes` job of a push to main reads the queue's run of the commit (`scripts/queue-proof.sh`): each check main's rules
  require, by name, passed or skipped. When it proves the commit, every build and test is skipped.
- A run that skipped a check, as one of a change of documents skips the Mac's, rests on the commit before it, which has to be
  proved too. On 2026-12-22 nineteen pull requests were merged past the queue within half an hour, each push replacing the
  run of the one before, and a change of documents after them would have stood as proof of all nineteen.
- It fails open. A commit that did not come through the queue, a check that did not pass or a read that fails runs everything.
- Main's own run saves the package caches pull requests restore, since GitHub lets them read main's and never a merge
  group's. So main still runs everything once when the declared packages or the CI's own files change. A whole run that
  passes leaves a mark, a cache entry named by both, and the pushes after it look for that mark. The caches in use on
  2026-12-22 dated from the 12th and the 17th.
- That key names one cache for one commit. Two lock files end with no newline, and GNU `sed` leaves it so: their last line
  ran into the first of the file `find` gave next, in the order of that machine's disk. In run 51034223678 two Linux jobs of
  one commit read caches of different keys, and a mark named by such a key would often not be found.
- Main's runs go one at a time and none is cancelled in progress, so the whole run that leaves the mark reaches its end.
- `publish-github` publishes on a release's tag and by hand, no longer on a push to main.

Not changed: the light guards (commit messages, specs, the scripts' self-tests), and the sweep of discarded merge groups,
still run on every push to main. A tag reads its proof from the queue's run, as it already could.

## Prior art

None applies: this is when this repository's CI runs, and it changes nothing an app meets.

## Impact

- `.github/workflows/ci.yml`, `scripts/queue-proof.sh` (new), `scripts/ci-changes.sh`, `scripts/nuget-cache-key.sh`, and the words of
  `scripts/commit-proof.sh`, `scripts/rerun-starved-jobs.sh` and `.github/workflows/rerun-starved-jobs.yml`.
- Specs: `working-agreement` and `release-publishing`.
- A tag on a commit of documents alone needs a run by hand for its macOS proof. A release tags its version's bump, which
  is not one.
