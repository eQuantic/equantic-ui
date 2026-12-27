- **2026-12-26 · The guard of the Upgrading pages writes the release it adds to**: a Bug under #2901
  ([#3091](https://github.com/eQuantic/equantic-ui/issues/3091)). Two of its tests added their entries to the newest
  release the wiki had that day, and expected an entry's bullet and its section to stand apart, which holds only while
  that release has a `###` section. A release just opened, or one whose entries are bullets alone, turned both red with
  nothing wrong on the page. Every merge the guard tries now adds to a release of its own over the wiki's real pages,
  and the shapes where the two places are one are cases by themselves.
