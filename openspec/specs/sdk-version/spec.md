# sdk-version Specification

## Purpose
Where an app states the SDK's version, and what a second statement of it in the project does.

## Requirements

### Requirement: An app states the SDK's version once

Each SDK SHALL read its own version from its package and pin every eQuantic.UI package it references
to it. An app SHALL state that version only once, in `global.json`, and SHALL write no version on an
`eQuantic.UI` package reference: an opt-in package referenced by its id alone (`<PackageReference
Include="eQuantic.UI.Lucide" />`) SHALL be restored at the SDK's version, with or without Central
Package Management, and whatever file of the project declares the reference. A version of an
`eQuantic.UI` package other than the SDK's, written as the reference's `Version`, its `VersionOverride`
or a central `PackageVersion`, SHALL fail with EQ4010 before a restore collects the packages, naming the
package, that version and the SDK's; the same version as the SDK's SHALL be accepted. Beside the source
tree, where the SDK has no package, nothing SHALL be filled in or compared, and a versionless
`eQuantic.UI` `PackageReference` SHALL fail with EQ4012, naming the project reference to write instead.

#### Scenario: A project that sets nothing

- **WHEN** a project builds with an SDK package of version 9.9.9-preview.1 and writes no version anywhere
- **THEN** the packages the SDK references itself restore at 9.9.9-preview.1

#### Scenario: An opt-in package with no version

- **WHEN** an app built with an SDK package of version 9.9.9-preview.1 references
  `<PackageReference Include="eQuantic.UI.Lucide" />`
- **THEN** its restore resolves eQuantic.UI.Lucide 9.9.9-preview.1, and so does a restore with
  `RestoreUseStaticGraphEvaluation=true`

#### Scenario: An id written in another case

- **WHEN** the reference is written `equantic.ui.lucide`
- **THEN** it resolves at 9.9.9-preview.1 too

#### Scenario: A second version in the project

- **WHEN** the reference is `<PackageReference Include="eQuantic.UI.Lucide" Version="9.9.8-preview.4" />`,
  in the project's body or in `Directory.Build.props`
- **THEN** collecting its packages fails with EQ4010, naming eQuantic.UI.Lucide, 9.9.8-preview.4 and the
  SDK's 9.9.9-preview.1, and a restore fails with that error alone

#### Scenario: The same version stated twice

- **WHEN** the reference carries `Version="9.9.9-preview.1"`
- **THEN** it restores at 9.9.9-preview.1, with no EQ4010

#### Scenario: Central Package Management

- **WHEN** the app's `Directory.Packages.props` sets `ManagePackageVersionsCentrally` and lists no
  `PackageVersion` for eQuantic.UI.Lucide
- **THEN** the reference resolves at 9.9.9-preview.1, with no NU1010 and no NU1008

#### Scenario: Another version kept centrally

- **WHEN** that `Directory.Packages.props` lists `<PackageVersion Include="eQuantic.UI.Lucide" Version="9.9.8-preview.4" />`,
  or the reference carries `VersionOverride="9.9.8-preview.4"`
- **THEN** collecting its packages fails with EQ4010, naming the package and both versions

#### Scenario: An exact range equal to the SDK's version

- **WHEN** the reference carries `Version="[9.9.9-preview.1]"`
- **THEN** it is the SDK's version, restores at 9.9.9-preview.1 with no EQ4010, and `[9.9.8-preview.4]` fails with EQ4010

#### Scenario: An id the SDK already brings, written again

- **WHEN** the project writes `<PackageReference Include="eQuantic.UI.Server" PrivateAssets="all" Aliases="EqSrv" />`
- **THEN** its reference stays as the project wrote it, with the SDK's version and the `GeneratePathProperty` the SDK's
  own reference carried, so `$(PkgeQuantic_UI_Server)` is set and the `PrivateAssets` and `Aliases` reach the
  restore, and no NETSDK1023 is raised

#### Scenario: The same SDK id written twice

- **WHEN** the project writes `<PackageReference Include="eQuantic.UI.Components" />` in `Directory.Build.props` and
  `<PackageReference Include="eQuantic.UI.Components" PrivateAssets="all" />` in the csproj
- **THEN** the copies are made one reference, the one that carries metadata, so the package is in the restore and in
  `project.assets.json` with `PrivateAssets=all`, and no NETSDK1023 is raised

#### Scenario: The same SDK id written twice with different metadata

- **WHEN** one copy writes `PrivateAssets="all"` and another `PrivateAssets="none"`
- **THEN** collecting its packages fails with EQ4013, naming the id and what each copy writes, and neither is picked in
  silence; the same value on both copies is one reference with no error

#### Scenario: An unrelated reference is none of the SDK's metadata

- **WHEN** an app references `Third.Party.Icons` and writes `eQuantic.UI.Components` again with `PrivateAssets="all"`
- **THEN** `Third.Party.Icons` carries no `PrivateAssets`, no `GeneratePathProperty` and no `IsImplicitlyDefined`, a library
  packed on the SDK lists `Third.Party.Icons` and every `eQuantic.UI` package but Components in its dependencies, and a
  project that references the app sees the third-party package's types

#### Scenario: A central version of an id the SDK brings

- **WHEN** a `Directory.Packages.props` shared with a plain class library lists
  `<PackageVersion Include="eQuantic.UI.Components" Version="9.9.9-preview.1" />` and the SDK app references the same package
- **THEN** both projects restore and build, with no NU1009, since the SDK drops a central version of an id it
  brings once it is the SDK's own; the same item at another version fails with EQ4010

#### Scenario: A central version of an id the project never references

- **WHEN** that file lists a `PackageVersion` for an `eQuantic.UI` id the project does not reference
- **THEN** it is none of the SDK's business, at whatever version

#### Scenario: The source tree

- **WHEN** a project built beside the SDK's source tree writes `<PackageReference Include="eQuantic.UI.Lucide" />`
- **THEN** it fails with EQ4012, saying that beside the source tree an opt-in package is referenced as
  its project
