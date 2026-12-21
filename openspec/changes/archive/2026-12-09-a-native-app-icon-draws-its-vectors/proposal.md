# Proposal

Closes #2010, a Bug under #1587.

## Why

An app icon written in C# (`Assets/AppIcon.cs`) compiles with the app's usings and, on the web, with the app's `Vectors` catalog beside it, so `Drawing(Vectors.Launcher, SizeValue.Fill)` draws the brand from its SVG. Since #1946, `eQuantic.UI.Sdk.Native` writes the same catalog for the app's screens, but its icon targets still handed eqicon the icon's source alone: the Android launcher, the iOS asset catalog and the icon drawn with no target framework (`EQuanticAppIcon`), the macOS bundle's `.icns` and the Windows `.ico`. So an `AppIcon.cs` that names `Vectors.Launcher` built the web icon and failed on every device head (CS0103), and the wiki told a native app to draw its icon as shapes.

## What Changes

- The native `_EQuanticAppIconInputs` asks for the catalog first (`DependsOnTargets="EQuanticVectors"`), since every head draws its icon before the compile, the Android one before the resources are collected. It computes `_EqAppIconSources` as the web SDK does: the icon, and the catalog beside it when the icon is C# and the catalog exists.
- The Android, iOS, Windows and macOS icon arguments, and the icon drawn with no target framework, hand `--source $(_EqAppIconSources)`, and the Android icon counts the catalog among its inputs, so a changed SVG draws the launcher again.
- `EQuanticVectors` does not change: the two SDKs keep it element for element alike, as `VectorCatalogOnBothSdksTests` holds.
- The wiki's Assets page, in its five languages, says the catalog reaches the icon on the web and on every device.

## Capabilities

### Modified Capabilities

- `app-icon`: each SDK hands the catalog to every icon it draws, written before the icon is drawn.

## Impact

- `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets`, and a comment of `src/eQuantic.UI.Sdk/Sdk/Sdk.targets`.
- Tests: `AppIconVectorsSdkTests` (new), and the two native probes of `EveryProgramTheSdksStartTests`.
- The wiki's Assets page, on the branch `fix/a-native-app-icon-draws-its-vectors`.
- No public surface moves. A native app's `AppIcon.cs` may now draw its SVGs on every head.
