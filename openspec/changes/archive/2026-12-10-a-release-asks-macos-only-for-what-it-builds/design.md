# Design

## Context

See proposal.md for why. Three facts of the CI shape the approach.

- A commit that reaches main through the merge queue is the commit the queue's run tested: the queue
  fast-forwards main to the group's head. Measured on the five latest green merge-group runs (47882958567 down
  to 47595558435): every `head_sha` is a commit on main. That run passed the required `test (macos-latest)`
  and `samples`, or the commit would not be on main. main's push run of the same commit runs them a second
  time, and a tag's run asked for them a third.
- A commit can also reach main outside the queue. `0.2.0-preview.80`'s bump (#2179) did: its commit
  f10e964e5 has no merge-group run, only main's push run (48575871151) and the tag's (48576014993).
- A job GitHub never placed on a runner ends `cancelled`, and its check run carries the annotation "The job
  was not acquired by Runner of type hosted even after multiple attempts" (read from 48575871151's three
  macOS jobs and 48576014993's two). A job cancelled by the concurrency group, a job that ran out of time and
  a job that failed carry no such annotation. The run itself ends `failure`.

Flutter's framework has no counterpart, and docs/FLUTTER-PARITY.md no row: this is the CI's, not the SDK's.
Flutter's own CI service, Cocoon, retries a failed build a bounded number of times (its LUCI build service
caps the merge queue's retries with `kMergeQueueMaxRetries = 4`); the helper here takes the same bounded
shape, and is narrower about what it reruns.

## Goals / Non-Goals

**Goals:**

- A tag's run asks macOS only for the jobs that build on a Mac: three instead of six.
- A job GitHub never ran is run again without a person, and nothing else is.
- Every decision of both scripts held by a self-test that fails when the decision is taken out.

**Non-Goals:**

- The macOS jobs of main's push run. They still repeat the queue's run on the same commit, and they are what
  a tag reads when the commit came to main outside the queue. Whether main's run should read the queue's
  proof the same way is a separate question.
- `build-packages` and the macOS runtimes on a tag: they build the packages the release publishes, from the
  tag's version, and nothing else holds them.
- A larger runner or a paid plan.

## Decisions

### The tag's two jobs keep their ids and names, and change their runner

