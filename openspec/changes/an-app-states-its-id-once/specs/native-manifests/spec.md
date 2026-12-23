## ADDED Requirements

### Requirement: An app states its id once

The native SDK SHALL take the app's id from `EqBundleId`, or from .NET's `ApplicationId` when only that is stated, and
SHALL give the same id to the Mac's bundle and its signature, to the iPhone's bundle and to Android's package. An
executable that states none SHALL have `com.equantic.` and its assembly's name, in letters that Apple's and Android's
systems both accept, and the build SHALL say it and name the property that sets it. The SDK SHALL refuse a project that
states two different ids, before it restores.

#### Scenario: The id is stated

- **WHEN** an app states `<EqBundleId>com.acme.cash</EqBundleId>` and is built for the Mac, for iOS and for Android
- **THEN** the three have the id `com.acme.cash`

#### Scenario: The template's app moves to a phone

- **WHEN** the app `dotnet new equantic-native` writes has its `TargetFramework` changed to `net10.0-ios` or to
  `net10.0-android`, and nothing else
- **THEN** it builds, under a default id the build says

#### Scenario: A name one of the systems refuses

- **WHEN** an app that states no id has the assembly's name `Cash_Flow-2`, `2048` or `Acme.New`
- **THEN** its id is `com.equantic.cashflow2`, `com.equantic.app2048` or `com.equantic.acme.appnew`

#### Scenario: Two ids

- **WHEN** a project states `EqBundleId` and a different `ApplicationId`
- **THEN** the restore fails with EQ4014, which names both values

#### Scenario: The app's own AndroidManifest.xml names a package

- **WHEN** an app's own `AndroidManifest.xml` has a `package`
- **THEN** Android's app keeps that package, whatever the project states
