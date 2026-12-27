# Tasks

## 1. The catalog beside every head's icon

- [x] 1.1 The native `_EQuanticAppIconInputs` depends on `EQuanticVectors` and computes `_EqAppIconSources` as the web SDK's does. Verify: `VectorCatalogOnBothSdksTests` still finds the catalog's targets alike
- [x] 1.2 The Android, iOS, Windows and macOS icon arguments and the icon drawn with no target framework hand `--source $(_EqAppIconSources)`, and the Android icon's inputs list the catalog

## 2. Proof

- [x] 2.1 `AppIconVectorsSdkTests`: an `Assets/AppIcon.cs` drawing `Vectors.Launcher` from `Assets/launcher.svg`, each head's target run with this build's eqicon (iOS, Android, Windows, no target framework), and the centre of the drawn icon read back as the SVG's indigo. Verify: every case fails on main's native `Sdk.targets` and passes with the change
- [x] 2.2 The macOS probe of `EveryProgramTheSdksStartTests`: an `AppIcon.cs` with a catalog beside it, and both of the bundle's icon calls hand both files. Verify: it fails on main's native `Sdk.targets`
- [x] 2.3 The full local suites
- [x] 2.4 The Windows case reads the colour of the `.ico`'s 256-pixel image back, as the other heads' do (review, round 1). The macOS icon drawn with the real eqicon is #2396

## 3. Documentation

- [x] 3.1 The wiki's Assets page in its five languages, on the branch named like the pull request's
- [x] 3.2 One ledger entry under `docs/ledger/` citing #2010
