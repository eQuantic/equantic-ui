# Tasks

## 1. The checkout

- [x] 1.1 `queue_branches` compares the target branch the queue's ref names with the run's head, instead of the event's base, and keeps the check that the last pull request is the one the ref names.
- [x] 1.2 `EQ_QUEUE_BASE` leaves the script's header and checks and both wiki checkout steps of `ci.yml`.
- [x] 1.3 Verify against the real API and wiki: the API answers the range of run 49731644809 from main's tip at the time with #2421 and #2422, and from its base with #2422 alone; the fixed script, run with that run's head and ref, compares `main...<head>`, reads the waiting branch and checks the wiki out.

## 2. The self-test

- [x] 2.1 Add a case where the entry sits behind an open pull request, with an open pull request outside the queue, expecting the first one's pages and not the second's. Verify it fails against the script as it was, reading master without the pages ahead, with every other check passing; fails against a fix that reads every open pull request's branch; and passes with the fix. Verify `scripts/checkout-wiki.sh --self-test` passes all 29 checks.
- [x] 2.2 Add a case where the pull request ahead merges between the reading of the range and that of the merged pull requests, so both name its branch, expecting its pages read once and the run to go on.

## 3. The record

- [x] 3.1 Write the ledger entry under `docs/ledger/`, citing #2442.
