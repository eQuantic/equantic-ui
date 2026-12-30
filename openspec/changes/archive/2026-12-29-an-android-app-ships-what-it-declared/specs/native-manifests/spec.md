# native-manifests

## ADDED Requirements

### Requirement: A declared connection is a permission on Android

An Android app that declares its outgoing connections, with `builder.Entitlements.RequireNetworkClient()` or with
`Require` and the same key, SHALL have `android.permission.INTERNET` in its manifest, once, in every configuration. An app
that declares none SHALL NOT be given the permission by the SDK. A declaration an `if` over .NET's `OperatingSystem` keeps
off Android SHALL ask for nothing there. The Mac's signature SHALL have the key as before.

#### Scenario: The package that ships

- **WHEN** an app writes `builder.Entitlements.RequireNetworkClient()` and is published for Android in Release
- **THEN** the bundle's manifest asks for `INTERNET`, and for no permission the app did not declare

#### Scenario: The general form

- **WHEN** an app writes `builder.Entitlements.Require(PhotonEntitlements.NetworkClient)`
- **THEN** Android's manifest asks for `INTERNET`

#### Scenario: A line for a Mac

- **WHEN** an app writes `if (OperatingSystem.IsMacOS()) builder.Entitlements.RequireNetworkClient();`
- **THEN** Android's manifest does not ask for `INTERNET` on its account, and the Mac's signature has the key

#### Scenario: An app that asks by itself too

- **WHEN** an app that declares its connections also has `[assembly: Android.App.UsesPermission("android.permission.INTERNET")]`
- **THEN** it builds, and the manifest asks for `INTERNET` once
