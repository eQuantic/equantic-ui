# Tasks

## 1. The measure

- [x] 1.1 The runs of f10e964e5 read: main's push run 48575871151 lost `build-platform-runtimes (macos-latest, …)`, `test (macos-latest)` and `samples`, and the tag's run 48576014993 lost `test (macos-latest)` and `build-packages`, each `cancelled` with the not-acquired annotation; the commit has no merge-group run
- [x] 1.2 The five latest green merge-group runs read: each `head_sha` is a commit on main, so the queue's run is the proof of the commit main holds

## 2. A tag reads its commit's macOS proof

- [x] 2.1 `scripts/commit-proof.sh` reads the commit's runs on main and in the merge queue, waits while one goes, reads on for a grace after every one ended, and fails loudly on no run, on the grace, at its deadline and on a read that fails other than with a 5xx; `--self-test` passes its 16 cases on bash 3.2 (macOS) and 5.2 (Ubuntu)
- [x] 2.2 Each decision taken out of a copy in turn (its own run, the event, the branch, the exact name, success only, the grace, the grace starting over, the 5xx retry and its bound, the deadline, the latest attempt, the wait) fails the copy's self-test
- [x] 2.3 Read against the real API: f10e964e5 fails naming 48575871151 and `cancelled`, 0c3ac51fd passes on its merge-group run 47882958567, and a commit with no run fails at once
- [x] 2.4 `test-macos` and `samples` run on `ubuntu-latest` on a tag with only the checkout and the proof, through `EQ_RUN`, and as before off a tag; actionlint passes

## 3. publish-nuget on Linux

- [x] 3.1 `publish-nuget` runs on `ubuntu-latest`, its comments and those of `publish-packages.sh` and `check-publish-packages.sh` say so, and `./scripts/check-publish-packages.sh` still passes, its workflow controls included

## 4. A job no runner took runs again

- [x] 4.1 `scripts/rerun-starved-jobs.sh` reruns a run's failed jobs only when every one was starved, nothing published, the attempt is below 4, the run is of a push or by hand, and a run on main is of main's head; `--self-test` passes its 19 cases on bash 3.2 and 5.2
- [x] 4.2 Each rule taken out of a copy in turn (completed, the event, the attempt, starved, something failed, nothing published, main's head, the rule scoped to a push, the dry run) fails the copy's self-test
- [x] 4.3 `--dry-run` against the real API: 48575871151 is refused because main moved on, the tag's 48576014993 because it is queued again, a pull request's run for its event, and 48309023279 for `samples`, which a runner took and failed
- [x] 4.4 `.github/workflows/rerun-starved-jobs.yml` runs the script on `workflow_run` of `CI` for a failed push or run by hand, with the run's id through the environment; actionlint passes

## 5. Wiring and documentation

- [x] 5.1 CI's `publish-packages` job runs both self-tests on every pull request
- [x] 5.2 The ledger entry under `docs/ledger/`, citing #2184 under #160
- [x] 5.3 `./scripts/check-openspec.sh` and `./scripts/check-release-folds.sh` pass
- [ ] 5.4 The next tag's run takes three macOS runners and its `test (macos-latest)` and `samples` pass on their commit's proof
