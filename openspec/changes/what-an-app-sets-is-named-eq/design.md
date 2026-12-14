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
writes `<UseMaui>true</UseMaui>`, `<ApplicationId>`, and, decisive for one row of the table below,
`<PackageReference Include="Microsoft.Maui.Controls" Version="$(MauiVersion)" />`: the product's
version is a PUBLIC property an app reads. **Aspire** (`microsoft/aspire`,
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
- The wiki names them in 82 files (17 pages, each in its five languages), `$(EQuanticUIVersion)` 113
  times, 45 of them as `Version="$(EQuanticUIVersion)"` on an opt-in package reference.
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
- Choosing .NET's own names where one exists for a native setting (`ApplicationId` for `EqBundleId`,
  `CodesignKey` for `EqSigningIdentity`): an open question below, not this rename.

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
| `EQuanticUIVersion` | `EqVersion` | web, native | yes (D2) |
| `EQuanticVectorsFile` | `EqVectorsFile` | web, native | yes |
| `EQuanticVectorsNamespace` | `EqVectorsNamespace` | web, native | yes |
| `EnableEQuanticUICompilation` | `EqEnableCompilation` | web | yes |
| `EqcCliPath` | `EqcCliPath` (unchanged: `eqc` is the tool) | web | yes |
| `IsEQuanticDevMode` | `_EqDevMode` | web, native | **leaves** |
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

### D2. `EQuanticUIVersion` becomes `EqVersion` and stays public (a correction to the review)

The review and the brief class it as the SDK's own, which it is for WRITING: the SDK reads it from its
own package, and EQ4010 refuses another value. But an app READS it: the wiki tells it to reference an
opt-in package (an icon pack, Charts.ChartJs) with `Version="$(EQuanticUIVersion)"`, 45 times. An
underscore would tell the app never to read a name its documentation tells it to write. MAUI's template
answers the same need with a public `$(MauiVersion)`. So: `EqVersion`, on the surface, with EQ4010 kept.

Alternative weighed: the SDK fills the version of every `eQuantic.UI.*` `PackageReference` that has none
(a target before `CollectPackageReferences`, where EQ4010 already runs), and the property becomes
`_EqVersion`. Better for the app (it writes no version at all), but it is new behaviour, interacts with
Central Package Management (NU1008), and is not a rename. Left as an open question for a follow-up.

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
naming `EQuantic:<child>` → `Eq:<child>`. Measured (`dotnet fsi`): `GetSection("EQuantic").Exists()` is
true for a JSON root and for an environment variable `EQuantic__FrameHost__AllowedOrigins__0`, and its
children list both. The Photon side checks in `PhotonApplicationBuilder.Build()`, where the
configuration is complete and before any window opens: there a key under `Photon` that is ignored is not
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

### D6. One pull request, five commits

The SDKs compare their own targets with each other (`VectorCatalogOnBothSdksTests`), so the two are
renamed in one commit; the scanner learns both spellings one commit before, and drops the old one in
the rename's commit; the refusal follows the rename (it refuses names that must already be gone); the
configuration root is last and alone, because it moves C#, the public API and the instruments.
`tasks.md` is that order. One pull request holds it: the rename is a table applied by a script, and
splitting the MSBuild half from the configuration half would publish two migration entries for one
idea.

## Risks / Trade-offs

- [A guard whose literal is the old prefix passes vacuously after the rename:
  `NativeSdkEvaluationTests` asserts `CollectAppManifestsDependsOn` does `NotContain("EQuantic")`] →
  task 2.6 rewrites it to name the targets it keeps off that door; the review of the diff greps every
  `"EQuantic"` literal left in `tests/`.
- [An instrument still passes `--Photon:MaxFrames` and the app never exits] → the start check fails
  `Build()` on it, so the instrument fails at once instead of waiting for its timeout; task 4.3 lists
  every one.
- [A secret in a CI environment (`EQuanticNotaryPassword`) is ignored and an app ships un-notarized] →
  EQ4011 refuses environment values too (measured).
- [A broad regular-expression rename touches a package id] → package ids are `eQuantic.` with a
  lower-case `e`, and the mapping is applied name by name from the table, never `s/EQuantic/Eq/g` over
  the tree.
- [The wiki is 82 files and the guards read a branch of it] → one wiki branch named like the pull
  request's, checked by `EQ_WIKI_DIR`, merged after the pull request.
- [An app has a configuration section of its own named `Photon`] → it would now fail the Photon start;
  the message names the key, and the case is unlikely enough to accept (an app's own section belongs
  under its own name).
- [The refusal table outlives its use] → the 2.0 trip wire.

## Migration Plan

The Upgrading page is written in English and Portuguese (the other three languages have no Upgrading
page); the entry goes under "To 0.3.0-preview.2" in both, and the text for all five is here for the day
the page is written in them.

- **en.** *The SDK's names are `Eq…`.* Rename every `EQuantic…` property in your csproj and
  `Directory.Build.props` to `Eq…` (`EQuanticSourceMaps` → `EqSourceMaps`, `EnableEQuanticUICompilation` →
  `EqEnableCompilation`, `EQuanticUIVersion` → `EqVersion`), `EQuanticFont="true"` to `EqFont="true"`, and
  delete `IsEQuanticDevMode`. Move the `"EQuantic"` and `"Photon"` sections of `appsettings` under one
  root, `"Eq"` (`EQuantic__X` → `Eq__X` and `--Photon:X` → `--Eq:Photon:X`). A build that still names an
  old property fails with EQ4011, and an app that still has an old section stops at start; both name
  what to write instead.
