# Tasks

The order is the vocabulary with its twin, then how a token crosses, then the Android shell, then the proof on each target, then the samples' brand and the documentation. Every group ends with the check that proves it against the real thing, and every fix is proved both ways as `docs/PROVING.md` says: the test fails without the change and with the most plausible wrong one, which each check names. A build or a suite runs through the host's lock, `python3 scripts/one-build-at-a-time.py -- <command>`.

## 0. Before any code

- [x] 0.1 Bring the branch up to `main` (`git fetch origin main && git merge origin/main`) and build. The change was designed at `e4d1ea181`.
- [x] 0.2 Count the start again on the merged tree with the commands of design.md, "The start, measured", and correct a number that moved: the files that name `ContrastLevel`, the calls of `Resolve` that pass a contrast, the three places a token is derived leg by leg, the three writers that ask `DiffersAtMore`, and that `src/eQuantic.UI.Material` still states no pair above Standard.
- [x] 0.3 Read the rules of the areas reached: `.github/instructions/vocabulary.instructions.md`, `runtime.instructions.md` and `native.instructions.md`.

## 1. The vocabulary

- [x] 1.1 `ContrastLevel.Medium = 2`, appended after `More`. The type's documentation says which setting selects each level on each target, and that the numbers are the order the levels arrived in, never an order of contrast.
- [x] 1.2 `ColorToken` states a pair at each level (design.md, decision 2): `WithMedium(Color light, Color dark)`; `MediumLight` and `MediumDark`; a pair is kept as stated, both legs, a leg equal to its Standard one included, so the store that dropped such a leg goes. `MoreLight` and `MoreDark` answer the Medium pair when no More pair is stated, and the Medium ones the More pair. `Resolve` stays one switch, over the two modes and the three levels.
- [x] 1.3 `DiffersAtMedium`: whether either Medium leg differs from its More one. Declare `MediumLight`, `MediumDark` and `DiffersAtMedium` after `DiffersAtMore`: the record's printed form lists members in the order declared, and the twin prints the same text.
- [x] 1.4 Equality (decision 3): `Equals(ColorToken)` and `GetHashCode` of the type's own, over the six legs it answers. The public signatures are the ones `PublicAPI.Shipped.txt` already declares.
- [x] 1.5 One internal constructor from six legs, which states the fewest pairs that answer them (decision 4). `WithOpacity` and `MidpointWith` call it, each mapping every leg.
- [x] 1.6 `ReferenceTones.Derive` derives all six legs through it, each against the surface's leg at the same level, and its kept derivations compare the hues and the surface as tokens compare.
- [x] 1.7 Tests, in the suite that holds the token's today: every scenario of "A token states a pair at each level", of "Two tokens are equal when they paint the same" and of "A token derived from another keeps every level" in `specs/design-system/spec.md`. The derived one finds every public member of `ColorToken` that answers a `ColorToken` by reflection and reads it on a token whose six legs are six colours.
- [x] 1.8 `DesignTokenTests` and `DesignTokenApcaTests` run at `Medium` with the floors of `More`. `HandoffTokenPinTests` fails when a token of `PhotonTheme` has a Medium pair that is not its More pair, saying the handoff defines no middle level.
- [x] 1.9 `EnumValueAbiTests`: regenerate its baseline with `EQ_UPDATE_ENUM_VALUES=1`. Read the diff: one line appended, `ContrastLevel.Medium = 2`, and no line changed.
- [x] 1.10 `./scripts/public-api.sh update` for `eQuantic.UI.Primitives`. Read the diff: `ContrastLevel.Medium`, `ColorToken.WithMedium`, `.MediumLight.get`, `.MediumDark.get` and `.DiffersAtMedium.get`, and no `*REMOVED*` line.
- [x] 1.11 What the larger token costs: time the first frame of the desktop sample's gallery through `PhotonTester`, before and after, and write both numbers into design.md, "Measured". The suites' performance gates (`CodeEditorPerfTests`, the spreadsheet's) stay green.
- [x] 1.12 Check: `dotnet test tests/eQuantic.UI.Web.Tests` and `tests/eQuantic.UI.Native.Engine.Tests`. The A/B, each in a disposable worktree: with the leg-by-leg drop kept, "A More leg stated equal to its Standard one" fails; with `WithMore` stating both upper levels, "Either order" fails; with Medium answering Standard when unstated, "A token that states only More" fails; with a derived token built from four legs, the reflection test fails naming `WithOpacity`.

## 2. The runtime's twin, in the same commit as group 1

- [x] 2.1 `shared/value-types.ts`, `ColorToken` (decision 6): the stated pairs, `mediumLight`, `mediumDark`, `differsAtMedium`, `withMedium`, `resolve` over the three levels, `equals` and `getHashCode` over the six legs, the one function that builds a token from six legs, and the printed form with the three new members at its end. `$primary` gains `mediumLight` and `mediumDark`. `shared/nodes.ts`: the three members on the token's interface.
- [x] 2.2 `shared/reference-tones.ts`: six legs, and `sameToken` over six.
- [x] 2.3 `shared/enums.generated.ts`: regenerated by its generator in `eQuantic.UI.Web.Build`, never by hand. Its diff is `'medium'` joining `ContrastLevelValue`.
- [x] 2.4 `shared/lowering/styles.ts`, `shared/css-values.ts` and `shared/style-atomizer.ts` read the Standard and the More pair only, and are left as they are: a vitest case holds that a token with a Medium pair of its own lowers to the text it lowers to without it.
- [x] 2.5 `ColorTokenMembersConformanceTests`: its tokens gain one that states both pairs, one that states only Medium, one that steps up at More alone and one whose More pair is back at Standard; its reading of a token writes six legs and both flags; its copy restates both pairs. The members and the levels are found by reflection as before.
- [x] 2.6 Vitest specs beside the twin: either order, both fallbacks, equality, and what `toJSON` writes for each of the six shapes of design.md, "Measured", 5.
- [x] 2.7 Check: `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, and the conformance suite executed on both sides (`dotnet test tests/eQuantic.UI.Conformance.Tests --filter ColorToken`). The A/B: with the twin still dropping a leg equal to its Standard one, the conformance diverges on the token whose More light leg is its Standard one, naming `MoreLight` and `Resolve`.

## 3. How a token crosses

One list of the six shapes, shared by the tests of the three writers.

- [x] 3.1 `EqJson`'s `ColorTokenConverter` (decision 5): the More pair is written when `DiffersAtMore || DiffersAtMedium`, the Medium pair when `DiffersAtMedium`, as `mediumLight` and `mediumDark`. Reading states each pair it finds; a leg missing from a pair that is present is the leg the token answers without it.
- [x] 3.2 `ThemeBridge.Token`: two, four or six colours, the Medium pair last. `shared/theme-bridge.ts` reads the length, and its tuple type says the three.
- [x] 3.3 `DesignSystemTsGenerator.Token`: `.withMedium(…)` after `.withMore(…)`, by the same rule.
- [x] 3.4 Tests: each of the six shapes through each writer and back, equal to what was written, with only the last three carrying a Medium pair; `PhotonTheme`'s JSON (`ThemeBridgeTests`) and `design-system.generated.ts` byte for byte what they were; `theme-values.fixture.json` and `style-coverage.fixture.json` untouched; a record of a theme whose token states both pairs crosses (`ThemeValuesShellTests`, `ThemeValuesConformanceTests`) and answers `Resolve` at `Medium` in the browser as .NET does.
- [x] 3.5 Check: the conformance suite on both sides, and a served page whose theme carries such a record hydrated in a browser with no class of the token's changing (the symptom #2464 met when a token crossed in another shape). The A/B: a writer that writes the Medium pair only when it differs from Standard loses the token that steps up at More alone, and its round trip fails.

## 4. Android

- [x] 4.1 The mapping (decision 7), one function in `eQuantic.UI.Native.Components`, in a file of its own beside `SystemSettingsFollower`: Material's contrast, a number from -1 to 1, to a level. `More` from 2/3, `Medium` from 1/3, `Standard` below and for a number that is not one. Its documentation names Material Components' `ColorContrast` as the rule it transcribes, and says where Android's own settings code differs.
- [x] 4.2 `PhotonActivity.Contrast()` hands it `UiModeManager.Contrast` from Android 14, and states `Standard` before it. The listener and its removal stay as they are. The shell writes its settings to its log when it builds its host, as the iOS and macOS shells do (`settings at start`): a change of this setting rebuilds the activity, so that line is what a check on a device reads.
- [x] 4.3 Tests in `tests/eQuantic.UI.Native.Engine.Tests`: the scenarios of `specs/system-settings/spec.md` that need no device (0, 0.5 and 1; 0.3, 1/3, 0.6 and 2/3; -1).
- [x] 4.4 `./scripts/public-api.sh update` for `eQuantic.UI.Native.Components` if the function is public. Read the diff.
- [x] 4.5 Check, Android emulator on API 34 or later, with the Wallet: write the system's contrast setting (`contrast_level`, the one #499's design wrote on its emulator) at 0.5, start the app and read the host's settings from its log, then at 1.0 and at 0. Expect `Contrast = Medium`, `More`, `Standard`. Write what was read into design.md, "Measured". The A/B: with `> 0` kept, the run at 0.5 logs `More`. The activity is rebuilt by a change of this setting, as #499's design measured; that is not this change's to settle.

## 5. Every level reaches paint

No production code is expected here: Photon and the web already paint through `Resolve`. A test of this group that fails is a site design.md did not find, and it is fixed where it is.

- [x] 5.1 `TheHostPaintsTheContrastLevelTests`: one tree, filled by a token whose six legs are six colours, drawn in each mode at every member of `ContrastLevel` (`Enum.GetValues`), each frame painting the leg of its mode and level; `PhotonTheme`'s dark Primary at `Medium` paints `#AED5FE`; a change of the level alone asks for a frame and builds no component.
- [x] 5.2 `PhotonTester`: a case drawn with `contrast: ContrastLevel.Medium`, and the parameter's documentation names the three.
- [x] 5.3 The web, `ContrastLevelStylesheetTests`: a theme whose Border states a Medium pair and a More pair writes the stylesheet and the page of the same theme with the Medium pair left out; an app's token that states only Medium is written behind the two toggles with its Medium pair as the one painted under `prefers-contrast: more`. The same two cases for the runtime's lowering, in vitest.
- [x] 5.4 Email: a token with a pair at each level is written in its Standard light leg.
- [x] 5.5 Check: `tests/e2e/tests/contrast.spec.ts` in Chromium, unchanged and green, and the two suites of 5.1 and 5.3. The A/B: with `Resolve` missing its Medium arm, 5.1 fails at `Medium` naming the level; with the stylesheet writing a block for Medium, 5.3 fails on the stylesheet's text.

## 6. The samples' brand

- [x] 6.1 `samples/DefaultUIDashboard/Screens/BrandInks.cs`: `Ink` and `Wash` state a Medium pair between their Standard and More ones, so each has six legs that differ. Its documentation says six where it says four.
- [x] 6.2 The tests that pin the brand (search `BrandInks` under `tests/`): the theme's JSON of both samples carries the Medium pair, and the specimen drawn through `PhotonTester` at `Medium` paints it.
- [x] 6.3 Check: `dotnet build samples/DefaultUIDashboard` and `samples/PhotonDesktop`; the dashboard's colour screen, which draws the brand's specimen, in a browser at the standard and the raised contrast, painted as it was; `ReadmeCapturesTests` green, or the picture it names taken again as the Workflow says.

## 7. Documentation, in the same pull request

- [x] 7.1 The wiki, on a branch of the wiki repository named `feat/a-token-steps-up-at-each-contrast-level`, in English, Portuguese, Spanish, French and German: `DesignSystem`, the contrast levels (the three levels, `WithMedium`, what a token answers at a level it does not state, which setting selects which level on each target, and that a browser reports no middle level), under the version mark of the release it ships in; `Testing`, where it lists the levels the tester draws at.
- [x] 7.2 One entry for the ledger, a file of its own under `docs/ledger/`, dated, citing #2480.
- [x] 7.3 `docs/FLUTTER-PARITY.md`, the `MediaQueryData` row: `highContrast` against three levels. `docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`: slice 9 as built (the M6 row of section 5 says a third toggle, and the web writes none; the fidelity ladder gains Chromium's reading of Android's setting; the estimate), and G7's row.
- [x] 7.4 The company site (`../equantic-web`): searched for what it says of contrast levels. It says nothing (the only hit, `SiteBrand.cs`, is a palette ratio), so no pull request there.

## 8. Before the pull request

- [x] 8.1 The full local suites, through the lock: `dotnet test`, the runtime's (`-t:TestRuntime`), the conformance suite whole, and `tests/e2e`. Run whole on this branch, on 2026-12-21: the engine's (6,123), the conformance suite (9,019), the runtime's (5,025), email's (125) and `Native.Testing`'s (23). Run by filter over what the change touches: `Web.Tests` and `Server.Tests`, after a whole run of each whose one failure was fixed. Of `tests/e2e`, `contrast.spec.ts` alone. CI runs the rest.
- [x] 8.2 `./scripts/check-openspec.sh`, then `openspec archive a-token-steps-up-at-each-contrast-level --yes`, and `./scripts/check-openspec.sh` again on the archived tree.
- [x] 8.3 Review the whole diff (`/code-review high`), fix what it finds, and open the pull request: `✨ feat: a token steps up at each contrast level its language defines`, `Closes #2480`.
