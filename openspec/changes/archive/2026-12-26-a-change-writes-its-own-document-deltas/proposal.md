## Why

Closes #2878, a Task under #2736. The size of every document the dashboard sample serves is recorded one file per
route, so two changes to two pages never meet on one record. A change to what every page carries, the shell, the theme
or the vocabulary's classes, writes all 37 of them, and any two such changes conflict in every one. On 2026-12-24 four
open pull requests did, each pair of them conflicting, and by 2026-12-26 eleven open branches wrote records: they could
only land one at a time, each merging main, measuring, pushing and waiting for its CI after the one before it.

## What Changes

- A change that moves a document writes a delta of its own, `Budgets/documents/changes/<branch>.json`, the shape of the
  served runtime's (#1489, #1922): `deltaBytes`, what every route moved by, `routes`, the ones that moved by something
  else, and `bought`, what the bytes bought.
- A route is held to its record plus every delta. The 1% over it and the 5% under it stay as they are, over that sum.
- `EQ_UPDATE_DOCUMENT_BUDGET=1` writes the change's own delta and never a record that exists, and asks for
  `EQ_DOCUMENT_BOUGHT`. A page the change adds gets the record it lacks, and a page it removes loses its own.
- `scripts/fold-document-budget.sh` adds the deltas to the records at a release, beside `fold-runtime-budget.sh`. The two
  read and remove deltas through one module, `scripts/budget_deltas.py`, and the two budgets' tests through one type,
  `ChangeDelta`.
- No record moves here.

## Capabilities

### New Capabilities

### Modified Capabilities

- `served-document`: a document is held to its record and every change's delta, and a release folds the deltas.

## Impact

- **Apps**: none. No package changes, and neither the public surface nor the developer surface moves.
- **Contributors**: a change that grows a page records one file, with a sentence on what the bytes bought. A branch that
  wrote records takes main's back and records its delta.
- **Releases**: one more fold, in the same commit as the others.
- **Rules followed**: an instrument that fails (docs/PRINCIPLES.md), and one file per change, as the ledger, the public
  API and the runtime's budget already have.
