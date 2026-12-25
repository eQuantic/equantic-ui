## ADDED Requirements

### Requirement: On Android the accessors are apart from the Java bindings

An app built for Android with `eQuantic.UI.Sdk.Native` SHALL have the C# its SDK writes, the accessor classes and the vector
and font catalogs, in a folder of the SDK's own under the build's intermediate folder, and never in the one .NET for Android
keeps the app's Java bindings in. What the compiler writes SHALL go to the SDK's folder too when the app sets
`EmitCompilerGeneratedFiles` and names no folder, or names the bindings' or one inside it. When the app names another folder,
what the compiler writes SHALL go there, and the accessor classes with it, as on every platform. The visual editor SHALL read
the SDK's folder beside the bindings'. .NET for Android's cleaning of its own folder SHALL run as it does without the SDK. What
an earlier SDK wrote in that folder SHALL be removed before the bindings are read from it, since .NET for Android empties it only
when something the bindings are made from changed.

#### Scenario: The template's app for Android

- **WHEN** the app `dotnet new equantic-native` makes, which has a `Resources/Strings.resx`, has its `TargetFramework` moved to
  `net10.0-android` and is built from packages: from clean, again with nothing changed, and after a property changed
- **THEN** each build succeeds and leaves the accessor class on disk, and the second writes neither it nor a catalog again

#### Scenario: An app that binds Java

- **WHEN** the same app has a Java class of its own to bind and calls it from C#, and is built twice with
  `EmitCompilerGeneratedFiles` on
- **THEN** both builds succeed, no file is compiled twice, and the binding is where .NET for Android keeps it

#### Scenario: A page of an Android app is previewed

- **WHEN** the visual editor opens a page that names the class of a `.resx`, from the last build of the app for Android
- **THEN** the page compiles in the preview, with what the SDK wrote and with the app's bindings

#### Scenario: A Java class that is gone

- **WHEN** the Java class is then removed, with the C# that called it
- **THEN** the next build succeeds, and its binding is no longer on disk

#### Scenario: An app that binds Java takes this SDK over an earlier one

- **WHEN** the accessor class and the vector catalog an earlier SDK wrote are still beside the bindings, and nothing the bindings
  are made from has changed
- **THEN** the next build succeeds, removes both, and keeps the bindings
