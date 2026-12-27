## Prior art

The question is about none of Flutter's three trees: it is about the build's and the host's
configuration, the names an app writes outside its code.

**Flutter** has no MSBuild, and so no answer for the properties. Its build configuration is one
document, `pubspec.yaml`, and everything the tool reads from it lives under ONE root key, `flutter:`
(`assets`, `fonts`, `uses-material-design`, …), read by `FlutterManifest` in
`packages/flutter_tools/lib/src/flutter_manifest.dart`. Two things in that file decide this design.
The root is the product's name, never Google's. And an unknown key under it is an ERROR, not a warning:
`_validateFlutter` ends its `switch` with `errors.add('Unexpected child "$yamlKey" found under
"flutter".')`, and the build stops. A name Flutter does not know is refused, so a renamed key cannot be
silently ignored. Its per-build values are `--dart-define`s whose own keys carry the product's prefix
(`FLUTTER_WEB_…`).

**Blazor** (dotnet/sdk, `src/BlazorWasmSdk/Targets/Microsoft.NET.Sdk.BlazorWebAssembly.6_0.targets`,
read for this design): every property an app may set carries the product's prefix and never the
company's (`BlazorCacheBootResources`, `BlazorFingerprintBlazorJs`, `BlazorWebAssemblyJSPath`), and
every name the SDK keeps for itself starts with an underscore (`_BlazorJSFile`,
`_BlazorWebAssemblySdkTasksAssembly`). ASP.NET Core's configuration sections are named after the
product too, at the root: `Kestrel` and `Logging` (`src/DefaultBuilder/src/WebHost.cs` binds
`GetSection("Kestrel")` and `GetSection("Logging")`). The .NET configuration binder ignores a key no
property matches unless `BinderOptions.ErrorOnUnknownConfiguration` is set, and a section that is
absent binds as defaults: renaming a section in .NET is a silent change unless someone checks.

**.NET MAUI** prefixes with the product and marks the internal with an underscore
(`_MauiUsingDefaultRuntimeIdentifier`, in `src/Workload/Microsoft.Maui.Sdk/Sdk/Microsoft.Maui.Sdk.Before.targets`,
as the review found). Its app template (`src/Templates/src/templates/maui-mobile/MauiApp.1.csproj`)
writes `<UseMaui>true</UseMaui>`, `<ApplicationId>`, and
`<PackageReference Include="Microsoft.Maui.Controls" Version="$(MauiVersion)" />`: the product's
version is a public property every app has to read and repeat. The **.NET SDK itself** answered the
same need better, and that answer is the one taken here (D2): `Microsoft.NET.Sdk.DefaultItems.Shared.targets`
(dotnet/sdk, `src/Tasks/Microsoft.NET.Build.Tasks/targets/`) has a target, `ApplyImplicitVersions`,
`BeforeTargets="_CheckForInvalidConfigurationAndPlatform;CollectPackageReferences;ProcessFrameworkReferences"`,
that gives a `PackageReference` the SDK knows (`Microsoft.AspNetCore.App`, `Microsoft.NETCore.App`) the
version the SDK carries, from `ImplicitPackageReferenceVersion` items, and reports NETSDK1071 when the
project wrote a version of its own (unless `AllowExplicitVersion`). The app writes the id; the SDK
supplies what it knows. **Aspire** (`microsoft/aspire`,
`src/Components/Aspire.Npgsql/AspirePostgreSqlNpgsqlExtensions.cs`) puts every component's settings
under one product root, `DefaultConfigSectionName = "Aspire:Npgsql"`: the shape chosen here.

What this design does differently: .NET's own products rename by leaving the old name unread, which
is the silent failure. This design takes Flutter's stance instead (a name the SDK does not know at its
root, and a name it retired, fails), with .NET's mechanisms: an MSBuild `Error` before restore and
the Options pattern's `ValidateOnStart`.

## Context

See `proposal.md`, Why. What the tree holds today, measured on `origin/main` at `050774e82`:

- `developer-surface.baseline.txt` pins 36 `msbuild` lines (15 of the web SDK, 21 of the native), which
  are 26 distinct names: 24 start with `EQuantic`, plus `EnableEQuanticUICompilation`, `IsEQuanticDevMode`
  and `EqcCliPath`. It pins six `config` lines: five under `EQuantic:` and `Photon`.
