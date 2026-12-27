- **2026-12-26 · A document's delta holds its own change's bytes, and an added page stands across a release**: the rest of
  [#2878](https://github.com/eQuantic/equantic-ui/issues/2878), found by the review of its first pull request, which was
  merged before the fix. The recorder measured against the records, so what `main` had moved under the margin with no delta
  went into every open change's own, and it now builds and serves the commit the change starts from. A page added by a
  change that stayed open across a release lost the folded deltas from its budget: its record is now its whole size, and
  names the deltas it holds