- **pt-BR.** *Os nomes do SDK são `Eq…`.* Renomeie toda propriedade `EQuantic…` do seu csproj e do
  `Directory.Build.props` para `Eq…` (`EQuanticSourceMaps` → `EqSourceMaps`, `EnableEQuanticUICompilation`
  → `EqEnableCompilation`, `EQuanticUIVersion` → `EqVersion`), `EQuanticFont="true"` para `EqFont="true"`, e
  apague `IsEQuanticDevMode`. Mova as seções `"EQuantic"` e `"Photon"` do `appsettings` para uma raiz só,
  `"Eq"` (`EQuantic__X` → `Eq__X` e `--Photon:X` → `--Eq:Photon:X`). Um build que ainda nomeia uma
  propriedade antiga falha com EQ4011, e um app que ainda tem uma seção antiga para na partida; os dois
  dizem o que escrever no lugar.
- **es.** *Los nombres del SDK son `Eq…`.* Renombre cada propiedad `EQuantic…` de su csproj y de
  `Directory.Build.props` a `Eq…` (`EQuanticSourceMaps` → `EqSourceMaps`, `EnableEQuanticUICompilation` →
  `EqEnableCompilation`, `EQuanticUIVersion` → `EqVersion`), `EQuanticFont="true"` a `EqFont="true"`, y
  borre `IsEQuanticDevMode`. Mueva las secciones `"EQuantic"` y `"Photon"` de `appsettings` bajo una sola
  raíz, `"Eq"` (`EQuantic__X` → `Eq__X` y `--Photon:X` → `--Eq:Photon:X`). Un build que todavía nombra una
  propiedad antigua falla con EQ4011, y una app que todavía tiene una sección antigua se detiene al
  arrancar; ambos dicen qué escribir en su lugar.
- **fr.** *Les noms du SDK sont `Eq…`.* Renommez chaque propriété `EQuantic…` de votre csproj et de
  `Directory.Build.props` en `Eq…` (`EQuanticSourceMaps` → `EqSourceMaps`, `EnableEQuanticUICompilation` →
  `EqEnableCompilation`, `EQuanticUIVersion` → `EqVersion`), `EQuanticFont="true"` en `EqFont="true"`, et
  supprimez `IsEQuanticDevMode`. Déplacez les sections `"EQuantic"` et `"Photon"` d'`appsettings` sous une
  seule racine, `"Eq"` (`EQuantic__X` → `Eq__X` et `--Photon:X` → `--Eq:Photon:X`). Un build qui nomme
  encore une ancienne propriété échoue avec EQ4011, et une app qui a encore une ancienne section s'arrête
  au démarrage ; les deux disent quoi écrire à la place.
- **de.** *Die Namen des SDK heißen `Eq…`.* Benennen Sie jede `EQuantic…`-Eigenschaft in Ihrer csproj und
  in `Directory.Build.props` in `Eq…` um (`EQuanticSourceMaps` → `EqSourceMaps`,
  `EnableEQuanticUICompilation` → `EqEnableCompilation`, `EQuanticUIVersion` → `EqVersion`),
  `EQuanticFont="true"` in `EqFont="true"`, und löschen Sie `IsEQuanticDevMode`. Verschieben Sie die
  Abschnitte `"EQuantic"` und `"Photon"` der `appsettings` unter eine Wurzel, `"Eq"` (`EQuantic__X` →
  `Eq__X` und `--Photon:X` → `--Eq:Photon:X`). Ein Build, der noch eine alte Eigenschaft nennt, schlägt
  mit EQ4011 fehl, und eine App mit einem alten Abschnitt bricht beim Start ab; beide nennen, was
  stattdessen zu schreiben ist.

The release notes' breaks: the five `*REMOVED*` `SectionName` lines of `eQuantic.UI.Server`, the
`[EQX0001]` one of `eQuantic.UI.Native.Hosting`, and the `developer-surface.baseline.txt` diff. A target
an app hooked by name (`AfterTargets="CompileEQuanticUI"`) cannot be refused, since MSBuild accepts a
hook to a target that does not exist; the Upgrading entry names the three renamed targets a reader of
BuildFlow may have hooked (`EqCompile`, `EqCopyRuntime`, `EqVectors`).

Rollback is the revert of the pull request; nothing is migrated at runtime.

## Open Questions

- **The version an app reads (D2).** Edgar's brief put `EQuanticUIVersion` among the SDK's own; this
  design keeps it public as `EqVersion` because the wiki has apps read it. If the SDK should instead fill
  the version of an opt-in `eQuantic.UI.*` reference itself, that is a follow-up issue, after which
  `EqVersion` can become `_EqVersion` (the table of D4 would then gain the row).
- **.NET's own names for the native settings.** `EqBundleId` duplicates what MAUI and the .NET for iOS and
  Android SDKs call `ApplicationId`, and `EqSigningIdentity` what they call `CodesignKey`. Adopting
  .NET's names (§3) is a design of its own on the experimental track; this change only renames.
- **`_EqDevMode` beside `_EqSourceTree`.** Both say "built beside the SDK's source tree", probed on
  different project files (`Sdk.props` and `Sdk.targets`). Folding them into one is a structural fix
  worth its own small change; this one only renames.
- **The Upgrading page's other three languages.** CLAUDE.md speaks of "both languages" for the page; the
  texts are ready above should Edgar want the page in all five.
- **The `eq:since` marker.** The Upgrading entries carry an `eq:since` marker with a C# `symbol`; for an
  entry about MSBuild and configuration names the engineer follows whatever form the wiki guard accepts
  (the `SectionName` constants are symbols and can carry it).