- Beyond the pinned surface the SDKs and the repository's MSBuild files hold 24 private `_EQuantic…`
  names, 39 targets with `EQuantic` in their name (26 without an underscore, 13 with), the item metadata
  `EQuanticFont` that an app may put on an `EmbeddedResource` (the test site `tests/HydrationSite` does)
  and that the baseline does NOT pin, the file `EQuanticProjectSources.targets`, the icon packs'
  `EQuanticIconPack.marker` (beside an `EqSourceLibrary.marker` already spelled the new way) and the
  `eQuantic.UI.Testing` package's `EQuanticTestingFindBun`. 160 of the SDKs' private names already use
  `_Eq…` (`_EqBundleId`, `_EqSourceTree`, `_EqPlatform`): the convention exists and is half applied.
- The scanner of `DeveloperSurfaceContractTests` finds properties with two regular expressions over
  `(?:[A-Za-z0-9]*EQuantic|Eqc)`. Widened to `Eq` as they stand, they would also catch `<EqAssembly>` and
  `<EqMarker>`, item metadata of private items in `Sdk.targets`.
- No sample's csproj and no template sets any of these properties; no sample's `appsettings` holds an
  `EQuantic` section. The e2e configuration sets two through the environment, and five scripts and CI
  pass `--Photon:…` or `Photon__…` keys to the Photon apps they drive.
- The wiki names them in 82 files (17 pages, each in its five languages). 45 of its lines write
  `Version="$(EQuanticUIVersion)"` on an opt-in package reference (`PackageArchitecture`, 8 per
  language, and `BuildFlow`, 1 per language), and `BuildFlow` writes `Version="(the SDK's version)"`
  once per language. No template and no sample writes a version on an `eQuantic.UI.*` reference: the
  samples reference the opt-in projects with `ProjectReference`, beside the source tree.
- The SDK's own references carry `Version="$(EQuanticUIVersion)"`; an opt-in reference without a version
  fails restore today with NU1015 (measured, below).
- `AGENTS.md` names none of them (only `CLAUDE.md` does, outside the shared Workflow section).

## Goals / Non-Goals

**Goals:**

- Every name an app writes outside C# is `Eq…` or under `Eq:`; every name the SDK keeps for itself is
  `_Eq…`; no MSBuild name the repository ships carries `EQuantic`; a test holds each of the three.
- A name retired by this change fails, loudly and by name, wherever an app can still write it.

**Non-Goals:**

- The `UI` of type and member names (`AddUI` → `AddUi`): that is #2384, after this.
- Binding more options from configuration (`UIOptions`, `GtmOptions`, `ImageOptimizationOptions`):
  that is #2367, which takes this change's root.
