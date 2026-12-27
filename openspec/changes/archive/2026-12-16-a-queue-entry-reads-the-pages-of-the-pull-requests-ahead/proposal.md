# Proposal

Closes #2442, a Bug under #2069, found when #2422 left the merge queue on 2026-12-16.

## Why

A merge queue's run reads the wiki's master with two sets of wiki branches merged onto it: those of
the pull requests already merged whose branch still waits, and those of the group's pull requests,
read from the commits between the event's base and head. When the run's entry sits behind a pull
request the queue has not merged yet, the event's base is that pull request's queue commit, not
main's tip. That pull request is then in neither set: its commit is outside the range, and it is
still open, so the merged list leaves it out. The run holds its code and reads the wiki without its
pages.

Run 49731644809 was #2422's entry. Its base was `113bb492b`, #2421's queue commit, whose parent
`5c9719625` was main. The API answers `113bb492b...363dbd48a` with #2422's commit alone, and
`5c9719625...363dbd48a` with #2421's and then #2422's. Five `WikiUpgradingPagesTests` failed on
#2421's missing pages, and the queue dropped #2422, whose own change was sound.

## What Changes

- `queue_branches` in `scripts/checkout-wiki.sh` reads the commits between the target branch's tip,
  the branch the queue's ref names, and the run's head: the pull requests queued ahead of the entry
  that have not merged yet, then its own group's, in the queue's order. The last one must still be
  the pull request the ref names. One that merges between the two readings is named twice and
  merged once, as the checkout already merges a branch once.
- The event's base is read by nothing any more, so `EQ_QUEUE_BASE` leaves the script and both of
  `ci.yml`'s wiki checkout steps.
- `scripts/checkout-wiki.sh --self-test` gains a case: an entry queued behind an open pull request
  reads that one's pages, and not those of an open pull request outside the queue.

For a developer who uses the SDK: nothing changes. This reaches no part of what ships (not eqc, the
runtime, a realizer, a shell, an SDK or a template), and neither the public surface nor the
developer surface moves.

## Principles

- An instrument that fails beats one that warns: the checkout still fails when the range does not
  end with the pull request its ref names, rather than read master.
- Prefer the structural fix to the patch: the range is read from the point the wiki's master stands
  for, main's tip, rather than adding the open pull requests to a list built from the wrong point.

## Impact

- `scripts/checkout-wiki.sh`: `queue_branches` and its self-test
- `.github/workflows/ci.yml`: the two wiki checkout steps
- `openspec/specs/working-agreement`: the requirement that a pull request's docs guards read its own
  wiki pages
- An entry under `docs/ledger/`
