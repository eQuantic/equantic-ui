# native-manifests Specification

## Purpose
What a native app's build writes into the platform's manifests from what the app declares in C#: the
capabilities it asks the device for, only where an API of the SDK uses them, and the facts stated on
`builder.Bundle`, on every platform that reads them, each key written once.

## Requirements

### Requirement: A capability is declared only when an API uses it

The builder SHALL offer no method for a capability no API of the SDK uses, and the generator SHALL refuse
`Use(DeviceCapability.X, …)` for one with `EQ3008` naming it. No such capability SHALL reach a manifest. The refusal
SHALL say where an app whose own platform code uses the capability states the permission of each platform.

#### Scenario: The general form

- **WHEN** an app writes `builder.Capabilities.Use(DeviceCapability.Contacts, "…")`
- **THEN** the build fails with one `EQ3008` naming `Contacts`, `builder.Bundle.Key` and `UsesPermission`

#### Scenario: A capability an API uses

- **WHEN** an app declares `UseCamera` or `Use(DeviceCapability.Location, …)`
- **THEN** it builds

### Requirement: A fact stated on the builder reaches the phone that reads it

A fact stated on `builder.Bundle` SHALL be in the iPhone's manifest, and SHALL win over the value Apple's packaging
writes under the same key by itself. A list the SDK writes from the app's declarations SHALL NOT replace one the app's
own `Info.plist` or a package's partial manifest holds. A fact only a Mac reads, and a key the project's file settles
before the manifest is merged (`CFBundleIdentifier`, `MinimumOSVersion`, `CFBundleExecutable`), SHALL NOT be written
there, and the compiler SHALL name the line that states one: a builder method whose fact only a Mac reads SHALL carry
.NET's platform mark for a phone, and a key stated by name SHALL be a warning, `EQ3009`, in an iPhone's build. A line
an `if` over .NET's `OperatingSystem` keeps off the system being built SHALL state nothing in that build: neither its
fact nor a diagnostic about it. A fact the app stops stating SHALL leave the app on the next build, with no clean one
between them.

#### Scenario: A key an iPhone reads

- **WHEN** an app states `builder.Bundle.Flag("ITSAppUsesNonExemptEncryption", false)` and is built for iOS
- **THEN** the key is in the built `Info.plist`

#### Scenario: A fact only a Mac reads

- **WHEN** an app states `Agent()` or `MinimumSystemVersion("13.0")` and is built for iOS
- **THEN** neither key is in the manifest, and the compiler reports `CA1416` once at each call

#### Scenario: One Program.cs for a Mac and a phone

- **WHEN** an app states `Agent()` and `Key("CFBundleIdentifier", "…")` under `if (OperatingSystem.IsMacOS())` and is
  built for iOS and for a Mac
- **THEN** the compiler reports nothing, the Mac's manifest has both keys, and the iPhone's has neither

#### Scenario: A name for each system

- **WHEN** an app states `CFBundleDisplayName` as `Acme for Mac` under `if (OperatingSystem.IsMacOS())` and as `Acme` in
  its `else`
- **THEN** the Mac's manifest says `Acme for Mac`, and the iPhone's says `Acme`

#### Scenario: The last fact is taken out

- **WHEN** an iPhone app that states one fact by name is built, the line is removed, and the app is built again
- **THEN** the built `Info.plist` no longer has the fact

#### Scenario: A key Apple's packaging writes by itself

- **WHEN** an app states `builder.Bundle.Key("CFBundleName", "Wallet")` and is built for iOS
- **THEN** the built `Info.plist` says `Wallet`, and not the assembly's name

#### Scenario: A key the project settles

- **WHEN** an app states `CFBundleIdentifier` on `builder.Bundle` and is built for iOS
- **THEN** the bundle keeps the app's id, and the compiler reports `EQ3009` at the line, naming the key and `EqBundleId`

#### Scenario: A list the app's own file holds

- **WHEN** an app's `Info.plist` lists a scheme under `CFBundleURLTypes` and its `Program.cs` states `UrlScheme("acme")`
- **THEN** the built `Info.plist` still lists the scheme of the app's file

### Requirement: An app states its id once

