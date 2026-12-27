# Proposal

Closes #2401, a Task under #160 (Instruments that fail, not warn).

## Why

Every pull request that breaks a contract adds its entry to the wiki's Upgrading page, in English
and in Portuguese, under the one heading of the next release. Any two open at once conflict in
`Upgrading.md` and `locale/pt-BR/Upgrading-pt-BR.md` as soon as the first one's wiki branch reaches
master. On 2026-12-14 and 12-15 that happened to #2348, #2389, #2392 and #2347, some of them twice.
The first time it threw #2348 out of the merge queue, since `scripts/checkout-wiki.sh` refuses a wiki
branch that does not merge and the wiki guards then fail. Every other time, a session merged wiki
master by hand and ran the guards again before the pull request could be queued. In the wiki's
history a merge conflicted on these two pages 164 times, counting each page.

## What Changes

- The wiki's `.gitattributes` marks every copy of Upgrading `merge=union`. Where two branches wrote
  at one place, git keeps both sides one after the other, so two entries appended under one heading
  merge, each whole. Nothing merges the wiki on GitHub, whose merge reads no attribute (#892): the
  sessions and the queue's checkout merge it with git.
- The queue's checkout merges in git's `diff3` conflict style, which keeps each side as it was
  written. In the default style a union shares the blank line two entries end with, and the second
  entry's heading meets the first one's last line.
- `WikiUpgradingPagesTests` reads every copy of Upgrading and fails on what a union keeps that
  nobody wrote: a release's heading twice, a subsection heading twice in one release's section, its
  opening bold line ("What got simpler.") twice, a heading with text right above it, a list item
  under text that opens no list, and releases out of newest-first order.
  It checks the attribute on every copy, and merges two branches built from the real pages, in both
  conflict styles, to prove the merge and the guard.
- The checkout's self-test merges two such branches through a merge group and reads the page.
- The Workflow section of `CLAUDE.md` and `AGENTS.md`, `CONTRIBUTING.md` and the docs writer's
  instructions say how an entry is written and how the wiki is merged.

For a developer who uses the SDK: nothing changes. This reaches no part of what ships (not eqc, the
runtime, a realizer, a shell, an SDK or a template), and neither the public surface nor the
developer surface moves.

## Principles

- An instrument that fails beats one that warns: every way a union goes wrong in silence that the
  replay found is a rule of the guard, and the guard has a case for each.
- Prefer the mechanism that exists to a home-grown one: git's own merge driver, read from a file the
  wiki commits, instead of a fold that the wiki would need new machinery for.
- The structural fix is the ledger's, a file per entry (#892). The design weighs it, and says why the
  wiki takes the driver instead.
