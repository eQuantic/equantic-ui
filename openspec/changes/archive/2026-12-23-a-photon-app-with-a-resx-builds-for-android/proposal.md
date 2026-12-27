# Proposal

Closes #2762, a Bug.

## Why

A Photon app with a `.resx` does not build for Android. The native template carries one, so its app moved to
`net10.0-android` is enough: every build fails with CS2001, the first, the next one, and one after a property changed.

The SDK writes the class of a `.resx` to `obj/…/generated` during `PrepareResources`. .NET for Android keeps the C# of an
app's Java bindings in the same folder, and takes every `.cs` under it for one. When there is nothing to bind it deletes
them all before the compile, so the class is in `Compile` and no longer on disk. No app in the repository could say so:
`samples/WalletMobile`, the one built for Android, has no `.resx`.

## What Changes

- **On Android, what the SDK writes has a folder of its own**, `obj/…/equantic/generated`: the class of each `.resx`, the
  vector catalog and the font catalog. The bindings keep `obj/…/generated`, and .NET for Android cleans it as before.
- **What the compiler writes follows**, when an app asks for it with `EmitCompilerGeneratedFiles` and names no folder, or names
  the bindings' or one inside it. Any other folder the app names is kept, and the class of a `.resx` goes there with what the
  compiler writes, as on every platform.
- **The visual editor reads the new folder** beside the one it is given.
- **A vector or font catalog is written again when the app takes another version of the SDK**, and `dotnet clean` removes it, on
  both SDKs. On Android .NET's cleaning of the folder had done both by accident.
- **CI builds an app with a `.resx` for Android**, from the packages just made, with and without a Java class to bind.

On the web, on the desktop and on an iPhone the files stay where they were.

## Impact

- `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets`, and `src/eQuantic.UI.Sdk/Sdk/Sdk.targets`, which names the same folder by
  the same property so that a test can go on comparing the two SDKs' definitions.
- `scripts/check-android-app.sh`, run by CI's `build-packages`.
- `src/eQuantic.UI.Design`, the host the VS Code extension carries.
- `openspec/specs/resource-accessors` and `openspec/specs/vector-catalog`.
