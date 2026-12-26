# Proposal

Part of #2314, a Task of the benchmark's feature. No public or developer surface moves.

## Why

A full run of the benchmark ended in an artifact. To publish it, a person downloaded the artifact, copied the run's folder
into the tree without the servers' logs, ran the report writer, and opened the pull request by hand. Each step could leave
something behind, and the artifact itself lacked `REPORT.json`, which the documentation site reads.

## What Changes

- A full run whose parity held opens its own pull request, with the run's files and the report the harness writes from them.
  A person still reads the numbers before they reach the README: the pull request waits for a review as any other.
- The artifact carries `benchmarks/REPORT.json` too.
- `benchmarks/publish-run.sh` holds what the workflow does, and CI runs its self-test, since no pull request runs the
  workflow itself.

## The checks of a pull request a workflow opened

The issue asked the workflow to dispatch `ci.yml` on the branch, because a pull request opened with the workflow's token
started no run. GitHub now creates those runs and holds them until a person with write access selects "Approve workflows to
run". That is the better of the two here: the runs are the pull request's own, on its merge with `main` and with the
classifier reading its paths, while a run dispatched by hand is the whole pipeline, with the four macOS jobs and the
publication to GitHub Packages. The person who approves the runs is the one who must read the numbers anyway.

## Prior art

Flutter's device lab uploads a task's performance metrics to its own infrastructure as soon as the task succeeds
(`dev/devicelab/README.md`), and the team reads them on a dashboard. Nobody reviews a number first, since it is a trend for the
team. Ours are a claim in the README, comparing us with Blazor, so a person reads them before they are public, and the raw
data is committed beside them.

## Capabilities

### Modified Capabilities

- `benchmarks`: a full run opens the pull request that publishes it.
- `working-agreement`: a change to the benchmark's workflow runs the benchmark's job in CI.

## Impact

`.github/workflows/benchmarks.yml` gains two jobs. The one that opens the pull request is the only one with write
permissions (`contents`, `pull-requests`), and it builds nothing. The site's half is a change of the site's own repository: it
reads the report on `main` again while it runs, so a merged run needs no deploy there and no credential here.
