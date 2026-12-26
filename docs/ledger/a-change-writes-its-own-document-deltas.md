- **2026-12-26 · A change that grows every document writes a delta of its own**: a Task under #2736
  ([#2878](https://github.com/eQuantic/equantic-ui/issues/2878)). A document's size was recorded one file per route, so a
  change to the shell, the theme or the vocabulary's classes wrote all 37 records, and any two of them conflicted in every
  one: eleven open branches could only land one at a time, each measuring and running its CI again. A change now writes
  one file, the bytes every page moved by, the pages that moved by something else and what the bytes bought, a page is
  held to its record and every delta, and a release folds the deltas (`scripts/fold-document-budget.sh`), as the served
  runtime's budget has done since #1489
