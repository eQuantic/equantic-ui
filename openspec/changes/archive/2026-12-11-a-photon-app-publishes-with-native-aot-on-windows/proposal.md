# Proposal

Closes #2204, a Task under #307 (Desktop, Track W: the workstreams the plan still owes). It is the first row of the
native track's Native AOT matrix that the owner promised in
[Discussion #1518](https://github.com/eQuantic/equantic-ui/discussions/1518): a Photon desktop app published with
`PublishAot` on Windows, its trimming and AOT warnings held in CI, and its image proved to start and draw.

## Why

A user asked whether the SDK supports Native AOT on every platform and named Windows as the one that matters. The
answer was that there is no supported matrix: `tests/eQuantic.UI.Aot.Harness` publishes the component library with
`PublishAot` and proves its satellites ride into the image, and `eQuantic.UI.Sdk.Native` already knows when an app is
AOT (on macOS it declares no runtime entitlements for one), but no job publishes a Photon app with AOT on any
system, and none counts its warnings. A claim the build does not exercise is not one the project can make.

Measuring it found two things. `dotnet publish -p:PublishAot=true` failed at restore, on every host, before any
native compiler ran: NETSDK1207 on the two netstandard2.0 projects an app builds with. And once it was made to
restore, the Photon desktop sample publishes with no trimming or AOT warning on Windows, and its image starts, presents
its frames through the Reference backend on a runner with no GPU, builds its UI Automation tree and exits by itself.
That is the row.

## What Changes

- `eQuantic.UI.Sdk.Tasks` and `eQuantic.UI.Native.Generators` declare `PublishAot` local to them and false, and the
  native SDK's edge to the generator strips the globals the way the tool edges beside it do. A restore no edge can
  reach no longer meets NETSDK1207.
- CI gains `aot-windows`: `dotnet publish samples/PhotonDesktop -r win-x64 -p:PublishAot=true` on `windows-latest`,
  through the SDK as this tree builds it.
- `scripts/check-aot-warnings.cs` reads the publish's log, counts every IL2xxx and IL3xxx warning per code and per
  source, and compares them with `scripts/aot-warnings.baseline.txt`, which may only shrink: a new warning fails and
  names its code and its source, a line above what the publish reports fails too, and the regenerator refuses to
  write a longer list. A log in which the native compiler never ran is not trusted with a count of zero.
- `scripts/check-aot-image.cs` runs the image with `--Photon:MaxFrames 120` and reads what it prints: the frames line
  only a window loop that ran to its end writes, the backend it drew through, an accessibility tree that is not
  empty, no contained error, and an exit by itself with code 0. An executable with its managed assembly beside it is
  refused as not being an image.
- Both scripts have a self-test, which the job runs first.
- `scripts/ci-changes.sh` gains the `aot` switch: a pull request runs the job when it touches the native track, the
  SDKs or the build's own files, and a push to main and a merge group always run it.
- The wiki's Photon page, in its five languages, says what the row covers, the warning count, and what is not
  covered yet (macOS, iOS, Android and Linux), under the mark of 0.2.0-preview.81.

For a developer: nothing to write. `<PublishAot>true</PublishAot>` in the csproj, or `-p:PublishAot=true` on the
command line, publishes a Photon app on Windows to a native image.

## Capabilities

### New Capabilities

- `native-aot`: a Photon app publishes with Native AOT, its warnings are held, and its image starts and draws.

## Impact

- **Public surface**: none moves. The two netstandard2.0 projects are tools; the developer surface (MSBuild
  properties, configuration, templates) does not move either.
- **Parts reached**: the SDKs (`Sdk.props` of the native SDK, the two tool projects), CI (`ci.yml`,
  `ci-changes.sh`, two scripts and a baseline), the wiki.
- **Not covered, and said so**: macOS (a native image of the sample is made and draws on a Mac, but its
  development bundle fails under `PublishAot` without `UseAppHost`), iOS, Android and Linux. Each is a later row.
- **Principles followed**: 8 (the image is judged from what it prints, never from an exit code), 9 (a count of zero is
  not trusted from a log that never ran the compiler), the product principle (an app declares `PublishAot` and nothing
  else; the SDK does the rest).
