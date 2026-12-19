# Tasks

The order is the dependency: the vocabulary first, then the wire with its twin in the same step,
then eqc, then the language and the sample that prove it. Each group ends with the check that proves
it against the real thing.

## 0. Against main, and #2467

- [ ] 0.1 Merge `origin/main` into the branch before the first commit and whenever main moves. #2467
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
- [ ] 1.7 **Check:** `python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Native.Engine.Tests`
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
- [ ] 4.4 **Check:** a component that reads `context.Theme.Value<MaterialColorRoles>().InverseSurface`
  draws it under `MaterialTheme.FromSeed(…)` on the web (the served HTML and the hydrated page) and
  on Photon, and under `PhotonTheme` fails with the message naming `MaterialColorRoles` and
  `PhotonTheme`. The Photon half is `MaterialPublishesItsRolesTests`; the web half waits for eqc's lowering
  (group 3)

## 5. The sample, the surface and the documents

- [ ] 5.1 A sample's theme carries a record of its own (two colours with dark and More legs, one type
  style with a face) and one screen reads it: `samples/DefaultUIDashboard` on the web and
  `samples/PhotonDesktop` on Photon. If the screen is one `assets/readme/captures.json` names, its
  picture is taken again
- [ ] 5.2 `./scripts/public-api.sh update`, and the diff read: `ThemeValues`, `IAppTheme.Values`,
  `Value<T>`, `MaterialColorRoles`, and the one `*REMOVED*` line of `With`'s old signature
- [ ] 5.3 The wiki's DesignSystem page in every language it is written in, on a wiki branch named as
  this pull request's, under the version mark of the release it ships in; its Upgrading page; one
  entry under `docs/ledger/` citing #2464; the first row of section 6 of the plan marked delivered
- [ ] 5.4 `docs/FLUTTER-PARITY.md` gains the `ThemeExtension` row (`FlutterParityPinTests`)
- [ ] 5.5 **Check:** both samples built and driven: the dashboard in a browser, in light and in dark
  and with the system's contrast raised, reading the record's colours from the page's computed style;
  the desktop sample in a window, the same three

## 6. Proof and archive

- [ ] 6.1 The full local suites and `TestRuntime` pass through `scripts/one-build-at-a-time.py`
- [ ] 6.2 `./scripts/check-openspec.sh`, then `openspec archive a-theme-carries-values-of-its-own --yes`
