- **2026-12-18 · A run dispatched on a branch reads that branch's wiki pages**: a Bug under #2498
  ([#2516](https://github.com/eQuantic/equantic-ui/issues/2516)). A pull request that changes the Apple track asks
  for the macOS jobs with `gh workflow run ci.yml --ref <branch>`, and that run read the wiki's master: the wiki
  step's branch came only from `github.head_ref`, which a dispatch leaves empty. So it failed the wiki guards its pull
  request's own run passed (#2489's run 49953586028). `scripts/checkout-wiki.sh` now decides the branch from the
  run's facts, which both wiki steps of `ci.yml` pass in place of the expression each computed: the event, the pull
  request's head repository and branch, and the ref. A dispatch on a branch reads its wiki branch, and a dispatch on
  a tag, a push and a fork's pull request read master. The self-test states every fact for each case and reads
  `ci.yml`, failing on a step that does not pass one. Each rule removed fails its case, and the real wiki checks out
  at a dispatched branch's wiki branch. Proposed and archived through OpenSpec (`openspec/specs/working-agreement`).
