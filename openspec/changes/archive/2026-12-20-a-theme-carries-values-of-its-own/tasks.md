# Tasks

The order is the dependency: the vocabulary first, then the wire with its twin in the same step,
then eqc, then the language, then the route by which a language's package reaches the browser, and
the sample that proves it all. Each group ends with the check that proves it against the real thing.

Groups 0 to 4 were implemented before the design pass of 2026-12-19 (`design.md` decisions 10 and
11, and decision 5's two additions). That pass added 2.8 and 2.9, 3.6 and 3.7 and the whole of group
5, and moved the sample and the proof to groups 6 and 7. The new tasks are done in this order: 2.8
and 2.9, 3.6 and 3.7, then group 5.

## 0. Against main, and #2467

- [x] 0.1 Merge `origin/main` into the branch before the first commit and whenever main moves. #2467 **Done:** main merged as it moved; the last at 58cfacb37.
  (spacing as a theme token, the 1.0 lane's) touches `IAppTheme`, `OverriddenTheme`,
  `AppThemeExtensions.With` and the theme bridge too. This slice does not wait for it: whichever lands
  second resolves the conflict, keeping both members as `design.md` decision 9 says, #2467's first
- [x] 0.2 **Check:** after each merge, a build, then `OverriddenThemeTests`, `ThemeBridgeTests`,
  `theme-bridge.spec.ts` and the parity spec, before any new code

## 1. The vocabulary

- [x] 1.1 `ThemeValues` in `src/eQuantic.UI.Primitives/Theme`, one type in its file: immutable, `None`,
  `Of(params object[] records)` refusing a null, a value type and two records of one type (each with
  an `ArgumentException` naming the type), `Get<T>()`, `With(params object[] records)` and `All` in
  the order given. `[RuntimeProvided]`, as `AppThemeExtensions` is. No reflection over a record's
  members: Photon apps are compiled ahead of time
- [x] 1.2 `IAppTheme.Values => ThemeValues.None`, with the doc comment that says what a record may hold
- [x] 1.3 `AppThemeExtensions.Value<T>(this IAppTheme theme)`, which throws the message of
  `design.md` decision 2 when the theme carries no `T`
- [x] 1.4 `AppThemeExtensions.With` gains `IReadOnlyList<object>? values = null` as its last parameter,
  after #2467's `spacing`, and `OverriddenTheme` forwards `Values` with the given records laid over
  the wrapped theme's, built once. The signature #2467 left goes
- [x] 1.5 `OverriddenThemeTests`: `Values` is forwarded; a record given to `With` replaces the one of
  its type and leaves every other; a theme wrapped twice keeps both layers
- [x] 1.6 A Photon test (`PhotonTester`): a component reads a record's colour and draws it; the frame
  in dark mode and the frame at `ContrastLevel.More` each paint that token's own leg, asserted on the
  resolved colour and not by a golden alone; a `Theme` whose theme lays another record over draws the
  subtree with it, and a read of a record the theme has not throws naming both
- [x] 1.7 **Check:** `python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Native.Engine.Tests` **Done (prover):** with `Values` left out of `OverriddenTheme`, Web 3 of 4 and Native 5 of 6 fail; a `Values` that ignores the records fails Web 2 of 4 and Native 5 of 6.
  and the vocabulary's own tests pass, and each new test fails with `Values` left out of
  `OverriddenTheme` (the most plausible wrong fix)

## 2. The wire, and its twin in the same step

- [x] 2.1 `ThemeBridge.SerializeJson` takes the function that writes one record and writes
  `"values":{"<type's full name>":<record>}` after the slots, only for a theme that carries a record.
  It throws when a theme carries records and it was handed no writer. The cache per theme instance
  stays
- [x] 2.2 The server hands it `EqJson`'s writer where it writes `window.__EQ_THEME__`
  (`ShellResources`, `UIExtensions`). The payload is written into a script element: a string member
  holding `</script>` is asserted not to close it
- [x] 2.3 `ThemeBridge.SlotValue` writes a slot's `TypeStyle` with the type scale's writer, tail
  included, and `slotType` in `theme-slots.ts` reads the tail (`design.md` decision 8). `ThemeSlotsTests`
  and `theme-slots.spec.ts` gain a slot whose type style names a face, a slant and a fluid size
- [x] 2.4 The runtime, in the same commit as 2.1: `ThemeData.values` in `theme-bridge.ts`; the twin of
  `ThemeValues` (`of`, `get`, `with`, `all`), which holds a record or the payload it will be revived
  from; `AppThemeExtensions.value(theme, name, Twin)`, which revives a payload once with the twin's
  `$hydration` and keeps the record, and throws the C# message when there is neither; `with` taking
  `values` after `spacing`, in the C# order, with a spec that passes both by name; `IAppTheme.values` in `interface-defaults.ts`; the generated `photonTheme` answering
  `ThemeValues.none` (`DesignSystemTsGenerator`)
- [x] 2.5 `ThemeBridgeTests`: the pinned JSON of `PhotonTheme` and of `MaterialTheme` before task 4 is
  byte for byte what it was; a theme with two records writes both under their full names; a record
  with a member that has no form throws naming the member
- [x] 2.6 `theme-bridge.spec.ts`: a payload written by the C# test of 2.5 (read from a fixture the C#
  test writes, so neither side reads only its own expectation) revives to the record's twin, a
  `ColorToken` with its More legs and a `TypeStyle` with its face, its slant and its fluid size
  included; a second read answers the same instance
- [x] 2.7 **Check:** `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime` and
  `dotnet test tests/eQuantic.UI.Web.Tests` pass; the served runtime's growth is recorded with
  `EQ_UPDATE_RUNTIME_BUDGET=1` and one sentence on what the bytes bought
- [x] 2.8 `ColorToken`'s twin answers each public instance member as C# answers it (`design.md`
  decision 11): `moreLight` and `moreDark` fall back to the standard leg, `differsAtMore` says whether
  either was stated, and `resolve(mode, contrast)` picks the leg. What was stated is kept apart from
  what is answered, and the token is revived through its constructor, never by adopting keys over the
  accessors. `css-values.ts` and `style-atomizer.ts` ask `differsAtMore` where they tested a field's
  presence, and `lowering/styles.ts` and `reference-tones.ts` read the leg where they fell back by
  hand. In `theme-bridge.spec.ts`, `'moreLight' in paper` becomes `differsAtMore`. The conformance
  case of 3.4 that lays a record over the theme goes back to a replacement token with no More legs,
  which is the case that found this
