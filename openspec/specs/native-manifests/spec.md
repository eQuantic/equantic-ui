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
- **THEN** the bundle keeps the project's `ApplicationId`, and the compiler reports `EQ3009` at the line, naming the key
  and the property

#### Scenario: A list the app's own file holds

- **WHEN** an app's `Info.plist` lists a scheme under `CFBundleURLTypes` and its `Program.cs` states `UrlScheme("acme")`
- **THEN** the built `Info.plist` still lists the scheme of the app's file
