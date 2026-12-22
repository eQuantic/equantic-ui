# release-contract Specification

## Purpose
What a release promises and to which assemblies: the surface class every shipping assembly carries,
the experimental mark on the native track, and the rule that follows the version in
`Directory.Build.props`, the preview's while it carries a prerelease label and the compatibility
promise of a stable line from the day it does not.

## Requirements

### Requirement: Every shipping assembly has a surface class

Every project that ships an assembly SHALL have one surface class: `contract`, what an app compiles
against and the compatibility promise covers, `tool`, an assembly of the SDK's own tools that the
promise does not cover, or `experimental`, an assembly the promise does not cover yet. The class
SHALL be derived from the project's name unless the project sets it: a native project is
experimental, the compiler and the code writers are tools, and every other project is contract. The
class SHALL be written into the assembly as `[assembly: AssemblyMetadata("eQuantic.Surface", class)]`,
so it can be read from what ships. A project that ships its assembly inside a package without
declaring an API, a tool inside an SDK or a source generator, SHALL set its class itself, and every
assembly of this repository inside a package CI packs SHALL say one.

#### Scenario: The classes the tree holds

- **WHEN** the shipping projects are built
- **THEN** every `eQuantic.UI.Native.*` assembly says `experimental`, `eQuantic.UI.Compiler` and
  `eQuantic.UI.Codegen` say `tool`, and every other one says `contract`

#### Scenario: A new project

- **WHEN** a project that ships an assembly is added and sets no class
- **THEN** it is contract, which is the class the promise covers

#### Scenario: A tool inside a package

- **WHEN** CI packs the packages, among them the SDKs that carry eqc, eqicon and the MSBuild tasks,
  and the generators under analyzers/
- **THEN** every assembly of this repository they hold says its class, and one that says none fails
  the packaging job, naming the package and the path

### Requirement: The native track is marked experimental

An experimental assembly SHALL carry `[assembly: Experimental("EQX0001")]` with a URL to the wiki
section that says what experimental means in 1.0. An app built with `eQuantic.UI.Sdk.Native` SHALL
NOT see EQX0001, and its publish SHALL say once that the native track is experimental in 1.0. Any other
project that uses a type of an experimental assembly SHALL fail with EQX0001 until it suppresses it
in its own project file, inside this repository too.
An experimental assembly that uses another one SHALL NOT see it.

#### Scenario: A Photon app

- **WHEN** an app made by `dotnet new equantic-native` is built and published
- **THEN** it builds with no EQX0001, and its publish says the native track is experimental in 1.0,
  where a web app's says nothing of it

#### Scenario: A project that uses the native track without its SDK

- **WHEN** a project built with `Microsoft.NET.Sdk` calls a type of `eQuantic.UI.Native.Engine`
- **THEN** the build fails with EQX0001, which names the type and links the wiki section

### Requirement: A stable version removes no member of the contract

When the version in `Directory.Build.props` carries no prerelease label and is not a major's first
release, `x.0.0`, where the major's removals ship, a build of a contract project SHALL fail when any of
its `PublicAPI.Unshipped` files, its own `PublicAPI.Unshipped.txt` or a change's
`PublicAPI.Unshipped.<branch>.txt`, holds a `*REMOVED*` line, naming the line, the file and the two ways
on: mark the member obsolete, or move the version to the next major's preview. A tool or an
experimental project, and any project while the version carries a prerelease label, SHALL build.

#### Scenario: A removal at a stable version

- **WHEN** the version is `1.1.0` and a contract project's `PublicAPI.Unshipped.txt` holds a
  `*REMOVED*` line
- **THEN** the build of that project fails, naming the line

#### Scenario: A removal in a change's file at a stable version

- **WHEN** the version is `1.1.0`, the project's own `PublicAPI.Unshipped.txt` holds no removal, and a
  change's `PublicAPI.Unshipped.<branch>.txt` holds a `*REMOVED*` line
- **THEN** the build of that project fails, naming the line and the change's file

#### Scenario: The same removal during a preview