`gate-templates` and `publish-github` read `needs.test-macos.result` and `needs.samples.result`, and the
ruleset names `test (macos-latest)` and `samples`. So the jobs stay, and on a tag `runs-on` is
`ubuntu-latest` and every step but the checkout and the proof is skipped through `EQ_RUN`, the idiom the
matrix `test` job already uses (`if: env.EQ_RUN == 'true'`). Off a tag every expression gives what the job
had before: `macos-latest`, a timeout of 360 minutes (GitHub's default, which `test-macos` had) and 60 for
`samples`.

Alternative considered: two new jobs on a tag beside the old ones skipped. Rejected: every `needs:` and
every `needs.<id>.result` would have to name both, and a skipped job reports success, so a reader that read
the wrong one would pass.

### The proof is the job of the same name in a run of the same commit, on main, in the queue or by hand

`scripts/commit-proof.sh` lists the workflow's runs with `head_sha` set to the commit and keeps those whose
event is a push to main, a merge group, or a run by hand on any ref but the tag, never its own run. A pull
request's run skips the macOS jobs, and a tag's run, or a run by hand on the tag, is a reader. A run by hand on
a branch whose head is the commit runs the macOS jobs for real, so it is the way back for a commit whose main
run a newer push cancelled: rerunning that run instead would cancel the newer one, since main's runs share one
concurrency group. A reader never passes on another reader's pass unless that pass rests on a real run, so two
readers of one commit with no real run wait each other out and fail at their deadline. It reads each kept run's jobs of the latest attempt
(`filter=latest`, which carries the jobs an earlier attempt passed), and passes on a job whose name is
exactly the check name and whose conclusion is `success`.

The same commit with the same `ci.yml` answers the same facts. What a tag changes is the version the packages
are stamped with and the release tags the docs guards fetch: the first is `build-packages`', which still runs
on the tag, and the second is read by the Linux and Windows `test` jobs, which still run on the tag too.

Alternative considered: depend on main's run only. Rejected: main's run is cancelled by the next push to
main (the `ci-main` group), and the queue's run is the one nothing cancels.

### Waiting, the grace and the deadline

While a kept run is not completed the reader reads again a poll later (60 s). When every kept run has
completed without the job passing, it reads on for a grace (900 s) before it fails, since
`rerun-starved-jobs.yml` may be about to run the job again; a run that starts again starts the grace over.
Its own deadline (13,800 s) sits inside the job's 240 minutes on a tag, so it fails with its own report
rather than being cut by the service. Time is the sum of its waits: a read takes about a second against a
minute's poll, the job's timeout bounds the wall clock whatever the count says, and the self-test can stub
`sleep` and assert every wait without waiting.

Alternative considered: start the grace from the run's `updated_at`. Rejected: parsing a timestamp is where
bash 3.2 and GNU `date` part ways, and a grace counted from the first sight of the end costs at most fifteen
minutes once.

### Failing loudly, and never on nothing

No kept run at all fails at the first read: a tag on a commit main never ran has nothing to wait for. A read
that answers a 5xx is tried again five times, a poll apart; any other failure (a 403 for a missing
permission, a 404) fails at once. Every failure is an `::error::` naming each run read, its state and the
job's conclusion, or that the run has no job of that name.

### publish-nuget on Linux

It checks out, downloads `nupkgs`, logs in with `NuGet/login` and runs `scripts/publish-packages.sh`, the
script `publish-release.yml` runs on `ubuntu-latest` and `check-publish-packages.sh` runs on Linux on every
pull request. nuget.org's trusted publishing policy names the owner, the repository, the workflow file and
the environment; the runner is in none of them.

### The rerun helper

`rerun-starved-jobs.yml` runs on `workflow_run` of `CI`, `completed`, and its job runs only when the run
failed and ran on a push or by hand. `scripts/rerun-starved-jobs.sh` reads the run again (the event is a
snapshot, and someone may have rerun it meanwhile) and refuses, saying why, unless the run completed, ran on
a push or by hand, is below attempt 4, has at least one failed job and every failed job carries the
not-acquired annotation, no publishing job ran, and, for a push to main, its commit is main's head. Then
`gh run rerun <id> --failed`, which also reruns the jobs that were skipped because of them.

A refusal exits 0: the helper is not a gate, and its run is not a check anything waits on. A read it cannot
make, or a rerun GitHub refuses, exits 1 with an `::error::`, and reruns nothing: a guess here could replay
a publish or cancel main's newer run.

Alternative considered: rerun every failed run up to the cap. Rejected: a red test would be run three more
times on the scarcest runners, and a publish that stopped halfway would be replayed, which CLAUDE.md's
Version Management forbids.

## Risks / Trade-offs

- [A commit merged outside the queue whose main run is cancelled by a later push] → the tag has no proof
  until the CI is run by hand on a branch at that commit (`gh workflow run ci.yml --ref <branch>`), whose
  macOS jobs are then the proof. Without it the tag's two jobs fail after the grace, naming the cancelled run.
- [main's run is starved again after its third rerun, or its rerun is refused because main moved on] → the
  tag's jobs fail at the grace or their deadline, loudly, and a person decides.
- [The reader polls for up to four hours on a Linux runner] → free for a public repository, and two readers
  make about 360 API calls an hour, inside the token's 1,000.
- [The proof's token] → the two jobs declare no `permissions:` and take the repository's default, `write`
  today, which includes `actions: read`. A default narrowed to `read` leaves `actions` out, and the reader then
  fails at once with the 403, which is loud.
- [A rerun requested with the run's own token] → GitHub does not start workflows for most events its own
  token causes. If that includes the `workflow_run` of a rerun's completion, the helper reruns a run once
  and a second starvation is rerun by hand; the attempt cap holds either way.

## Migration Plan

The helper runs from the default branch, so it acts from the merge of this change. The next tag reads its
commit's proof. Rollback is reverting the change; nothing is stored.

## Open Questions

- Whether `workflow_run` fires for the completion of an attempt the helper itself asked for. It changes how
  many reruns happen without a person, never whether a refused one happens, and the first starved run after
  the merge answers it.
