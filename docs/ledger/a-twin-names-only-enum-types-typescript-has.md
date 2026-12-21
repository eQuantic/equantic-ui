- **2026-12-19 · A twin names only the enum unions the runtime writes**: a private enum nested in a class of the
  vocabulary was annotated and imported as `$KindValue`, a union no generator writes, since the runtime writes the
  unions of top-level enums alone (`EnumUnionsTsGenerator.UnionsIn`), and the runtime's `tsc` refused the twin with
  TS2305 while the transpilation tests and the bundle passed. `VocabularyUnionFor`, which every annotation path asks,
  now names a union only for a top-level, non-`file` enum, and a nested or `file` enum crosses as its member string.
  The issue's other shape, an array of a public enum, is already annotated with its union and imported, and the same
  test pins it. [#2203](https://github.com/eQuantic/equantic-ui/issues/2203)
