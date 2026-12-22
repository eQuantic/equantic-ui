# Tasks

The order keeps the tree building, and its suites green, at every commit: the scanner learns to read
both spellings first, the rename of the two SDKs is ONE commit (their targets are compared with each
other by `VectorCatalogOnBothSdksTests` and `EveryProgramTheSdksStartTests`, so renaming one alone
fails the other's guard), the refusal of the old names comes after the names it refuses are gone, and
the SDK's versioning of opt-in packages follows (it reads `_EqVersion`, renamed in group 2, and its
EQ4010 replaces the property's), and the configuration root moves last, on its own, because it touches
C# and the public API.

Build through the host's lock, never directly:
`python3 /Volumes/Data/edgar/projects/equantic/equantic-ui/scripts/one-build-at-a-time.py -- dotnet build … -p:UseSharedCompilation=false`,
with `MSBUILDDISABLENODEREUSE=1`.

## 1. The scanner reads the SDKs as MSBuild does

- [x] 1.1 Rewrite the property scan of `DeveloperSurfaceContractTests` over the parsed XML of each SDK's
  `Sdk.props`/`Sdk.targets` instead of two regular expressions: a property is a child element of a
  `PropertyGroup` or a `$(…)` reference, and it is the developer's when its name does not start with
  `_` and either starts with `Eq` or contains `EQuantic` (both spellings, for this change's span only;
  task 2.10 drops the second). Item metadata of `<EqAssembly>`'s kind, a child of an item, is no longer
  mistaken for a property. Verify: the regeneration with `EQ_UPDATE_DEVELOPER_SURFACE=1` writes the
  baseline byte for byte as committed.
- [x] 1.2 Add the fourth kind of line, `metadata <sdk> <ItemType> <Name>`: the item metadata an SDK reads
  from an app's items (`WithMetadataValue('<Name>', …)` over an item type the app can add to), same
  underscore rule. Verify: the regeneration adds exactly
  `metadata eQuantic.UI.Sdk EmbeddedResource EQuanticFont` and its native twin, and the
  `TheSurfaceAnAppWritesOutsideCSharp_IsTheCommittedOne` reach checks require a `metadata` line.
- [x] 1.3 Run `dotnet test tests/eQuantic.UI.Web.Tests --filter FullyQualifiedName~DeveloperSurface`
  with the baseline from 1.2 committed: green, and red when one `metadata` line is deleted by hand.

## 2. Every MSBuild name the repository ships loses the company's name (one commit)

- [x] 2.1 Apply the table of `design.md` ("The full list") to `src/eQuantic.UI.Sdk/Sdk/Sdk.props`,
  `Sdk.targets` and `src/eQuantic.UI.Sdk.Native/Sdk/Sdk.props`, `Sdk.targets`: the 24 renamed public
  properties (33 baseline lines), `EQuanticUIVersion` to `_EqVersion`, the 24 `_EQuantic…` private
  names to `_Eq…`, the 26 public-named and 13 private targets, the metadata `EQuanticFont` to `EqFont` and the SDK-own metadata `EqAppIcon` to
  `_EqAppIcon`, comments and the texts of EQ4001, EQ4002 and EQ4010 included. Verify: `/usr/bin/grep
  -c EQuantic` over the four files answers 0 for every line that is not a package id
  (`eQuantic.UI.*`, lower-case `e`).
- [x] 2.2 Fold `IsEQuanticDevMode` into `_EqSourceTree` (design D7): each SDK's `Sdk.props` defines
  `_EqSourceTree` once, on the `eQuantic.UI.Primitives.csproj` probe, every reader of `IsEQuanticDevMode`
  reads it, and the second definition in each `Sdk.targets` goes. Verify: `dotnet msbuild
  samples/DefaultUIDashboard -getProperty:_EqSourceTree` and the same on `samples/PhotonDesktop` answer
  `true`, and a test (`TheSourceTreeIsOneSwitchTests`, Web.Tests) evaluates each SDK copied into a
  package's layout beside a nuspec of 9.9.9 and reads `_EqSourceTree` empty and `_EqVersion` 9.9.9, and
  reads both SDK files to find exactly one definition of `_EqSourceTree` each.
- [x] 2.3 Rename `src/eQuantic.UI.Sdk/Sdk/EQuanticProjectSources.targets` to `EqProjectSources.targets`
  and its target to `EqProjectSources`, with every importer: `Sdk.targets`, the root
  `Directory.Build.targets` (import, `CustomAfterMicrosoftCommonTargets` test, `EqPackSourceLibrary`'s
  `DependsOnTargets`) and the SDK's csproj if it lists the file for packing. Rename `ClearEQuanticCache`
  to `EqClearCache` and `_EQuanticCacheDirs` to `_EqCacheDirs` in `Directory.Build.targets`. Verify:
  `dotnet pack src/eQuantic.UI.Sdk` lists `Sdk/EqProjectSources.targets` and no `EQuantic` file name.
- [x] 2.4 Rename the icon packs' marker `EQuanticIconPack.marker` to `EqIconPack.marker`, beside
  `EqSourceLibrary.marker`: the 14 packs' file and csproj line, `scripts/generate-icons.mjs` (its writer),
  `Sdk.targets`' three probes and `eQuantic.UI.Compiler/Services/ProjectSources.cs`. Verify:
  `IconPackGeometryTests` and `ASourceLibraryIsHandedToEqcTests` green.
- [x] 2.5 Rename `EQuanticTestingFindBun` in `src/eQuantic.UI.Testing/buildTransitive/eQuantic.UI.Testing.targets`
  to `EqTestingFindBun`. Verify: `eQuantic.UI.Testing.Tests` green.
- [x] 2.6 Follow the renamed names in the C# that names them: `PhotonProgramGenerator`
  (`build_property.EqAppIconSource`) with the native `CompilerVisibleProperty`; `RunningCompiler`
  (`-t:_EqCompilerArguments`) and `HotReloadService`'s comment (`EqCompile`); `AppBuild`'s message and
  `ComponentCompiler`'s comment; eqicon's warning in `eQuantic.UI.Native.Build/Program.cs`
  (`EqHardenedRuntime`, `EqSigningIdentity`). Verify: the solution builds with zero warnings, and
  `EntitlementsManifestTests` asserts the new names in eqicon's message.
- [x] 2.7 Follow the names in every test and fixture that spells them (the list is in `design.md`,
  "The guards"), `tests/HydrationSite/HydrationSite.csproj`'s `EqFont="true"` and the comment in
  `.github/workflows/ci.yml`. A guard whose literal IS the old prefix passes vacuously after the rename
  and is rewritten, not followed: `NativeSdkEvaluationTests`' `CollectAppManifestsDependsOn
  .Should().NotContain("EQuantic")` names the SDK's own targets it keeps off that door
  (`EqCapabilityManifest`, `EqContributeCapabilityManifest`) and fails when one is added to it. Verify: `/usr/bin/grep -rn EQuantic tests --include='*.cs' --include='*.csproj'`
  finds only the refusal tests of group 3 (none yet).
- [x] 2.8 Add `NoMsBuildNameCarriesTheCompanysNameTests` (Web.Tests): every `.props`/`.targets` under
  `src/` (the SDKs, every `build`/`buildTransitive`) and the root `Directory.Build.*`, parsed as XML,
  holds no property, target, target reference, item type or metadata name, and no file name under
  `src/` of a shipped MSBuild file or marker, containing `EQuantic`; `EqRetiredNames.targets` is the one
  file exempt, by name. Verify: green; red when one `<EQuanticSourceMaps>` is put back in `Sdk.props`,
  and red when a target is renamed back to `CompileEQuanticUI` (the most plausible wrong fix, a
  scan of properties only, passes the second).
- [x] 2.9 Add `ARenamedSettingTakesEffectTests` (Web.Tests), the end-to-end proof through the real SDK
  and a real sample: `dotnet msbuild samples/DefaultUIDashboard -restore -t:_EqCompilerArguments
  -p:Configuration=Release -p:EqSourceMaps=external` writes `obj/…/equantic.eqc.rsp`, and eqc's own
  argument reader (`AppBuildArguments`) reads `SourceMapMode.External` from it; without the property,
  `None`. On the native SDK, `samples/PhotonDesktop` evaluated with `-p:EqAssetsDir=Art
  -getProperty:EqGeneratedAssetsDir` answers `Art/.generated`. Verify: green; red with the SDK's
  `EqSourceMaps` reverted to the old name in `Sdk.targets` alone.
- [x] 2.10 Narrow the scanner of 1.1 to `Eq` alone, regenerate the baseline with
  `EQ_UPDATE_DEVELOPER_SURFACE=1`, and read the diff: every `msbuild` line renamed as the table says,
  `IsEQuanticDevMode` and `EQuanticUIVersion` gone from both SDKs, `EqcCliPath` unchanged, the `metadata` lines spelling
  `EqFont`. Verify: `DeveloperSurfaceContractTests` green, and its theory rows spell the new names.
- [x] 2.11 Documentation of the rename: `CLAUDE.md` (`EqSigningIdentity`, `EqSourceMaps`,
  `_EqSourceTree`, `EqClearCache`, `EqCompile`, `EqCopyRuntime`), `docs/DIAGNOSTICS.md` (every
  property it quotes; EQ4010's own text changes in group 4), `docs/PRINCIPLES.md` §8 (the debt is paid: the names are `Eq…`,
  and the guard of 2.8 holds it), `docs/DESKTOP-PLAN.md` and `docs/NATIVE-GPU-ENGINE-PLAN.md` where they
  quote a live property, and the wiki pages that name an MSBuild name (`BuildFlow`, `Compiler`, `Debug`,
  `Runtime`, `PackageArchitecture`, `BunPackage`, `Architecture`, `DeclarativeSurface`, `Diagnostics`,
  `Localization`, `LayoutLinksAndOverlays`, `Photon`, `ServerIntegration`), each in all five languages,
  on the wiki branch `refactor/what-an-app-sets-is-named-eq`. The 45
  `Version="$(EQuanticUIVersion)"` and the five `Version="(the SDK's version)"` lose the attribute in
  group 4, not here. Verify: the docs guards with `EQ_WIKI_DIR`
  pointed at that branch's worktree; `/usr/bin/grep -rlE "EQuantic[A-Z]" <wiki>` lists only `Upgrading`.
- [x] 2.12 The group's real check: `dotnet build samples/DefaultUIDashboard` and `samples/SharedLibrary`
  through the lock, from a clean `obj/`, write `wwwroot/_equantic/` as before (the defaults behind the
  renamed properties still apply), and `dotnet test tests/eQuantic.UI.Web.Tests` plus the native
  engine suite's SDK tests (`VectorCatalogSdkTests`, `FontCatalogSdkTests`, `NativeSdkEvaluationTests`,
  `IosManifestTargetsTests`, `NativeTemplateShellTests`) are green.

## 3. A retired property fails the build and names its replacement

- [x] 3.1 Add `src/eQuantic.UI.Sdk/Sdk/EqRetiredNames.targets` and its native twin, imported first by each
  `Sdk.targets`: one `_EqRetiredName` item per retired property of that SDK (`Include` the old name,
  `Value="$(<old name>)"`, `Now` the new one or the sentence for the SDK's own), and a target
  `_EqRefuseRetiredNames` (`BeforeTargets="CollectPackageReferences;PrepareForBuild"`, as EQ4010's) that
  gathers the items whose `Value` is not empty and fails ONCE with EQ4011, listing every pair. The
  font's metadata is refused in the same target: an `EmbeddedResource` with `EQuanticFont` set names
  `EqFont`. Verify: the measurement of `design.md` reproduced on the real SDK (3.2).
- [x] 3.2 Add `RetiredNamesAreRefusedTests` (Web.Tests), over a consumer of the source-tree SDK as
  `OneSdkVersionTests` builds one: (a) `<EQuanticSourceMaps>` in the project body fails the restore and
  the build with EQ4011 naming `EqSourceMaps`; (b) the same through the environment
  (`EQuanticNotaryPassword`, the CI case where silence is worst) and through `-p:`; (c) every retired name
  of the table at once gives ONE EQ4011 listing all of them; (d) a project that sets only new names
  builds with no EQ4011; (e) the table and the baseline agree: every `Now` that is a name is a baseline
  line of the same SDK, and no retired name is one. The native SDK's twin of (a) and (d) runs on every
  host (evaluation only). Verify: green; and red on the most plausible wrong fix, a property
  condition in `Sdk.props` (`<_EqRetired Condition="'$(EQuanticSourceMaps)' != ''">`), which is
  evaluated before the project body and misses (a) while it still sees (b) — measured in `design.md`.
- [x] 3.3 Add the trip wire for the table's end: a fact in `RetiredNamesAreRefusedTests` reads the version
  in `Directory.Build.props` through `ReleaseVersion` and, at a major of 2 or more, fails while an
  `EqRetiredNames.targets` or the start check of group 5 is still in the tree, naming both and asking for
  the line in the release notes; a theory proves it at `1.3.0` (passes) and `2.0.0-preview.1` (fails) on
  made-up inputs, as `DeveloperSurfaceContractTests` proves its own rule. Verify: green at the tree's
  version.
- [x] 3.4 Document EQ4011 in `docs/DIAGNOSTICS.md` (what it lists, that the old name is not read, until
  when the table stays) and write the migration entry in the wiki's Upgrading page under
  "To 0.3.0-preview.2", in English and Portuguese, the two languages the page exists in (the text is
  in design.md, Migration Plan), with the mark `<!-- eq:since 0.3.0-preview.2 symbol="EQ4011"
  src="src/eQuantic.UI.Sdk/Sdk" -->` that `WikiVersionMarkTests` counts. Verify: the docs guards over
  the wiki branch, `WikiVersionMarkTests` included.

## 4. An opt-in package takes the SDK's version

- [x] 4.1 Add `_EqApplyImplicitVersions` to each SDK's `Sdk.targets` (design D2), hooked
  `BeforeTargets="CollectPackageReferences;CollectCentralPackageVersions"`: the `eQuantic.UI.*`
  references (ordinal, ignoring case) without a version get `Version="$(_EqVersion)"`, or, under
  `ManagePackageVersionsCentrally`, a `PackageVersion` for each id the app did not list; a `Version`, a
  `VersionOverride` or an `eQuantic.UI.*` `PackageVersion` that differs from `_EqVersion` fails ONCE with
  EQ4010 listing each package and version beside the SDK's. Retire EQ4010's old comparison of the
  property (the property is the SDK's own now; setting the old name is EQ4011's row). Verify: 4.4.
- [x] 4.2 Beside the source tree (`_EqSourceTree`), fill nothing: a versionless `eQuantic.UI.*`
  `PackageReference` fails with EQ4012, naming the `ProjectReference` to write. Verify: 4.4 (g).
- [x] 4.3 The SDK's own references keep `Version="$(_EqVersion)"` and pass the check unchanged. Verify:
  `OneSdkVersionTests` (rewritten in 4.4) restores a consumer of the packed SDK with no EQ4010.
- [x] 4.4 Rewrite `OneSdkVersionTests` into `AnOptInPackageTakesTheSdksVersionTests` (Web.Tests), over a
  consumer of the SDK packed into a local feed together with one opt-in package (an icon pack) at the
  same version and the same pack at another version, as the current test packs its consumer, each case
  restored with `RestoreUseStaticGraphEvaluation` off and on, and read from `obj/project.assets.json`:
  (a) `<PackageReference Include="eQuantic.UI.Lucide" />` resolves at the SDK's version; (b) the id in
  lower case too; (c) `Version` equal to the SDK's restores with no EQ4010; (d) another `Version` fails
  with EQ4010 naming both; (e) a `Directory.Packages.props` with CPM and no `PackageVersion` resolves at
  the SDK's version; (f) a central `PackageVersion` or a `VersionOverride` of another version fails with
  EQ4010; (g) beside the source tree a versionless reference fails with EQ4012; (h) a reference written
  `Version="$(EQuanticUIVersion)"` with nothing setting it resolves at the SDK's version. The wrong-fix
  rows, each measured in design D2 and kept as a case that must fail: an `Update` placed in `Sdk.props`
  leaves (a) at NU1015, and a glob `Update="eQuantic.UI.*"` in `Sdk.targets` passes (a) but rewrites (d)
  to the SDK's version silently and fails (e) with NU1008; the test's (d) and (e) are what catch it.
  Verify: green, and red with the target replaced by each wrong fix in turn.
- [x] 4.5 Documentation: `docs/DIAGNOSTICS.md` (EQ4010 now names a reference, EQ4012 new); the wiki's
  45 `Version="$(EQuanticUIVersion)"` (`PackageArchitecture`, 8 per language; `BuildFlow`, 1 per
  language) and the five `Version="(the SDK's version)"` of `BuildFlow` DROP the attribute, in all five
  languages, and the prose around them says the SDK gives the version; `PackageArchitecture` gains the
  CPM case and EQ4010; the `sdk-version` paragraph of `CLAUDE.md` (Package Architecture, "Reads whatever
  version NuGet resolved") says the SDK versions opt-in packages too. No template writes a version
  (checked: none references an `eQuantic.UI.*` package). Verify: the docs guards over the wiki branch,
  and `/usr/bin/grep -rn 'Include="eQuantic.UI[^"]*" Version=' <wiki>` finds nothing.
- [x] 4.6 The group's real check: pack the SDK and one icon pack into a local feed (the BuildFlow recipe,
  "Consuming an unreleased SDK from local packages"), `dotnet new equantic-app` from that feed, add
  `<PackageReference Include="eQuantic.UI.Lucide" />`, and `dotnet build` it: the app builds, its
  `project.assets.json` holds Lucide at the SDK's version, and a page that draws a Lucide icon renders it.

## 5. One configuration root, `Eq`

- [x] 5.1 Change the six `SectionName` constants (`ServerActionsOptions`, `FrameHostOptions`,
  `ServerEventsOptions`, `UploadsOptions`, `ContentSecurityPolicyOptions` to `Eq:<Name>`;
  `PhotonOptions` to `Eq:Photon`) and update `eQuantic.UI.Server/PublicAPI.Unshipped.txt` and
  `eQuantic.UI.Native.Hosting/PublicAPI.Unshipped.txt` with `./scripts/public-api.sh update`, reading the
  diff (five `*REMOVED*` const lines and five added; the `[EQX0001]` pair). Verify: the build is clean of
  RS0016/RS0017.
- [x] 5.2 Refuse a retired root at start. Web: `AddUI` registers an internal options type validated
  against `IConfiguration` and `ValidateOnStart()`, the mechanism the five sections already use, that
  fails when `EQuantic` has one of the five sections the SDK bound as a child, naming each `EQuantic:<child>` and its `Eq:<child>`. Photon:
  `PhotonApplicationBuilder.Build()` throws the same message for a key of `PhotonOptions` under `Photon` (the options type's public members that the binder reaches, read from the type), and leaves an app's own `Photon` section alone. Verify: 5.4.
- [x] 5.3 Follow the root everywhere it is written: `tests/e2e/playwright.config.ts`
  (`Eq__FrameHost__AllowedOrigins__0`, `Eq__ContentSecurityPolicy__FrameAncestors__0`),
  `tests/e2e/README.md`, `tests/e2e/tests/frame-messages.spec.ts`, `samples/DefaultUIDashboard`
  (`Program.cs`, `FramesScreen.cs`), the Server tests that set a section (`ContentSecurityPolicyTests`,
  `FrameHostTests`, `ServerEventsTests`), `NativeSdkEvaluationTests`, the Photon keys every instrument
  passes (`--Photon:MaxFrames`, `--Photon:ScreenshotPath`, `--Photon:Mode`, `Photon__MaxFrames`) in
  `scripts/check-aot-image.cs`, `scripts/check-frame-pools.sh`, `scripts/check-ios-launch.sh`
  (`SIMCTL_CHILD_Eq__Photon__MaxFrames`), `scripts/capture-readme.sh`, `.github/workflows/ci.yml`,
  `tests/eQuantic.UI.Native.Engine.Tests/HostingTests.cs`, the comments of `samples/PhotonDesktop/Program.cs`,
  `MacOSPhotonRunner.cs` and the Hosting csproj, and `promotion/wallet-video/README.md`, and `DeveloperSurfaceRule`
  (`config Eq:Photon` is the native track's; `config Eq:PhotonWeb` is the contract's) with its theory
  rows. Regenerate the baseline: six `config` lines move. Verify: `DeveloperSurfaceContractTests` green.
- [x] 5.4 Add `ARetiredConfigurationRootFailsTheStartTests` (Server.Tests) and its Photon twin
  (Native.Engine.Tests or the hosting tests): an in-memory `EQuantic:ServerActions:AllowedOrigins:0`
  fails `StartAsync` with `OptionsValidationException` naming `Eq:ServerActions`; the environment form
  `EQuantic__Uploads__MaxUnfinished` fails the same way; `Eq:` alone starts; a `Photon:Width` key (a member
  of `PhotonOptions`) fails `Build()` naming `Eq:Photon:Width`, and an app's own `Photon:AppId` builds. Verify: green, and red with the check removed.
- [x] 5.5 Documentation of the root: the wiki pages naming a section (`ServerIntegration`, `Security`,
  `Uploads`, `ServerEvents`, `Photon`, `LayoutLinksAndOverlays`, `Diagnostics`, and every page that
  passes a `--Photon:` or `Photon__` key) in all five languages, `"EQuantic": {` and `EQuantic__` forms
  included, and the configuration half of the Upgrading entry.
  Verify: the docs guards over the wiki branch.
- [x] 5.6 The group's real check: the e2e frame-messages spec passes against the sample with the new
  environment keys (`tests/e2e`); the dashboard sample started with an `appsettings` holding an
  `EQuantic` section stops at start with the message naming `Eq`; and on macOS
  `scripts/check-frame-pools.sh` presents its frames and exits with `--Eq:Photon:MaxFrames` (a key the
  app ignored would leave the window open until the script's alarm).

## 6. The whole

- [x] 6.1 Every suite, through the lock, one at a time with `--no-build`: Compiler, Conformance, Web,
  Server, Native.Engine, Testing; and CI's sample builds on Linux, Windows and macOS (the macOS jobs on
  the branch with `gh workflow run ci.yml --ref refactor/what-an-app-sets-is-named-eq`, since the
  change reaches the native SDK's Apple targets). Run 49953579593 (the pull request's) passed every job;
  run 49953586028 (dispatched) passed every macOS job but one test, the wiki guard, which a dispatched run
  reads from the wiki's master instead of this change's wiki branch.
- [x] 6.2 The ledger entry under `docs/ledger/`, citing #2375: the names, the refusal, the root.
- [x] 6.3 `./scripts/check-openspec.sh`, then `openspec archive what-an-app-sets-is-named-eq --yes`
  before the merge.
