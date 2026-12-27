# Proposal

Closes #2516, a Bug under #2498.

## Why

A pull request that changes the Apple track asks for the macOS jobs on its branch with
`gh workflow run ci.yml --ref <branch>`. That dispatched run read the wiki's master instead of the branch's own
wiki branch: the step's `EQ_WIKI_BRANCH` came only from `github.head_ref`, which a dispatch leaves empty. So the
run that exists to prove the macOS jobs failed the wiki guards on every such pull request that brings wiki pages,
a failure that was not theirs (#2489's run 49953586028, `WikiDiagnosticsTests` on all three systems, which its
pull request's own run passed).

## What Changes

- **The checkout decides the branch from the run's facts.** Each step that checks the wiki out passes the run's
  event, its pull request's head repository and head branch, and its ref, as GitHub names them, through the
  environment. `scripts/checkout-wiki.sh` reads the pull request's head branch when the pull request is this
  repository's, the dispatched branch for a run dispatched on one, and nothing otherwise (a push, a tag, a fork's
  pull request, a dispatch on a tag). The two expressions in `ci.yml` that each computed it are gone.
- **The self-test proves every case,** the dispatched branch, a dispatched tag, a push, a fork's pull request, a
  pull request whose head repository is gone and a run that names no repository among them, each stating every
  fact so the job that runs it cannot leak its own. It also reads `ci.yml` and fails when a step that checks the
  wiki out does not pass one of the four facts, naming the step.

## Capabilities

### Modified Capabilities

- `working-agreement`: a run dispatched on a branch reads that branch's wiki branch, and the checkout's facts are
  passed by every step that checks the wiki out.
