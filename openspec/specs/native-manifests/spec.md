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