- Package ids, assembly names, namespaces (`eQuantic.UI.*`), the templates' placeholder namespaces
  (`EQuanticApp`, `EQuanticNativeApp`, which `dotnet new` replaces with the app's own name) and eqc's
  `EQ` diagnostic ids: none is a name an app writes in a csproj or an `appsettings`.
- .NET's own names for the native settings (`ApplicationId`, `CodesignKey`): decided against by Edgar.
  The native settings are `EqBundleId` and `EqSigningIdentity`, named like every other `Eq…` setting.

## Decisions

### D1. The rule, and the full list

A property, item metadata or configuration key an app writes begins with `Eq`; a name the SDK keeps
for itself begins with `_Eq`; a target keeps the visibility it has and only its prefix changes. The
mechanical rule is `EQuantic` → `Eq`, with four names worded rather than transliterated.

| Old name | New name | SDK | On the surface |
|---|---|---|---|
| `EQuanticAppIconSource` | `EqAppIconSource` | web, native | yes |
| `EQuanticAssetsDir` | `EqAssetsDir` | web, native | yes |
| `EQuanticFontsFile` | `EqFontsFile` | web, native | yes |
| `EQuanticFontsNamespace` | `EqFontsNamespace` | web, native | yes |
| `EQuanticGenerateFactorySurface` | `EqGenerateFactorySurface` | web | yes |
| `EQuanticImplicitComponentAliases` | `EqImplicitComponentAliases` | web, native | yes |
| `EQuanticImplicitFactoryUsing` | `EqImplicitFactoryUsing` | web, native | yes |
| `EQuanticOutputPath` | `EqOutputPath` | web | yes |
| `EQuanticSourceMaps` | `EqSourceMaps` | web | yes |
| `EQuanticUIVersion` | `_EqVersion` (an app writes no version, D2) | web, native | **leaves** |
| `EQuanticVectorsFile` | `EqVectorsFile` | web, native | yes |
| `EQuanticVectorsNamespace` | `EqVectorsNamespace` | web, native | yes |
| `EnableEQuanticUICompilation` | `EqEnableCompilation` | web | yes |
| `EqcCliPath` | `EqcCliPath` (unchanged: `eqc` is the tool) | web | yes |
| `IsEQuanticDevMode` | `_EqSourceTree`, the switch the targets already had (D7) | web, native | **leaves** |
| `EQuanticBundleId` | `EqBundleId` | native | yes |
| `EQuanticConsole` | `EqConsole` | native | yes |
| `EQuanticGeneratedAssetsDir` | `EqGeneratedAssetsDir` | native | yes |
| `EQuanticHardenedRuntime` | `EqHardenedRuntime` | native | yes |
| `EQuanticMacAppBundle` | `EqMacAppBundle` | native | yes |
| `EQuanticNotaryAppleId` | `EqNotaryAppleId` | native | yes |
| `EQuanticNotaryPassword` | `EqNotaryPassword` | native | yes |
| `EQuanticNotaryProfile` | `EqNotaryProfile` | native | yes |
| `EQuanticNotaryTeamId` | `EqNotaryTeamId` | native | yes |
| `EQuanticPackageFormat` | `EqPackageFormat` | native | yes |
| `EQuanticSigningIdentity` | `EqSigningIdentity` | native | yes |
| metadata `EQuanticFont` on `EmbeddedResource` | `EqFont` | web, native | **joins** (a new `metadata` line) |
| metadata `EqAppIcon` on `AndroidResource` (the SDK's own) | `_EqAppIcon` | native | no |
| `config EQuantic:ContentSecurityPolicy` | `Eq:ContentSecurityPolicy` | server | yes |
| `config EQuantic:FrameHost` | `Eq:FrameHost` | server | yes |
| `config EQuantic:ServerActions` | `Eq:ServerActions` | server | yes |
| `config EQuantic:ServerEvents` | `Eq:ServerEvents` | server | yes |
| `config EQuantic:Uploads` | `Eq:Uploads` | server | yes |
| `config Photon` | `Eq:Photon` | native hosting | yes (native track) |

Targets: `CompileEQuanticUI` → `EqCompile`, `CopyEQuanticRuntime` → `EqCopyRuntime`,
`ClearEQuanticCache` (the repository's own) → `EqClearCache`, and every other `EQuantic…` target →
`Eq…` (`EQuanticVectors` → `EqVectors`, `EQuanticRequireOneVersion` → `EqRequireOneVersion`,
`EQuanticTestingFindBun` → `EqTestingFindBun`, …), every `_EQuantic…` target or property → `_Eq…`.
Files: `EQuanticProjectSources.targets` → `EqProjectSources.targets`, `EQuanticIconPack.marker` →
`EqIconPack.marker`. Measured: none of the 76 mapped names collides with a name the files already
hold, except `EqAppIcon`, which exists as METADATA while the mapped one is a TARGET (separate
namespaces in MSBuild, and the metadata becomes `_EqAppIcon` anyway).

Why `EqEnableCompilation`: the product prefix first, then .NET's verb, as Blazor writes
`BlazorEnableCompression`; it is the switch an app turns off (`generated-files`' scenario). Why not
`_Eq` for the targets an app could order against (`EqCompile`, `EqVectors`): visibility is not this
change's to decide, and a target without the underscore is one an app may hook today.

### D2. The SDK versions an opt-in package itself; `EQuanticUIVersion` becomes `_EqVersion`

Settled by Edgar: an app references an opt-in package by its id alone,
`<PackageReference Include="eQuantic.UI.Lucide" />`, and the SDK gives it its own version, as it
already gives its own references. The SDK knows the version (it reads it from its package, #1788); the
product principle says the app does not state what the SDK can derive. The property is then nobody's
but the SDK's: `_EqVersion`, off the surface. An app that still writes
`Version="$(EQuanticUIVersion)"` hands the target an empty version, which it fills: that reference keeps
working, and the Upgrading entry tells the app to drop the attribute. An app that SETS
`EQuanticUIVersion` meets EQ4011 (D4), whose row says the SDK no longer reads it, that every `eQuantic.UI` package takes the SDK's version, and that a project outside the SDK that reads it needs a property of its own name (two real solutions set it in `Directory.Build.props` and read it from projects the SDK is not imported into).

**The mechanism, measured.** On the pinned SDK (.NET SDK 10.0.301), with a local feed holding
`eQuantic.UI.Fake` 1.0.0 and 2.0.0, a stand-in SDK at 2.0.0 imported after the project body, and
restore read back from `obj/project.assets.json`, each case run with `RestoreUseStaticGraphEvaluation`
off and on (the answers were the same in both modes):

| Way | Versionless reference | Explicit `1.0.0` | Central Package Management | Verdict |
|---|---|---|---|---|
| nothing | NU1015, no restore | 1.0.0 | NU1010 | today's failure |
| `Update` in `Sdk.props` (before the body) | NU1015: the `Include` comes later, so the `Update` matched nothing | — | — | the plausible wrong fix |
| `Update="@(PackageReference)"` with an item `Condition` on `%(Version)` | MSB4191, metadata not allowed in that condition | — | — | does not evaluate |
| `Update="@(PackageReference)"` with a metadata-level `<Version Condition="'%(Version)' == '' And …">` in `Sdk.targets` | 2.0.0 | kept 1.0.0 (could be refused) | sets `Version` on the reference (NU1008, as the glob shows) | works, but only outside CPM |
| `Update="eQuantic.UI.*" Version="…"` in `Sdk.targets` (the glob matches item ids, a lower-case id too) | 2.0.0 | **silently rewritten to 2.0.0** | NU1008 | rejected: an instrument that rewrites |
| a target before `CollectPackageReferences` (and `CollectCentralPackageVersions`) that sets `Version`, or adds a `PackageVersion` under CPM | 2.0.0 | refused with EQ4010 | 2.0.0 through an added `PackageVersion`; an app's own `PackageVersion` 1.0.0 or `VersionOverride="1.0.0"` refused with EQ4010 | **chosen** |

The chosen way is .NET's own (`ApplyImplicitVersions`, Prior art): a target, hooked before
`CollectPackageReferences`, which is the target restore runs to read the references in both its
modes (measured: the static-graph restore honoured it too) and the one an IDE's nomination runs (not
measured: Visual Studio and Rider were not driven). Being a target, it sees every reference whatever
file declared it (`Directory.Build.targets` included), which an evaluation-time `Update` placed in
`Sdk.targets` does not. Each SDK's `Sdk.targets` holds it, `_EqApplyImplicitVersions`:

- the `eQuantic.UI.*` references (case-insensitive, as NuGet ids are) without a version get
  `Version="$(_EqVersion)"`; under CPM (`ManagePackageVersionsCentrally`), where a `Version` on the
  reference is NU1008, the target adds a `PackageVersion` instead, for each id the app did not list;
- **the developer's explicit version never wins and is not silently replaced: it is refused when it
  differs.** A `Version`, a `VersionOverride` or a central `PackageVersion` of an `eQuantic.UI.*` id that
  is not the SDK's fails with EQ4010, naming the package, its version and the SDK's. One version per
  app is EQ4010's whole point today (packages of one version under an SDK of another "built and then
  failed in odd ways"), so the diagnostic keeps its id and its idea, and moves from the retired property
  to the references. A version EQUAL to the SDK's is accepted: it is redundant, not wrong, and refusing
  it would fail an app for writing the truth. .NET warns (NETSDK1071) where this fails because .NET lets
  an app pin a newer patch; nothing here may differ from the SDK;
- the SDK's own references (`Primitives`, `Components`, the bun packages, …) keep their explicit
  `Version="$(_EqVersion)"`, equal by construction, so the check passes over them unchanged.

**Beside the source tree** (`_EqSourceTree`, D7) there is no package and no version: `_EqVersion` falls
back to `*` (web) or `*-*` (native) today, and filling an opt-in reference with that would restore the
latest package from a feed under projects of the tree, mixing versions silently. So the target does not
fill there: a versionless `eQuantic.UI.*` `PackageReference` beside the source tree fails with EQ4012,
saying that beside the tree an opt-in package is referenced as its project (`ProjectReference`), as the
samples already do. Swapping it for the project automatically is not done: the folder of a pack does not
always carry its id (`eQuantic.UI.FontAwesome6.Solid` builds `eQuantic.UI.FontAwesome6Solid.csproj`).

Measured with the stand-in (`m3` in the session's scratchpad), every row reproduced by task 4.4's tests:
versionless → 2.0.0; lower-case id → 2.0.0; `Version="2.0.0"` → 2.0.0; `Version="1.0.0"` → EQ4010;
CPM with `Directory.Packages.props` and no `PackageVersion` → 2.0.0; CPM with the app's
`PackageVersion` 1.0.0 → EQ4010; `VersionOverride="1.0.0"` → EQ4010. CPM switched on in the project body
instead of `Directory.Packages.props` gave NU1015 even for the app's own `PackageVersion`, so the test
writes CPM the way NuGet documents it.

### D3. One root, `Eq`

`Eq` is the SDK's short identity everywhere else (`eqc`, `eqicon`, `$eq`, the `EQ` diagnostics), it is
the prefix of every property after this change, and a product root is what Aspire (`Aspire:Npgsql`) and
Flutter (`flutter:`) do. The alternatives: `EQuantic` (the company, which §8 forbids), `eQuanticUI` or
`Ui` (the product's long name, which #2384 is about to spell `Ui` in types while namespaces keep `UI`:
a root that has to follow that decision is a root that moves twice). `Photon` moves under it as
`Eq:Photon`, because "one root" is the rule and Photon is part of the SDK; the cost is a longer command
line (`--Eq:Photon:MaxFrames 120`). Measured with `Microsoft.Extensions.Configuration` 10.0.0 (`dotnet fsi`):
a JSON root written `"eq"` answers `Eq:Uploads:MaxBytes` and `EQ:UPLOADS:MAXBYTES` alike (keys are
case-insensitive), and `GetSection("Eq")` never sees a child of `EQuantic`. #2367's new sections
(`Eq:Gtm`, `Eq:Images`, `Eq:Hosting`…) are children of the same root.

### D4. A retired name is refused, not read, until the next major

The silent failure is the one the developer surface exists to prevent, and this change would cause it
36 times over. Three answers were weighed:

1. **Nothing**, as .NET's products do: an app's `<EQuanticSigningIdentity>` is ignored and the app ships
   unsigned. Refused: the worst failure there is.
2. **Read the old name as a fallback**: the old shape kept alive, which CLAUDE.md's "NO MEMBER SURVIVES"
   forbids, and two names for one setting is what a reader then has to untangle.
3. **Refuse the old name, by name** (chosen): the SDK reads the old name only to fail, and reads its
   value for nothing else. It is the instrument that fails (§9), and it keeps no shape alive: there is
   no way to get the old behaviour from the old name.

MSBuild: each SDK imports, first in `Sdk.targets`, a file of its own, `EqRetiredNames.targets`, that is
a table: one `_EqRetiredName` item per retired name, `Value="$(<old>)"`, `Now="<new>"`. A target
`_EqRefuseRetiredNames`, hooked where EQ4010 is (`BeforeTargets="CollectPackageReferences;PrepareForBuild"`,
so it fails a restore too), gathers the items whose `Value` is not empty and fails once with EQ4011
listing every pair; a second condition refuses an `EmbeddedResource` carrying `EQuanticFont`. The table
is a file of its own for two reasons: it is the ONE place the old names may appear (the guard of D5
exempts it by name), and `DeveloperSurfaceContractTests` scans only `Sdk.props`/`Sdk.targets`, so the
old names never re-enter the baseline as surface.

Measured on the pinned SDK (.NET SDK 10.0.301, `dotnet msbuild`, a two-file project in the session's
scratchpad, reproduced in task 3.2):

- an item's metadata `Value="$(EQuanticSourceMaps)"` declared in an import that comes BEFORE the project
  body still holds the body's value, because MSBuild evaluates every property before any item: the
  table sees the body, `Directory.Build.props` and `Directory.Build.targets` alike;
- an environment variable `EQuanticSigningIdentity` and a global `-p:IsEQuanticDevMode=true` both reach
  `$(…)` and are refused;
- one `Error` over the filtered items prints one line, `EQuanticSourceMaps is now EqSourceMaps;
  IsEQuanticDevMode is now (the SDK's own; remove it)`, and exits 1; a project with only new names
  builds;
- the most plausible wrong placement, a property condition in `Sdk.props`, is evaluated before the body
  and saw nothing (`''`) for a value the body set.

Configuration: the web side registers, in `AddUI`, an internal options type validated against
`IConfiguration` with `ValidateOnStart()`, the mechanism the five sections already use, so a retired
root fails exactly as a malformed origin does today: `OptionsValidationException` at `StartAsync`,
naming `EQuantic:<child>` → `Eq:<child>`, for the five sections the SDK bound only (an app may keep sections of
its own under the company's name, and `Photon` is a product name that is not ours: a refusal of every child would
fail an app for a key the SDK never read, and send it to move its own key out of the place its own reader looks). Measured (`dotnet fsi`): `GetSection("EQuantic").Exists()` is
true for a JSON root and for an environment variable `EQuantic__FrameHost__AllowedOrigins__0`, and its
children list both. The Photon side checks in `PhotonApplicationBuilder.Build()`, where the
configuration is complete and before any window opens: there a key of `PhotonOptions` under `Photon` that is ignored is not
only a lost setting but an instrument that hangs (`--Photon:MaxFrames` is how CI asks an app to exit).

How long: through 0.x and 1.x, and gone in 2.0's first preview, which is when CLAUDE.md's own rule
lets anything leave. The version decides it, not memory (#323): a test fails at a major of 2 or more
while the table or the start check is still there.

Not chosen: a warning (an instrument that warns), and refusing every unknown key under `Eq` with
`ErrorOnUnknownConfiguration`, which would also catch a misspelled key (Flutter's full stance) but
changes how every section binds; it belongs with #2367's binding rule.

### D5. The guards

- `DeveloperSurfaceContractTests` reads the SDK files as XML instead of two regular expressions: a
  property is a `PropertyGroup` child or a `$(…)` reference, the developer's when it starts with `Eq`
  and not `_`; and a fourth kind of line, `metadata <sdk> <ItemType> <Name>`, records the metadata an
  SDK reads from an app's items (`EqFont`). Regenerated with `EQ_UPDATE_DEVELOPER_SURFACE=1`.
  `DeveloperSurfaceRule` treats `config Eq:Photon` (and its children) as the native track's.
- `NoMsBuildNameCarriesTheCompanysNameTests` (new) refuses `EQuantic` in any MSBuild name and shipped
  MSBuild file name under `src/` and in the root `Directory.Build.*`, `EqRetiredNames.targets` exempt.
  This is the "test that fails on the old shape" the issue's Done-when asks for.
- `RetiredNamesAreRefusedTests` (new) and `ARetiredConfigurationRootFailsTheStartTests` (new) prove D4.
- `AnOptInPackageTakesTheSdksVersionTests` replaces `OneSdkVersionTests` and proves D2 through a real
  restore of a consumer of the packed SDK with an opt-in pack and no `Version`, in both restore modes,
  with the explicit-version, CPM and source-tree cases, and the two wrong fixes of D2's table as the
  cases that must fail. `TheSourceTreeIsOneSwitchTests` proves D7.
- `ARenamedSettingTakesEffectTests` (new) is the end-to-end proof, the narrowest that runs the real path:
  the real `samples/DefaultUIDashboard`, restored and evaluated by the real source-tree SDK, runs the
  shipped `_EqCompilerArguments` target with `-p:EqSourceMaps=external` in Release, and eqc's own
  argument reader reads `External` from the response file the target wrote (`None` without it). It runs
  no bun and no transpile: the property's whole path from the csproj to eqc's options is MSBuild's
  and eqc's reader, both real. A full `dotnet build` of the sample proves the same plus a transpile
  that does not depend on the name; CI's sample jobs do that build anyway, with the defaults. The
  target is one the server's hot reload already runs on a real app by itself (`RunningCompiler`,
  `-t:_EQuanticCompilerArguments -getProperty:EqcCliPath`), so it stands alone; it resolves the
  sample's references, which the suites find built because they run after the solution's build
  (not measured here: if a cold `obj/` makes it build the references, the test pays that once).
- Tests that spell the old names today and follow them: Web.Tests `EveryProgramTheSdksStartTests`,
  `ResourceAccessorsTests`, `OneSdkVersionTests`, `StaleGeneratedFilesArePrunedTests`,
  `VectorCatalogOnBothSdksTests`, `NoInitialTargetStartsAProgramTests`, `IconPackGeometryTests`,
  `TheCompilerIsHandedAFileTests`, `EqcOutputIsBuildOutputTests`, `ASourceLibraryIsHandedToEqcTests`,
  `ASourceLibraryPackTests` (a comment), `DeveloperSurfaceContractTests`; Native.Engine.Tests
  `EntitlementsManifestTests`, `VectorCatalogSdkTests`, `IosManifestTargetsTests`,
  `FontCatalogSdkTests`, `NativeSdkEvaluationTests`, `HostingTests`; Server.Tests `FontServingTests`,
  `ContentSecurityPolicyTests`, `FrameHostTests`, `ServerEventsTests`; the fixture
  `tests/HydrationSite/HydrationSite.csproj`; the e2e `playwright.config.ts`.

### D6. One pull request, six groups

The SDKs compare their own targets with each other (`VectorCatalogOnBothSdksTests`), so the two are
renamed in one commit; the scanner learns both spellings one commit before, and drops the old one in
the rename's commit; the refusal follows the rename (it refuses names that must already be gone); the
opt-in versioning follows the refusal, because the retired `EQuanticUIVersion` row and the new EQ4010
are two halves of one change of meaning; the configuration root is last and alone, because it moves
C#, the public API and the instruments.
`tasks.md` is that order. One pull request holds it: the rename is a table applied by a script, and
splitting the MSBuild half from the configuration half would publish two migration entries for one
idea.

### D7. `IsEQuanticDevMode` and `_EqSourceTree` are one switch

Both mean "this SDK file is the one in the repository's `src/`": `IsEQuanticDevMode` (in `Sdk.props`)
probes `$(MSBuildThisFileDirectory)../../eQuantic.UI.Primitives/eQuantic.UI.Primitives.csproj`, and
`_EqSourceTree` (in `Sdk.targets`) probes `../../eQuantic.Build/eQuantic.Build.csproj` (web) or
`../../eQuantic.UI.Native.Build/eQuantic.UI.Native.Build.csproj` (native), from the same directory.
Measured: on `samples/DefaultUIDashboard` and `samples/PhotonDesktop` both are `true`; with each SDK's
`Sdk` folder copied into a package's layout (`…/equantic.ui.sdk/9.9.9/Sdk/` beside a nuspec) and a
project importing it, both are empty and the version reads 9.9.9. Same question, same answers, two
names. So they become one: `_EqSourceTree`, defined once in each SDK's `Sdk.props` (where the
references are chosen, the earliest reader) on the `Primitives` probe, and the second definition in
`Sdk.targets` goes. No `_EqDevMode` is introduced; `IsEQuanticDevMode` is in the retired table, whose row
says the switch is the SDK's own and is to be removed.

## Risks / Trade-offs

- [A guard whose literal is the old prefix passes vacuously after the rename:
  `NativeSdkEvaluationTests` asserts `CollectAppManifestsDependsOn` does `NotContain("EQuantic")`] →
  task 2.7 rewrites it to name the targets it keeps off that door; the review of the diff greps every
  `"EQuantic"` literal left in `tests/`.
- [An instrument still passes `--Photon:MaxFrames` and the app never exits] → the start check fails
  `Build()` on it, so the instrument fails at once instead of waiting for its timeout; task 5.3 lists
  every one.
- [A secret in a CI environment (`EQuanticNotaryPassword`) is ignored and an app ships un-notarized] →
  EQ4011 refuses environment values too (measured).
- [A broad regular-expression rename touches a package id] → package ids are `eQuantic.` with a
  lower-case `e`, and the mapping is applied name by name from the table, never `s/EQuantic/Eq/g` over
  the tree.
- [The wiki is 82 files and the guards read a branch of it] → one wiki branch named like the pull
  request's, checked by `EQ_WIKI_DIR`, merged after the pull request.
- [An app has a configuration section of its own named `Photon`, or under `EQuantic`] → it starts fine:
  the checks refuse only what the SDK bound (the five server sections, the public members of `PhotonOptions`
  that the binder reaches), and a key of the app's own is left where its own reader finds it.
- [The refusal table outlives its use] → the 2.0 trip wire.
- [An IDE restores through a path that skips `CollectPackageReferences`] → .NET's own implicit versions
  ride the same target, so an IDE that skipped it would break ASP.NET's too; not measured here, and
  task 4.4's test is a command-line restore.
- [An app in CPM lists an `eQuantic.UI.*` `PackageVersion` at the SDK's version] → accepted, as an
  explicit equal version is; it goes stale at the next upgrade and EQ4010 then names it.
- [An app beside the source tree writes a `PackageReference` to an opt-in package] → EQ4012 names the
  `ProjectReference` to write; no sample does today.

## Migration Plan

The Upgrading page exists in English and Portuguese, and CLAUDE.md says a page changes in the languages
it is written in, so the entry goes under "To 0.3.0-preview.2" in those two. Its mark is the form
`WikiVersionMarkTests` accepts, a search text a release's files can be counted for:
`*Since **0.3.0-preview.2***  <!-- eq:since 0.3.0-preview.2 symbol="EQ4011" src="src/eQuantic.UI.Sdk/Sdk" -->`
(no release's SDK folder holds `EQ4011` before this change, so it reads as the promise of the next one;
a mark with no `symbol` fails that guard's second test).

- **en.** *The SDK's names are `Eq…`, and an opt-in package takes the SDK's version.* Rename every
  `EQuantic…` property in your csproj and `Directory.Build.props` to `Eq…` (`EQuanticSourceMaps` →
  `EqSourceMaps`, `EnableEQuanticUICompilation` → `EqEnableCompilation`), `EQuanticFont="true"` to
  `EqFont="true"`, and delete `IsEQuanticDevMode` and `EQuanticUIVersion`. Drop the `Version` of every
  `eQuantic.UI.*` reference: `<PackageReference Include="eQuantic.UI.Lucide" />`. Move the `"EQuantic"`
  and `"Photon"` sections of `appsettings` under one root, `"Eq"` (`EQuantic__X` → `Eq__X`,
  `--Photon:X` → `--Eq:Photon:X`). A build that still names an old property fails with EQ4011, one that
  names another version of an `eQuantic.UI` package fails with EQ4010, and an app that still has an
  old section stops at start; each names what to write instead.
- **pt-BR.** *Os nomes do SDK são `Eq…`, e um pacote opcional leva a versão do SDK.* Renomeie toda
  propriedade `EQuantic…` do seu csproj e do `Directory.Build.props` para `Eq…` (`EQuanticSourceMaps` →
  `EqSourceMaps`, `EnableEQuanticUICompilation` → `EqEnableCompilation`), `EQuanticFont="true"` para
  `EqFont="true"`, e apague `IsEQuanticDevMode` e `EQuanticUIVersion`. Tire o `Version` de toda
  referência `eQuantic.UI.*`: `<PackageReference Include="eQuantic.UI.Lucide" />`. Mova as seções
  `"EQuantic"` e `"Photon"` do `appsettings` para uma raiz só, `"Eq"` (`EQuantic__X` → `Eq__X`,
  `--Photon:X` → `--Eq:Photon:X`). Um build que ainda nomeia uma propriedade antiga falha com EQ4011,
  um que nomeia outra versão de um pacote `eQuantic.UI` falha com EQ4010, e um app que ainda tem uma
  seção antiga para na partida; cada um diz o que escrever no lugar.

The release notes' breaks: the five `*REMOVED*` `SectionName` lines of `eQuantic.UI.Server`, the
`[EQX0001]` one of `eQuantic.UI.Native.Hosting`, and the `developer-surface.baseline.txt` diff. A target
an app hooked by name (`AfterTargets="CompileEQuanticUI"`) cannot be refused, since MSBuild accepts a
hook to a target that does not exist; the Upgrading entry names the three renamed targets a reader of
BuildFlow may have hooked (`EqCompile`, `EqCopyRuntime`, `EqVectors`).

Rollback is the revert of the pull request; nothing is migrated at runtime.

## Open Questions

- **An IDE's restore.** The command line's two restore modes were measured; Visual Studio's and Rider's
  nominations were not. Both run `CollectPackageReferences`, the target .NET's own implicit versions
  ride; the engineer confirms in one IDE before the pull request, and nothing in the design changes if
  it holds.
