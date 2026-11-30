- **2026-11-29 · The twin's half of a theme colour reading its own variable has its test**: a runtime spec mirrors
  `ContrastLevelStylesheetTests.ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable`, so the twin's half of #1951's
  round-1 fix (the map matches a value whole first, and the colours written with a More pair first) fails a test when
  it goes, as the C# half already did ([#2030](https://github.com/eQuantic/equantic-ui/issues/2030), under
  [#1587](https://github.com/eQuantic/equantic-ui/issues/1587)).
