## Why

Closes #2375, a Task under #2353 (the 1.0 architecture review's findings), finding AR-17 of
`docs/ARCHITECTURE-REVIEW-1.0.md`. [PRINCIPLES.md](../../../docs/PRINCIPLES.md) §8 says no identifier
carries the company's name, that the SDK's short identity is `Eq`, and that the names from before the
rule "are owed a rename". They are still owed: 32 of the 36 MSBuild properties pinned in
`developer-surface.baseline.txt` begin with `EQuantic`, five of the six configuration sections live
under `EQuantic:` and the sixth under `Photon`, and a pinned property (`IsEQuanticDevMode`, which the
SDK sets when it sees its own source tree) is not an app's to write at all. At 1.0
`DeveloperSurfaceContractTests` makes every pinned line permanent, so the rename is free now and a
break an app meets as a setting silently ignored after the tag.

## What Changes

What a developer writes changes in three places, and nothing in C# changes except the five section
constants:

- **BREAKING** Every MSBuild property an app sets starts with `Eq`: `<EqSourceMaps>external</EqSourceMaps>`
  where it was `<EQuanticSourceMaps>`, `EqSigningIdentity`, `EqBundleId`, `EqAssetsDir` and the rest
  (the full table is in `design.md`). `EnableEQuanticUICompilation` becomes `EqEnableCompilation`,
  `EQuanticUIVersion` becomes `EqVersion`, the version an app reads to reference an opt-in package
  (`Version="$(EqVersion)"`, as MAUI's apps write `$(MauiVersion)`); the review counted it among the
  SDK's own, and `design.md` (D2) says why it stays public. `EqcCliPath` already follows the
  rule and stays.
- **BREAKING** The SDK's own switch `IsEQuanticDevMode` becomes `_EqDevMode` and leaves the pinned
  surface. Every other name the SDKs define for themselves (properties, targets, item metadata) loses
  `EQuantic` too: `_EQuanticSdkVersion` is `_EqSdkVersion`, the target `CompileEQuanticUI` is `EqCompile`,
  and the item metadata `EQuanticFont` an app may put on a font is `EqFont`.
- **BREAKING** Every configuration section the SDK binds lives under one root, `Eq`:
  `Eq:ServerActions`, `Eq:FrameHost`, `Eq:ServerEvents`, `Eq:Uploads`, `Eq:ContentSecurityPolicy` and
  `Eq:Photon`. The `SectionName` constants of the five server options classes and of `PhotonOptions`
  change value.
- **A retired name fails, and names its replacement.** A build that still sets a retired property
  (in the project, `Directory.Build.props`, `-p:` or the environment) or still marks a font
  `EQuanticFont` fails with EQ4011, listing each retired name and the one to write instead. An app
  whose configuration still has an `EQuantic` or a `Photon` root fails at start, naming the section and
  its new key. The old name is never read: this is the instrument that fails, not the old shape kept.
- A guard refuses `EQuantic` in any MSBuild name the repository's SDKs and packages ship, so the rule
  of §8 is held by a test and the next name cannot reintroduce it.

The one migration line: rename `EQuantic…` to `Eq…` in the csproj and `"EQuantic": { … }` to
`"Eq": { … }` in `appsettings` (`EQuantic__X` to `Eq__X` in the environment), and move a `"Photon"`
section under `"Eq"`; the build and the start name every one left behind.

## Capabilities

### New Capabilities

- `developer-surface-names`: how every name an app writes outside C# is spelled (the `Eq` prefix, the
  underscore for the SDK's own, the one configuration root), and what a retired name does at build and
  at start.

### Modified Capabilities

- `release-contract`: the developer surface's stable-version rule names the new spelling and the
  `Eq:Photon` section of the native track.
- `sdk-version`: the property an app reads is `EqVersion`.
- `generated-files`: the compiler's switch is `EqEnableCompilation`.
- `vector-catalog`: the assets folder, the catalog's file and namespace are `EqAssetsDir`,
  `EqVectorsFile`, `EqVectorsNamespace`, and the shared targets lose `EQuantic`.
- `content-security`, `embedded-documents`, `file-uploads`, `server-actions`, `server-events`: their
  sections are read under `Eq:`.
- `native-aot`, `native-app-lifecycle`, `design-system`: their scenarios pass Photon's settings as
  `--Eq:Photon:…` and `Eq__Photon__…`.

## Impact

- **SDKs:** `src/eQuantic.UI.Sdk/Sdk/` (`Sdk.props`, `Sdk.targets`, `EQuanticProjectSources.targets`,
  renamed `EqProjectSources.targets`) and `src/eQuantic.UI.Sdk.Native/Sdk/`; a new
  `EqRetiredNames.targets` in each, the one file that still spells the old names.
- **Readers outside the SDKs:** `eQuantic.UI.Native.Generators` (`build_property.EqAppIconSource`),
  `eQuantic.UI.Server` (the five section constants, the hot-reload service that runs the compile and
  arguments targets by name), `eQuantic.UI.Native.Hosting` (`PhotonOptions.SectionName`, the start
  check), `eqicon`'s messages, eqc's comments, `eQuantic.UI.Testing`'s `buildTransitive` target, the 14
  icon packs' `EqIconPack.marker` and `scripts/generate-icons.mjs`.
- **Instruments:** the scripts and CI steps that pass Photon's keys to a running app
  (`scripts/check-aot-image.cs`, `check-frame-pools.sh`, `check-ios-launch.sh`, `capture-readme.sh`,
  `.github/workflows/ci.yml`) and the e2e configuration (`tests/e2e/playwright.config.ts`).
- **Public surface moves:** `eQuantic.UI.Server/PublicAPI.Unshipped.txt` (five `const … SectionName`
  lines removed and added with the new values), `eQuantic.UI.Native.Hosting/PublicAPI.Unshipped.txt`
  (`[EQX0001]` `PhotonOptions.SectionName`).
- **Developer surface moves:** `tests/eQuantic.UI.Web.Tests/developer-surface.baseline.txt`, every
  `msbuild` and `config` line, `IsEQuanticDevMode` leaving it and the font metadata joining it.
- **Not reached:** eqc's translation, the runtime, the web realizer, the Photon shells, the templates
  (they set none of these names) and the samples' csproj files (they set none either).
- **Docs:** `CLAUDE.md`, `docs/DIAGNOSTICS.md` (EQ4011, and EQ4010's text), `docs/PRINCIPLES.md` §8,
  the wiki's 17 pages that name them in every language they are written in, and the Upgrading page.

Principles followed: §8 (the project's words), §3 (named like .NET's own: product prefix, underscore
for the private, a product root for sections), §9 (the instrument that fails), §13 (break freely: the
old name is not read). Bent: none. §13's "leave nothing behind" is met in the sense that matters: the
retired names survive only as a refusal table, which reads nothing an app meant.
