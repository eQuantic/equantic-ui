# Tasks

## 1. The network

- [x] 1.1 The generator writes the permission for the declared key, beside the entitlement. Verify: `EntitlementPermissionTests` fails with nothing written, with the permission given to every Android app, and with the guard not read.
- [ ] 1.2 An app that also asks with .NET for Android's own attribute builds, with the permission once in the manifest. Verify: read from a built package.

## 2. The icon's source

- [x] 2.1 No C# compiled from `Assets/` and not the icon's own file are packed. Verify: `OnAndroid_WhatTheIconIsMadeFromIsNotPacked` fails without the removal, and with every picture removed, and `OnAndroid_CSharpTheAppShipsAsContentIsPacked` with every C# file removed.

## 3. The proof

- [ ] 3.1 `scripts/check-android-app.sh` publishes the template's app in Release and reads its bundle. Verify: it fails with each fix taken out.
- [ ] 3.2 An app's Release package on an Android 16 emulator reaches a server on the same machine, where the same app on `main` reached none.
- [x] 3.3 The ledger's entry, the wiki in its five languages, and the company site searched.
