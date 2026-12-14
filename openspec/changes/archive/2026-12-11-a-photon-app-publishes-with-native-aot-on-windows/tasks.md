# Tasks

## 1. The publish

- [x] 1.1 `eQuantic.UI.Sdk.Tasks` and `eQuantic.UI.Native.Generators` declare `PublishAot` local and false, and the
  native SDK's edge to the generator strips the globals. Verify: `dotnet publish samples/PhotonDesktop -r osx-arm64
  -p:PublishAot=true` restores (it met NETSDK1207 on both projects before), and the same on `windows-latest`
- [x] 1.2 The Windows publish ends in a native image: measured on `windows-latest`, no managed assembly beside the exe

## 2. The warnings

- [x] 2.1 `scripts/check-aot-warnings.cs` and `scripts/aot-warnings.baseline.txt`, with a self-test. Verify: a warning
  planted in the sample behind a `#pragma` is read from the real publish's log and fails naming `IL2026` and `IL3050`
  at its file; the clean log passes
- [x] 2.2 The count on `windows-latest`: no IL2xxx or IL3xxx warning, so the baseline holds no entry

## 3. The image

- [x] 3.1 `scripts/check-aot-image.cs`, with a self-test. Verify: the macOS image of the same sample passes it, and each
  way of not drawing the self-test lists fails it
- [x] 3.2 The image on `windows-latest` presents 120 frames through the Reference backend, builds 124 accessibility
  elements and exits 0

## 4. CI

- [x] 4.1 The `aot-windows` job and the `aot` switch of `scripts/ci-changes.sh`, with the classifier's cases
- [x] 4.2 Verify against the real thing: the job passes in a run of this branch, and fails in a run of a branch with a
  trim and an AOT warning added to the sample, naming both

## 5. Documentation

- [x] 5.1 The wiki's Photon page in its five languages, a section under the mark of 0.2.0-preview.81, and the ledger's
  entry