The native SDK SHALL take the app's id from `EqBundleId`, or from .NET's `ApplicationId` when only that is stated, and
SHALL give the same id to the Mac's bundle and its signature, to the iPhone's bundle and to Android's package. An
executable that states none SHALL have `com.equantic.` and its assembly's name, in letters that Apple's and Android's
systems both accept, and a build of it for a phone or a Mac that is not Debug SHALL warn (EQ4015) and name the property
that sets the id. The SDK SHALL refuse a project that states two different ids, before it restores, and two that differ in
the case of a letter are different. An id stated in a file MSBuild reads after the project's body
(`Directory.Build.targets`, the project's `.user` file) SHALL count as one stated in the project.

#### Scenario: The id is stated

- **WHEN** an app states `<EqBundleId>com.acme.cash</EqBundleId>` and is built for the Mac, for iOS and for Android
- **THEN** the three have the id `com.acme.cash`

#### Scenario: The template's app moves to a phone

- **WHEN** the app `dotnet new equantic-native` writes has its `TargetFramework` changed to `net10.0-ios` or to
  `net10.0-android`, and nothing else
- **THEN** it builds, under the default id `com.equantic.` and its name

#### Scenario: A name one of the systems refuses

- **WHEN** an app that states no id has the assembly's name `Cash_Flow-2`, `2048` or `Acme.New`
- **THEN** its id is `com.equantic.cashflow2`, `com.equantic.app2048` or `com.equantic.acme.appnew`

#### Scenario: Two ids

- **WHEN** a project states `EqBundleId` and a different `ApplicationId`, or the same one with a capital letter
- **THEN** the restore fails with EQ4014, which names both values

#### Scenario: The id is stated for every project of a repository

- **WHEN** a repository states `EqBundleId`, or `ApplicationId`, in its `Directory.Build.targets`
- **THEN** its app has that id on the Mac, on iOS and on Android

#### Scenario: A default id in a build that may ship

- **WHEN** an app that states no id is published for a Mac or a phone, in Release
- **THEN** the build warns with EQ4015, which says the id and names `EqBundleId`, and the same app's Debug build says nothing

#### Scenario: The app's own AndroidManifest.xml names a package

- **WHEN** an app's own `AndroidManifest.xml` has a `package`
- **THEN** Android's app keeps that package, whatever the project states

### Requirement: A list two sides fill holds what both say

The iPhone's manifest SHALL hold, under `CFBundleURLTypes`, `LSApplicationQueriesSchemes` and
`UIRequiredDeviceCapabilities`, every entry the app declares in C# or the SDK writes, and every entry the app's own
`Info.plist` lists, each scheme and each word once. The entries of the app's file SHALL be as it wrote them. Where a
package's partial manifest fills a list, its entries SHALL count as .NET for iOS leaves them, which by default is in place of
the ones the app's file has in that list. The two sides SHALL be joined where the build runs on a Mac. What the device must have, written as a dictionary, SHALL hold each declared word as one
the device must have. The orientations the app's file lists SHALL replace the SDK's, whole. A key that holds a single value
SHALL have one answer: a fact stated by name wins over the app's file, and the app's file wins over the sentence declared
for a permission. A list one side alone fills SHALL be that side's. An edit of the app's own `Info.plist` SHALL reach the app on
the next build, with no clean one between them.

#### Scenario: A scheme declared beside a sign-in's

- **WHEN** an app's `Info.plist` lists `msauth.com.acme.app` under `CFBundleURLTypes` and its `Program.cs` states
  `builder.Bundle.UrlScheme("acme")`
- **THEN** the built `Info.plist` lists both, each once, and a link on `acme://` opens the app

#### Scenario: The schemes an app asks about

- **WHEN** an app's `Info.plist` lists `msauthv3` and `mailto` under `LSApplicationQueriesSchemes` and its `Program.cs`
  calls `builder.Workspace.OpensMail().OpensPhone()`
- **THEN** the built `Info.plist` lists `msauthv3`, `mailto` and `tel`, each once

#### Scenario: What the device must have

- **WHEN** an app's `Info.plist` lists `arm64` under `UIRequiredDeviceCapabilities`
- **THEN** the built `Info.plist` lists `arm64` and `metal`

#### Scenario: What the device must have, as a dictionary

- **WHEN** an app's `Info.plist` has a dictionary under `UIRequiredDeviceCapabilities` that says `nfc` is needed
- **THEN** the built `Info.plist` says that `nfc` and `metal` are needed

#### Scenario: The way the app turns

- **WHEN** an app's `Info.plist` lists a landscape orientation
- **THEN** the built `Info.plist` lists what the app's file does and nothing else

#### Scenario: The app's file stops listing its scheme

- **WHEN** an app that fills `CFBundleURLTypes` from both sides is built, the entry leaves its `Info.plist`, and the app is
  built again
- **THEN** the built `Info.plist` lists the declared scheme alone

### Requirement: A capability nobody is asked about needs no reason

`builder.Capabilities.UseNetworkStatus()` SHALL be `android.permission.ACCESS_NETWORK_STATE` in an Android app's manifest
and nothing in an Apple one, and SHALL NOT stop the app that calls it. A capability a system asks the user about SHALL
need a constant reason, and the generator SHALL refuse one that is missing, blank or built at run time with `EQ3003`. A
declaration SHALL be read by the parameters of its call, whatever the number and the order of its arguments. A constant of
the app's SHALL name its capability as the member of `DeviceCapability` does, and a capability chosen at run time SHALL be
refused with `EQ3003`, never left out without a word.

#### Scenario: The network's state

- **WHEN** an app writes `builder.Capabilities.UseNetworkStatus()`, or the general form with an empty reason
- **THEN** it builds and starts, Android's manifest asks for `ACCESS_NETWORK_STATE`, and an iPhone's has no key for it

#### Scenario: Named arguments

- **WHEN** an app writes `Use(reason: "Reads the code on your card.", capability: DeviceCapability.Camera)`
- **THEN** Android's manifest asks for `CAMERA`

#### Scenario: A reason that is not there

- **WHEN** an app writes `UseCamera("")` or `UseCamera(" ")`
- **THEN** the build fails with `EQ3003`, which says the reason for `Camera` is blank

#### Scenario: A capability in a constant

- **WHEN** an app writes `Use(Reader, "Reads the code on your card.")`, with `Reader` a constant of value
  `DeviceCapability.Camera`
- **THEN** Android's manifest asks for `CAMERA`

#### Scenario: A capability chosen at run time

- **WHEN** the capability handed to `Use` is known only at run time
- **THEN** the build fails with `EQ3003` at the line, which says so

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