- [x] 2.9 **Check:** a conformance case enumerates `ColorToken`'s public instance members by
  reflection and reads each on .NET and on the embedded bun, for a token that steps up and for one
  that does not, each built in the browser and revived from the wire. It fails on `MoreLight`,
  `DiffersAtMore` and `Resolve` with the twin as it is. `TestRuntime` passes, the classes a token
  writes move by nothing (the component pins and the CSS pins of `eQuantic.UI.Web.Tests`), and the
  served runtime's growth is recorded with its sentence

## 3. eqc, and the build's refusals

- [x] 3.1 A strategy in `CodeGen/Strategies/Invocation`, born on the IR, that lowers
  `AppThemeExtensions.Value<T>(theme)` and `ThemeValues.Get<T>()` by their symbols to the runtime's
  call with the record's full name and its twin (`design.md` decision 5), and refuses an open type
  argument. It is not on `ir-migration.baseline.txt`
- [x] 3.2 eqc refuses a read whose record has no hydration spec, with a new diagnostic naming the
  member, documented in `docs/DIAGNOSTICS.md` (`DiagnosticsDocumentedTests`)
- [x] 3.3 An analyzer in `src/Shared`, carried by the web SDK's generator and the native one's,
  reports an error on a type given to `ThemeValues.Of` or named by `Value<T>()` that has a public
  member with no form on the wire, with its own diagnostic in `docs/DIAGNOSTICS.md` and its
  requirement in `openspec/specs/build-analyzers`
- [x] 3.4 A conformance case, executed on both sides: a component reads two members of a record, and
  a subtree reads the record a `With` laid over. And the hydration case: a page whose `Build` reads a
  record is rendered on the server and built again in the browser, and its first build there writes
  the classes the server wrote
- [x] 3.5 **Check:** the conformance suite passes on .NET and on the embedded bun; the component pins
  move by nothing (`EQ_UPDATE_TRANSPILED` is not needed); the analyzer's test compiles a record with
  a delegate member and reads the diagnostic
- [x] 3.6 A group of a method whose call is lowered by its type argument is the delegate its call is
  (`design.md` decision 5): `MethodGroupStrategy` admits it and writes the arrow over the call the
  strategies translate, the receiver read once where the delegate is made (#839's lowering, which it
  has for a member no twin carries by name). `ThemeValueReadStrategy` and `InheritedLookupStrategy`
  say they lower by type argument through one interface the group strategy asks. A refusal of the
  call (EQ2020, an open type argument) is the group's, reported where the group is written
