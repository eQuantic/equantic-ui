## Why

Closes #2965, a sub-issue of #2901.

A Photon app whose content folder has a dot in its name, `assets-v1.2` say, did not build for a Mac. The app's whole
output goes under `Contents/MacOS`, where `codesign` takes any folder with a dot in its name for a nested bundle. It finds
none and refuses the whole app: `bundle format unrecognized, invalid, or unsuitable`. `dotnet build` and `dotnet publish`
both sign, so both failed, and the message named the folder without saying that its name was the reason. The folder may be
inside another one, may start with the dot (`.config`), and may be one a package brought (`runtimes/osx.10.10-x64`).

.NET puts no such limit on a content folder, and the app that reads it from `AppContext.BaseDirectory` runs on every other
target.

## What Changes

- A folder `codesign` would take for a bundle, and that is none, goes under `Contents/Resources/BaseDirectory`, and a
  relative link stands in its place under `Contents/MacOS`. The app signs, verifies, and reads its files where it always did.
- A bundle a package ships, a framework or a plug-in with its `Info.plist`, stays where it is, where its code is signed.
- Native code in a folder set aside is signed first, by itself, with the identity and the runtime of the app: under
  `Resources` a signature seals code as data.
- An app with no such folder is built as before, and an app writes nothing new.

## Capabilities

### New Capabilities

- `mac-bundles`: what goes inside a Mac app's bundle, and where, so that it signs and the app finds it.

### Modified Capabilities

(none)

## Impact

- **eqicon**: `MacAppPayload.Populate`, which rebuilds the bundle from the payload.
- **The native SDK** (`Sdk.targets`): one more call of `codesign` in the development bundle and in the shipped one, only
  when a folder set aside holds a library.
- Neither the contract's surface nor the developer surface moves.
