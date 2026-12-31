# Proposal

Closes #3342 and #3343, sub-issues of #3142 (the bugs of the 1.0 sweep). An Android app that declares its connections has the permission to open them in the package it ships, and that package no longer holds the source of its icon.

## Why

Both are in the Release package alone, or are seen only by opening it, so nobody met them while developing.

- **The network.** `builder.Entitlements.RequireNetworkClient()` is how an app says it opens connections. On a Mac it is a key of the signature. On Android it was nothing, and Android refuses every connection of an app with no `android.permission.INTERNET`. .NET for Android adds that permission by itself to a debuggable package, for its debugger, so the app worked on every phone of its developer. A Release package of an app that declares it, on an Android 16 emulator with a server on the same machine, opened, drew its first screen, and none of its requests reached the server.
- **The icon's source.** .NET for Android packs every file under `Assets/`. The SVGs and the fonts there already leave that set, and the file the icon is made from never did: a Release package held `assets/AppIcon.cs`, word for word, and an icon given as a picture was packed a second time beside the five sizes made from it.

## Prior art

- **Flutter** writes `INTERNET` in the manifest its template gives a debug build, for hot reload, and not in the one that ships. Its documentation asks the developer to add it to the main manifest by hand, and an app that forgets fails in the store as this one did.
- **.NET MAUI** writes `INTERNET` and `ACCESS_NETWORK_STATE` in the template's `AndroidManifest.xml`, so every app asks for both, whether it opens a connection or not, until its developer deletes them.
- **Blazor** in a phone app is a MAUI one.
- For the icon, both keep its source out of what ships: Flutter packs only the assets `pubspec.yaml` lists, and MAUI's icon is an item of its own, `MauiIcon`, outside the raw assets.

An eQuantic.UI app has no manifest to edit, so Flutter's answer is not open to it. MAUI's makes an app ask for what it may not use, and a store shows what an app asks for. This takes the declaration the app already makes, in C#, and carries it to the one system that did not read it.

## What Changes

- `RequireNetworkClient()`, and the general form with its key, is `android.permission.INTERNET` in an Android app's manifest, in every configuration. Android grants it when the app is installed and shows it to nobody, so no reason is asked for.
- A line under .NET's own guard for another system, `if (OperatingSystem.IsMacOS())`, asks Android for nothing, as a fact on `builder.Bundle` already does.
- No C# file the app compiles from `Assets/` is packed, nor the file `EqAppIconSource` names. Every other file is, as before, C# the app took out of its compilation included.
- `scripts/check-android-app.sh` publishes the template's app in Release and reads the permissions and the assets from the bundle.

What a developer writes does not change. An app that opens a connection and never declared it still works in Debug and not in Release: it adds the one line. Telling that from the code, as a warning, is out of this change, since a connection may be opened by a library the build does not read.

## Capabilities

### Modified Capabilities

- `native-manifests`: a connection the app declares is a permission on Android.
- `app-icon`: what an icon is made from is not in Android's package.

## Impact

- **Code:** `eQuantic.UI.Native.Generators` (`EntitlementDeclarations`, `PhotonProgramGenerator`), `eQuantic.UI.Sdk.Native` (`Sdk.targets`), the documentation of `PhotonEntitlementsBuilder` and `PhotonEntitlements`.
- **Public surface:** unchanged.
- **Unchanged:** a Mac's signature, an iPhone, Windows and the web.