- [x] 3.7 **Check:** `AThemeValueReadInTheBrowserTests` gains the three groups measured
  (`context.Theme.Value<Inks>`, `context.Theme.Values.Get<Inks>` and `context.Find<Theme>`), each
  asserted on the name and the twin its arrow passes, and a group of a record with no twin, refused.
  A conformance case makes each delegate, changes the receiver, and calls it, on both sides. A
  coverage test reads the strategies' sources and fails on one that writes a twin from a method's
  type argument without the interface. Each fails with `MethodGroupStrategy`'s admission as it is,
  and the component pins move by nothing

## 4. Material publishes its roles

- [x] 4.1 `MaterialColorRoles`, a public sealed record of `eQuantic.UI.Material`, with the roles of
  `design.md` decision 7 under Material's names; `MaterialTheme.Values` answers it for the baseline
  and for a seed. `MaterialColors` keeps deriving; the record is built from it
- [x] 4.2 Each published role's baseline value is compared with Google's published baseline scheme,
  read online on the day (Material Web's `docs/theming/color.md`), in a test that holds the values and
  cites the page and the date. A value that differs is corrected here
- [x] 4.3 The slots of `MaterialTheme` that read `InverseSurface` and `SurfaceContainerHighest` read
  the record, and those two members leave `MaterialColors`' public-to-the-assembly surface if nothing
  else reads them
- [x] 4.4 **Check:** a component that reads `context.Theme.Value<MaterialColorRoles>().InverseSurface`
  draws it under `MaterialTheme.FromSeed(…)` on the web (the served HTML and the hydrated page) and
  on Photon, and under `PhotonTheme` fails with the message naming `MaterialColorRoles` and
  `PhotonTheme`. The Photon half is `MaterialPublishesItsRolesTests`. The web half is 5.4: eqc's
  lowering (group 3) refuses the read until the package carries its sources (group 5)

## 5. A design language's package carries its sources

- [x] 5.1 `eQuantic.UI.Material` declares itself a package of write-once C# (`design.md` decision 10):
  an `EqSourceLibrary.marker` beside its project file, as `eQuantic.UI.Sheet.Formulas` holds one, and
  nothing else in its project. `TheFormulasPackageCarriesItsSourcesTests` becomes a theory over every
  project under `src/` that holds the marker, found by walking the tree, so the next language is
  packed and read with no new test
- [x] 5.2 A record of a package that carries its sources is read as the app's own is. In
  `AThemeValueReadInTheBrowserTests`, over a `SourcePackage`: the read is lowered with the record's
  full name and its twin, the twin's module carries `$hydration`, `with` and a computed member, and
  the page lays `roles with { … }` over the theme. `ARecordOfAPackage_IsRefused…` stays for a package
  with no sources, and EQ2020's reason there names the assembly and what makes the record readable,
  in the words of `TwinlessTypeExtensions.PackageReason` ("a package that carries its sources" beside
  "a project it references"). Its row in `docs/DIAGNOSTICS.md` says the same
- [x] 5.3 Material is held to what its marker promises. A conformance theory compiles the package's
  own files, read from `src/eQuantic.UI.Material` and never copied, and executes on .NET and on the
  embedded bun: the baseline's 26 roles, the 26 of two seeds, a seeded theme's vocabulary colours, and
  its shape, a type role and a slot. Measured the same on both sides on 2026-12-19, with no change to
  eqc. The theory is what keeps it so when #1045 grows the package
- [x] 5.4 The web half of 4.4, in the hydration harness of 3.4 (`ThemeValuesCrossingTests`), with
  Material's sources compiled as an app's build compiles them: under `MaterialTheme.FromSeed(seed)` a
  page fills a box with `context.Theme.Value<MaterialColorRoles>().InverseSurface`, the server renders
  it, and the browser builds it again from the theme the page carries. The first build there writes
  the classes the server wrote, and the fill is that seed's inverse surface in each mode, neither the
  baseline's nor another role's. A section the page builds itself,
  `new Theme(MaterialTheme.FromSeed(other), child)`, draws the other seed's roles there as on the
  server: with Material shipped as an assembly this built with no diagnostic and named a class the
  browser never had
- [x] 5.5 An app that reads nothing of the package pays nothing. The referenced-projects harness
  builds an app that references Material and names none of its types, and the build writes no module
  of Material (the count is exact). With one role read it writes one, `MaterialColorRoles`.
  `ServedRuntimeBudgetTests` moves by nothing for this group
- [x] 5.6 The consumer's path, as the wiki's BuildFlow page gives it ("Consuming an unreleased SDK
  from local packages"): the SDK and `eQuantic.UI.Material` packed to a local feed, and an app outside
  the tree that restores them, with one `PackageReference` and `UseTheme(MaterialTheme.FromSeed(…))`,
  and a page that reads a role. The package holds `tools/source/EqSourceLibrary.marker`, the app's
  `obj/…/equantic.projects.txt` lists it, and the page is driven in a browser in light, in dark and
  with the system's contrast raised, the fill read from the computed style after hydration
- [x] 5.7 The documents this group moves: `src/eQuantic.UI.Material/README.md` says the package
  carries its sources and why; the wiki's PackageArchitecture page names Material beside the formulas
  under "A source library" and says the pack step is this repository's own until #1046's slice ships
  it to every author (in every language the page is written in, on the wiki branch of 6.3).
  `./scripts/public-api.sh update` shows nothing for this group
- [x] 5.8 **Check:** 5.1 to 5.5 pass, and each fails as it should with the marker taken away: 5.1's
  theory no longer finds Material, the read of 5.4 and of 5.5 is refused with EQ2020, 5.4's section
  names a class no module defines, and 5.6's app does not build. With the "no twin" refusal taken out
  of `ThemeValueReadStrategy`, 5.2's package with no sources builds and its test fails

## 6. The sample, the surface and the documents

- [x] 6.1 A sample's theme carries a record of its own (two colours with dark and More legs, one type
  style with a face) and one screen reads it: `samples/DefaultUIDashboard` on the web and
  `samples/PhotonDesktop` on Photon. If the screen is one `assets/readme/captures.json` names, its
  picture is taken again
  **The README pictures:** `captures.json` names both samples' `Program.cs`, so its hashes moved. Every picture those files reach was taken again with `./scripts/capture-readme.sh web desktop` and looked at: each is pixel-identical to the committed one (the record is drawn on `/colors` and in the Custom layout section, which no picture shows), so no PNG changed and only the two hashes were recorded.
- [x] 6.2 `./scripts/public-api.sh update`, and the diff read: `ThemeValues`, `IAppTheme.Values`,
  `Value<T>`, `MaterialColorRoles`, and the one `*REMOVED*` line of `With`'s old signature
- [x] 6.3 The wiki's DesignSystem page in every language it is written in, on a wiki branch named as
  this pull request's, under the version mark of the release it ships in; its Upgrading page; one
  entry under `docs/ledger/` citing #2464; the first row of section 6 of the plan marked delivered
- [x] 6.4 `docs/FLUTTER-PARITY.md` gains the `ThemeExtension` row (`FlutterParityPinTests`)
- [x] 6.5 **Check:** both samples built and driven: the dashboard in a browser, in light and in dark
  and with the system's contrast raised, reading the record's colours from the page's computed style;
  the desktop sample in a window, the same three
  **Done (2026-12-19/20):** in Chrome after hydration with no difference, `BrandInks`' ink and wash are #9A3A12/#FBECE2 light, #F4A278/#3B2115 dark, #5E1F04/#FFFAF6 light at more contrast, #FFD2BA/#1C0C05 dark at more contrast. In a desktop window photographed by its id, each swatch is nearest its own leg within 14 per channel: light and dark from `--Photon:Mode`, and with the system's Increase Contrast switched on by a person, the light window draws the ink's More leg #5E1F04 (12,612 px) and no pixel of the standard #9A3A12, and the dark window draws #FFD2BA and #1C0C05 and no pixel of #F4A278.

## 7. Proof and archive

- [x] 7.1 The full local suites and `TestRuntime` pass through `scripts/one-build-at-a-time.py` **Done (prover):** Compiler 3,254, Web 2,713, Conformance 9,019, Server 813, Design 108, Native.Engine 6,002 (three Mac real-window tests time out with the screen locked, on code this branch does not touch), TestRuntime 4,560; then Compiler 3,255, Conformance 9,019 and TestRuntime 4,561 after the gap tests.
- [x] 7.2 `./scripts/check-openspec.sh`, then `openspec archive a-theme-carries-values-of-its-own --yes`
