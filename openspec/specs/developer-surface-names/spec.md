# developer-surface-names Specification

## Purpose
How every name an app writes outside C# is spelled (the MSBuild properties and item metadata of the two
SDKs, the configuration sections the SDK binds), so that none carries the company's name, and what a
build or a start does with a name the SDK has retired.

## Requirements

### Requirement: What an app sets in MSBuild is named Eq

Every MSBuild property and every item metadata the two SDKs (`eQuantic.UI.Sdk`, `eQuantic.UI.Sdk.Native`)
read from an app SHALL begin with `Eq`, and SHALL be pinned in `developer-surface.baseline.txt`. No
property, target, item type, item metadata or file name that the repository's SDKs and packages ship to
MSBuild SHALL contain `EQuantic`, the one exception being the table of retired names the SDKs refuse.

#### Scenario: The source maps of a release build

- **WHEN** an app's csproj sets `<EqSourceMaps>external</EqSourceMaps>` and builds `samples/DefaultUIDashboard`'s
  way in Release
- **THEN** the arguments the SDK hands eqc carry `external`, and eqc reads `SourceMapMode.External` from them

#### Scenario: The assets folder of a Photon app

- **WHEN** a Photon app sets `EqAssetsDir` to `Art` and sets no `EqGeneratedAssetsDir`
- **THEN** `EqGeneratedAssetsDir` evaluates to `Art/.generated`

#### Scenario: A font outside the assets folder

- **WHEN** an app adds `<EmbeddedResource Include="Fonts/Face.ttf" EqFont="true" />`
- **THEN** the font joins the app's font catalog, and the baseline lists the metadata as
  `metadata eQuantic.UI.Sdk EmbeddedResource EqFont`

#### Scenario: The company's name comes back

- **WHEN** a change writes `<EQuanticSourceMaps>` into an SDK's `Sdk.props`, or names a target
  `CompileEQuanticUI` in an SDK's `Sdk.targets`
- **THEN** the suite fails, naming the file and the name

### Requirement: The SDK's own names begin with an underscore and are no app's surface

An MSBuild property, target or item metadata that the SDK sets for itself and an app has no reason to
set SHALL begin with `_Eq`, and SHALL NOT appear in `developer-surface.baseline.txt`. The SDK's version
and whether it is built beside its source tree are such names, and the SDK SHALL answer each question
with ONE name.

#### Scenario: The SDK sees its own source tree

- **WHEN** a sample builds beside the SDK's source tree
- **THEN** the SDK sets `_EqSourceTree` to `true` in its props and references the framework's projects,
  no other property answers the same question, and the baseline holds no line for it

#### Scenario: The SDK from a package

- **WHEN** a project imports the SDK's `Sdk.props` and `Sdk.targets` from a package's layout beside its
  nuspec of version 9.9.9
- **THEN** `_EqSourceTree` is empty and `_EqVersion` is 9.9.9, and the baseline holds no line for either

### Requirement: A retired MSBuild name fails the build and names its replacement

