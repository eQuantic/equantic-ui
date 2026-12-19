- **2026-12-17 · Two builds write the runtime's set one at a time**: two builds of the Server from one checkout in
  different configurations, `dotnet watch` rebuilding Debug beside `dotnet test -c Release`, shared the runtime set's
  scratch folder and its served one. Each run deleted the scratch folder the other's bun was still reading, and both
  wrote the one served folder, so one failed with bun refusing the set. `eqc runtime-set` now holds each folder it
  writes for its whole run, through a lock file opened with no sharing, which the system releases when the process ends.
  A second build waits, then finds the set in place. Debug's eqc and Release's write the same 662 files, byte for byte,
  so one served folder serves both. A build that cannot hold a folder within ten minutes fails, naming the folder and its
  holder. `TwoBuildsOfTheRuntimeSetTests` holds it, failing with no lock and with the scratch folder held alone.
  [#2473](https://github.com/eQuantic/equantic-ui/issues/2473)
