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
- **What the compiler writes follows**, when an app asks for it with `EmitCompilerGeneratedFiles` and names no folder. A
  folder the app names is kept.
- **CI builds an app with a `.resx` for Android**, from the packages just made, with and without a Java class to bind.

Nothing changes on the web, on the desktop or on an iPhone, where the files stay where they were.

## Impact

- `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.targets`, and `src/eQuantic.UI.Sdk/Sdk/Sdk.targets`, which names the same folder by
  the same property so that a test can go on comparing the two SDKs' definitions.
- `scripts/check-android-app.sh`, run by CI's `build-packages`.
- `openspec/specs/resource-accessors`.