When a property an SDK has retired has a value, whether the project's body, `Directory.Build.props`, the
command line (`-p:`) or the environment gave it, or when an `EmbeddedResource` carries the retired
metadata `EQuanticFont`, the build SHALL fail with EQ4011 before a restore collects the packages, in ONE
error that lists every retired name found and the name to write instead (or, for a name that is now the
SDK's own, that it is to be removed). The SDK SHALL NOT read the retired name's value for anything else.

#### Scenario: A csproj from before the rename

- **WHEN** an app's csproj sets `<EQuanticSourceMaps>external</EQuanticSourceMaps>`
- **THEN** its restore and its build fail with EQ4011 naming `EQuanticSourceMaps` and `EqSourceMaps`, and
  no source map mode is taken from it

#### Scenario: A secret in the environment

- **WHEN** a CI job builds a Photon app with the environment variable `EQuanticNotaryPassword` set
- **THEN** the build fails with EQ4011 naming `EqNotaryPassword`, instead of publishing an app that was
  never notarized

#### Scenario: Every retired name at once

- **WHEN** a project sets every retired property of its SDK
- **THEN** the build reports one EQ4011 that lists each of them with its replacement

#### Scenario: A project that is up to date

- **WHEN** a project sets only `Eq…` names
- **THEN** it builds with no EQ4011

#### Scenario: The source tree's own switch

- **WHEN** a project sets `IsEQuanticDevMode`
- **THEN** the build fails with EQ4011 saying the switch is the SDK's own and is to be removed

#### Scenario: A version stated by property

- **WHEN** a project sets `EQuanticUIVersion`
- **THEN** the build fails with EQ4011 saying the SDK no longer reads it, that every `eQuantic.UI` package
  takes the SDK's version, and that a project outside the SDK that reads it needs a property of its own name

#### Scenario: A reference that still reads the old property

- **WHEN** a project sets nothing and references `<PackageReference Include="eQuantic.UI.Lucide" Version="$(EQuanticUIVersion)" />`
- **THEN** the empty version is the SDK's to fill, and the package restores at the SDK's version

### Requirement: The SDK's configuration lives under one root, Eq

Every configuration section the SDK binds SHALL be a child of the root `Eq`: `Eq:ServerActions`,
`Eq:FrameHost`, `Eq:ServerEvents`, `Eq:Uploads`, `Eq:ContentSecurityPolicy`, `Eq:UI`, `Eq:ThemeCookie`, `Eq:Gtm`,
`Eq:Images` and `Eq:Photon`, and every section a later change binds SHALL be one too. A key is matched as the
configuration system matches every key, without regard to case.

#### Scenario: A limit from the environment

- **WHEN** a web app's environment holds `Eq__ServerActions__MaxRequestBodySize=42`
- **THEN** the Server Action endpoint's options read a `MaxRequestBodySize` of 42

#### Scenario: A Photon setting from the command line

- **WHEN** a Photon app starts with `--Eq:Photon:MaxFrames 120`
- **THEN** it presents 120 frames and exits

### Requirement: A retired configuration root fails the start and names the new key

When the configuration an app starts with has a section the SDK bound under `EQuantic` (`ServerActions`,
`FrameHost`, `ServerEvents`, `Uploads` or `ContentSecurityPolicy`), a web app's start SHALL fail with an options
validation error that names each `EQuantic:<section>` found and its `Eq:<section>`; when it has a key of
`PhotonOptions` under `Photon`, a Photon app's `Build()` SHALL fail naming each `Photon:<key>` and its
`Eq:Photon:<key>`. A key of the app's own under either root, one the SDK never bound, SHALL NOT be refused or
moved. The SDK SHALL NOT read the retired root's values.

#### Scenario: An app's own section under the old root

- **WHEN** a web app's configuration holds `EQuantic:Billing:ApiKey`, or a Photon app's holds `Photon:AppId`
- **THEN** the app starts, and its own reader still finds the key where it wrote it

#### Scenario: An appsettings from before the rename

- **WHEN** a web app's `appsettings.json` holds `"EQuantic": { "ServerActions": { "AllowedOrigins": [ "https://a.example" ] } }`
- **THEN** the host's start fails with `OptionsValidationException` naming `EQuantic:ServerActions` and
  `Eq:ServerActions`

#### Scenario: The environment's form

- **WHEN** a web app's environment holds `EQuantic__Uploads__MaxUnfinished`
- **THEN** the start fails naming `EQuantic:Uploads` and `Eq:Uploads`

#### Scenario: An instrument that still passes the old argument

- **WHEN** a Photon app is started with `--Photon:MaxFrames 120`
- **THEN** `Build()` fails naming `Eq:Photon:MaxFrames`, instead of opening a window that never closes

#### Scenario: Only the new root

- **WHEN** the configuration holds `Eq:ServerActions` and nothing under `EQuantic`
- **THEN** the app starts

### Requirement: The retired names are refused until the next major

The refusal of the retired MSBuild names and configuration roots SHALL stay in every release of the 0.x
previews and of 1.x, and SHALL be gone in the first preview of 2.0: at a version whose major is 2 or more
the suite SHALL fail while the table of retired names is still in an SDK.

#### Scenario: The version reaches the next major

- **WHEN** `Directory.Build.props` carries `2.0.0-preview.1` and `EqRetiredNames.targets` is still in the SDKs
- **THEN** the suite fails, asking for the table's removal and its line in the release notes

#### Scenario: A minor of 1.x

- **WHEN** the version is `1.3.0`
- **THEN** the refusal is still in both SDKs and in the start, and the suite is green
