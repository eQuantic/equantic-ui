## Why

Closes #2878. #3067 gave each change a delta of its own for the documents the dashboard sample serves, and was merged with
two defects its review found, both between pull requests that are open at once:

- The recorder took a page's size less its record and the other deltas. What `main` had moved under the margin with no
  delta, up to 1% over a page's budget or 5% under it, went into every open change's own, once for each of them, so two
  changes that each passed could fail every page once both landed.
- A page a change adds was recorded at its size less the deltas on `main`. A release folds those deltas away while the
  change is open, and the page's budget was then short of them.

## What Changes

- A delta is what the change moved each page by since the commit it starts from, as the served runtime's is (#1922).
  Recording builds that commit's own sample and serves it: `EQ_DOCUMENT_BASE`, or the branch's fork from `origin/main`. It
  takes a few minutes, and only a recording pays it.
- An added page's record is its whole size, and names in `holds` the changes whose deltas that size holds, its own
  included. The budget and `scripts/fold-document-budget.sh` leave those out, whether their files are still there or not.
- Recording asks for `EQ_DOCUMENT_BOUGHT` before it builds anything.
- No record and no delta moves here.

## Capabilities

### New Capabilities

### Modified Capabilities

- `served-document`: a delta holds its own change's bytes and none that `main` moved, and an added page's budget stands
  across a release's fold.

## Impact

- **Apps**: none. No package changes, and neither the public surface nor the developer surface moves.
- **Contributors**: recording takes minutes in place of seconds, and says what the change itself cost.
- **Releases**: the same fold, which now reads what an added page's record holds.
