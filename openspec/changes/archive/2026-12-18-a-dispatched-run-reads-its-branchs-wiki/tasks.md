# Tasks

## 1. The checkout

- [x] 1.1 `wiki_branch` in `scripts/checkout-wiki.sh` decides the branch from the run's event, head repository, head branch and ref. Verify: a dispatched branch reads its wiki branch, a dispatched tag reads master
- [x] 1.2 Both wiki steps of `ci.yml` pass the four facts in place of the expression. Verify: the real wiki checks out at a dispatched branch's wiki branch, and at master for a fork's pull request

## 2. Proof

- [x] 2.1 The self-test's cases for every event, each stating every fact. Verify: each rule removed fails its case
- [x] 2.2 The self-test reads `ci.yml`. Verify: a step without one fact, or with the old expression, fails naming the step
- [x] 2.3 The working agreement's wiki checkout sentence, in `CLAUDE.md` and `AGENTS.md` alike
- [x] 2.4 The ledger entry under `docs/ledger/`, citing #2516
