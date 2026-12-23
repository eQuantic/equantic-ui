# An app states its id once

## Why

A store knows an app by one id: a bundle identifier on Apple's systems, a package on Android. The native SDK had two
settings for it and each reached half of the platforms (#2798). The Mac's bundle and its signature read `EqBundleId`, and
the builds of .NET for iOS and .NET for Android read .NET's `ApplicationId`. So:

- an app that states neither, which is what `dotnet new equantic-native` writes, builds for the Mac and stops on the
  iPhone, and the error sends its developer to an Info.plist
- an app that states `EqBundleId` has its id on the Mac and none on the iPhone
- an app that states `ApplicationId` has it on the phones, and the Mac's bundle takes the default.

## What Changes

- `EqBundleId` is the app's id on every platform. The SDK gives .NET's `ApplicationId` the same value, and an app that
  states `ApplicationId` alone has that id on the Mac too.
- An app that states none has a default on every platform, in letters both systems take. **BREAKING** for a Mac app that
  states none and whose assembly's name has a `_` or a `-`: the default leaves the mark out, where it kept it before.
- The build says a default id, and names the property to set.
- Two different ids are refused before the restore (EQ4014).

## Impact

- `src/eQuantic.UI.Sdk.Native/Sdk/EqAppId.targets`, new, and `Sdk.targets`, which imports it.
- EQ3009 names `EqBundleId` as the property a fact stated as `CFBundleIdentifier` belongs in.
- The wiki's Photon, Diagnostics and Upgrading pages, `docs/DIAGNOSTICS.md` and `samples/WalletMobile`.
