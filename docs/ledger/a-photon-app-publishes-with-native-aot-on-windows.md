- **2026-12-11 · A Photon app publishes with Native AOT on Windows, and CI holds its warnings and its image**: a Task under
  #307 ([#2204](https://github.com/eQuantic/equantic-ui/issues/2204)), the first row of the native track's Native AOT
  matrix that the owner promised in Discussion #1518. `dotnet publish -p:PublishAot=true` failed at restore on every
  host (NETSDK1207, on the two netstandard2.0 projects an app builds with, which no edge's `GlobalPropertiesToRemove`
  reaches), so no Photon app had ever been published with it; the two projects declare the property local and false now.
  The `aot-windows` job publishes `samples/PhotonDesktop` for `win-x64` on `windows-latest`, counts its `IL2xxx` and `IL3xxx`
  warnings per code and per source against a baseline that may only shrink (none today: the publish reports none), and
  runs the image with 120 frames: it presented them through the Reference backend, built its 124 accessibility elements and
  exited 0, and the check reads what it printed, never only its exit code. A warning planted in the sample failed the job
  naming `IL2026` and `IL3050` at its file, and the image built from that code crashed, which the image check reported. Not covered
  yet: macOS, iOS, Android and Linux.
