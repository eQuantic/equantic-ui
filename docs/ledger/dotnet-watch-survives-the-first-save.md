- **2026-12-15 · dotnet watch survives a sample's first save, and the edit-to-view measure says how far a save got**:
  every project that declares its API carried `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` twice as additional
  files, from `Directory.Build.targets` and from the PublicApiAnalyzers package's own targets. A build never minded.
  Once a hot-reload rebuild wrote into a project dotnet watch watches, it reloaded the projects, Roslyn's
  GeneratorDriver threw "Cannot find the old value" on the duplicate, and dotnet watch and the app ended on the first
  save: the queue's edit-to-view step then waited 300 seconds, measured one edit of four and failed its group. The
  files are added once, RS0016 and RS0017 still fire, and `AdditionalFilesTests` fails on a project that carries a file
  twice. The measure names a dotnet watch that failed at once, waits for a save as long as its path moves, says where a
  save stopped, and makes once more a save whose path ended without the screen showing it. Measured on a Mac: four
  edits of four with the fix, twice, and the crash on every run without it.
  [#2403](https://github.com/eQuantic/equantic-ui/issues/2403)