- **WHEN** the version is `2.0.0-preview.1` and the same line is there
- **THEN** the project builds

#### Scenario: A major's first release

- **WHEN** the version is `2.0.0` and the 2.0 preview's `*REMOVED*` lines still wait for the fold
- **THEN** the project builds

#### Scenario: A tool's removal at a stable version

- **WHEN** the version is `1.1.0` and the compiler's `PublicAPI.Unshipped.txt` holds a `*REMOVED*`
  line
- **THEN** the compiler builds

### Requirement: An obsolete member is a promise with a date

While the version carries a prerelease label, no member in the source of a contract project SHALL
be marked `[Obsolete]`, since the preview removes it now. Without one, every `[Obsolete]` there SHALL
carry a `DiagnosticId` that starts with `EQO`, a `UrlFormat` that formats into an absolute https
address linking what to write instead, and a
message that names the major version it leaves in, greater than the current major, each written as a
literal so the guard can read it. A second `Deconstruct` SHALL be refused at any version.

#### Scenario: An obsolete member during the preview

- **WHEN** the version is `0.2.0-preview.63` and a member of `eQuantic.UI.Server`, which no test
  references, is `[Obsolete]`
- **THEN** the guard fails, naming its file and line

#### Scenario: An obsolete member at a stable version

- **WHEN** the version is `1.2.0` and the member carries `DiagnosticId = "EQO0001"`, a `UrlFormat`
  and a message that says it is removed in 2.0
- **THEN** the guard passes

#### Scenario: An obsolete member with no date

- **WHEN** the version is `1.2.0` and the member is `[Obsolete("Use Foo")]`
- **THEN** the guard fails, saying what the attribute lacks

### Requirement: The developer surface keeps its contract lines at a stable version

When the version carries no prerelease label, a line of `developer-surface.baseline.txt` that is not
the native SDK's, the native template's or the `Photon` section's SHALL NOT leave the baseline, and
`EQ_UPDATE_DEVELOPER_SURFACE=1` SHALL refuse to drop it. While the version carries a prerelease label,
the regeneration SHALL write what it finds.

#### Scenario: A property of the web SDK goes at a stable version

- **WHEN** the version is `1.1.0` and an `EQuantic…` property the web SDK reads is removed
- **THEN** `DeveloperSurfaceContractTests` fails, and the regeneration refuses to drop the line

#### Scenario: A property of the native SDK goes at a stable version

- **WHEN** the version is `1.1.0` and a property the native SDK reads is removed
- **THEN** the regeneration drops the line, since the native track is experimental

### Requirement: The contract's public surface is C# 14's

The SDK's own projects SHALL be built with C# 15 on .NET 10, the compiler coming from restore, while no type an app
can see in a contract assembly, public or protected inside a type it sees, SHALL be a union or a closed type, so that
an app built by a .NET 10 SDK's C# 14 meets nothing new. The types C# 15 asks of the runtime SHALL be compiled into
the projects that use them, internal, and no public type SHALL be added for them. The guard SHALL read the built
contract assemblies through the compiler that knows both shapes, every one of them, known by the surface class each
assembly says, and SHALL fail naming each type it finds and each contract project whose assembly it could not read.

#### Scenario: A public union in a contract assembly

- **WHEN** a contract assembly declares `public union Pet(Cat, Dog);`
- **THEN** the guard fails, naming `Pet` and that it is a union

#### Scenario: The same shapes kept inside

- **WHEN** an assembly declares an internal union, an internal closed record and a private union inside a public class
- **THEN** the guard names none of them, and names a protected union inside that class

#### Scenario: A contract assembly the guard cannot read

- **WHEN** the assembly of a project of `src/` that declares a public API is not in its `bin/`
- **THEN** the guard fails, naming it, rather than passing over it

#### Scenario: The SDK's tree

- **WHEN** the solution is built on the .NET 10 SDK of `global.json` after a clean restore
- **THEN** it builds with no warning, its server holds an internal union and an internal closed hierarchy, and every
  contract assembly the guard reads shows neither
