# Tasks

The order is the measurements, the vocabulary with its twins, Photon's engine, each shell, the web with its twin, the shipped themes and the handoff, then the goldens and the documentation. Every group ends with the check that proves it against the real thing, and every change is proved both ways as `docs/PROVING.md` says: the test fails without the change and with the most plausible wrong one, and a claim about what .NET does is measured and its digits written where the claim is.

The rules of each area are `.github/instructions/vocabulary.instructions.md` (groups 1, 2 and 6), `compiler.instructions.md` (group 2), `native.instructions.md` (groups 3 and 4) and `runtime.instructions.md` (group 5).

## 0. Before any code

- [x] 0.1 Bring the branch up to `main` (`git fetch origin main && git merge origin/main`). If #2467 (spacing) has merged, it touched `IAppTheme`, `ThemeBridge` and `theme-slots.ts`: keep both sides, and build after the merge.
- [x] 0.2 Count the start again on the merged tree and correct design.md's table where a line moved: `git grep -n "MaxScale\|maxScale" -- src tests samples`, `git grep -n "ScaledSize\|ScaledLineHeight" -- src`, `git grep -n "\.TypeScale" -- src/eQuantic.UI.Components src/eQuantic.UI.Charts`, and the two `fence #343` lines of `tests/eQuantic.UI.Web.Tests/Coverage/style-coverage.web.baseline.txt`.

## 1. The vocabulary

- [x] 1.1 `TypeScalingKind` (`Platform = 0`, `Linear = 1`, `Stops = 2`), `TypeStop` and `TypeScaling`, one file each in `eQuantic.UI.Primitives/Theme`, as design.md D1 states them: `default(TypeScaling)` is `Platform`, `Fixed` is `Linear(0, 1)`, `Linear` and `Stops` refuse what the `typography` delta lists, and two scalings with the same table are equal (the table compares by its stops, as `FontFamily` compares its files).
- [x] 1.2 `TypeScale`, one file: a sealed record, `None`, `Proportional(factor)`, `OfPlatform(factor, size)`, `Factor` and `SizeOf(size)`; a factor that is not a finite number above 0 is refused; equality is the factor and the function.
- [x] 1.3 `TypeStyle`: `Scaling` stands where `MaxScale` stood and `MaxScale` goes; `OfSize`'s last parameter is `TypeScaling scaling`, with no default since the pre-ship review; `WithStops(…)` builds a style from its table; the constructor refuses a table whose stop at 1 is not the style's size and line box; `WithSize` scales a table; `WithFluidSize` refuses a style that grows by stops.
- [x] 1.4 The resolution: `ScaledSize(TypeScale)`, `ScaledLineHeight(TypeScale)` and `ScaledTracking(TypeScale)` over one private function, by design.md D2's table, with no rounding to a step. `AtWindow(windowWidth, scale)` by D6, answering a style whose scaling is `Fixed`.
- [x] 1.5 `SystemSettings.TypeScale` and `ComponentContext.TypeScale` are a `TypeScale`. The context's constructor takes `TypeScale? typeScale = null`, null being `TypeScale.None`. `BuildOwner.FrameValuesDiffer` compares the value.
- [x] 1.6 Tests, with every number measured on .NET and written into the spec's scenario where it differs in its last digit: the handoff's ten roles at factors of 1, 1.3, 2 and 3; Apple's Body, Large Title and Caption 2 by stops at all twelve factors, each size and line box exact (`n / 17f` as the factor); between two stops and past both ends; a platform function that answers Android's 1.3 table (14 → 18.8, 45 → 45) with the line box at its ratio; a fluid heading at 1.5 at three windows; every refusal, by its message. `EnumValueAbiTests` gains `TypeScalingKind`.
- [x] 1.7 Every construction of a `TypeStyle` in `src`, `tests` and `samples` states a scaling: `1.3f` becomes `TypeScaling.Linear(1, 1.3f)` wherever the behaviour must not move in this task (the shipped themes change in group 6). `Markdown`'s code style takes its prose's scaling through `WithSize`. `BarChart`'s two products of a line height by the factor become `ScaledLineHeight(context.TypeScale)`.
- [x] 1.8 `PublicAPI.Unshipped.txt` of `eQuantic.UI.Primitives`: read the diff. It is the four new types, and a `*REMOVED*` line for `MaxScale`, the constructor, `Deconstruct`, `OfSize`, the two `Scaled…(float)`, `AtWindow(float)` and the two `float` type scales, each beside the line that replaces it.
- [x] 1.9 Check: `dotnet test tests/eQuantic.UI.Web.Tests` and the vocabulary's own suites. The A/B: with the resolution left as `Size × min(factor, ceiling)`, the stops' test and the platform function's test fail; with the 0.5dp step put back, the 36.55dp scenario fails.

## 2. The twins, and eqc

- [x] 2.1 `value-types.ts`: `TypeScaling`, `TypeStop` and `TypeScale` as C# has them, the same refusals in the same words, `TypeStyle` without `maxScale`, and the three `scaled…` functions in single precision (`Math.fround` at each operation, as `withFluidSize` does). `type-style.spec.ts` is rewritten from numbers measured on .NET in 1.6.
- [x] 2.2 `nodes.ts`, `component-boundary.ts`, `core/types.ts` and `photon-context.ts`: a context's `typeScale` is a `TypeScale`; `measurePhotonText` sizes its canvas font by `scaledSize(scale)`, never by a product.
- [x] 2.3 The theme's wire: `ThemeBridge.TypeStyleJson` writes a style's scaling as its fifth value (`0`, `[growth, ceiling]` with `null` for no ceiling, or the list of stops), and `theme-bridge.ts` and `theme-slots.ts` read it. `ThemeBridgeTests` pins the three forms.
- [x] 2.4 `DesignSystemTsGenerator` writes each role's scaling, and the generated design system is regenerated.
- [x] 2.5 eqc: the three types are vocabulary values with a twin, so `TypeScaling.Linear(1, 1.3f)`, `new TypeStop(…)` and a read of `context.TypeScale.Factor` cross as written. The transpiled components are regenerated (`EQ_UPDATE_TRANSPILED=1`); the diff is the scaling's argument and nothing else.
- [x] 2.6 The fixtures that carried `maxScale` (`style-coverage.fixture.json`, `theme-values.fixture.json`) are regenerated by their own writers, never by hand.
- [x] 2.7 Check: `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`, and the conformance suite executed on both sides (`dotnet test tests/eQuantic.UI.Conformance.Tests`), with one new case per form that builds the style in a component and prints the three scaled values at four factors: .NET's answer and the browser's are the same text.
  - 2026-12-22, on `main` as released in 0.3.0-preview.2: 5,294 runtime specs and the 21 conformance cases of the change pass.

## 3. Photon's engine

- [x] 3.1 `ITextMeasurer.Measure`, `ITextRasterizer.Rasterize`, `LayoutContext`, `MotionScope`, `TextRasterCache`'s key and `PhotonRealizer` carry a `TypeScale` where they carried a `float`. `ApproximateTextMeasurer` reads the tracking through `ScaledTracking`.
- [x] 3.2 `MeasureVisitor`, `EmitVisitor` and `PhotonHost`'s two text paths call `AtWindow(windowWidth, scale)`, so a fluid size grows at its ends and is not grown again by the text service.
- [x] 3.3 `PhotonTester` keeps `typeScale` and gains `platformTypeSize`. `SystemSettingsFollower` compares the value.
- [x] 3.4 Tests through `PhotonTester`: a `Text` in a role that grows by stops is laid out at the stop's size in the stop's line box; with a platform function, a `Platform` role is laid out at the function's answer and a `Linear` one ignores it; two frames at equal type scales raster nothing twice.
- [x] 3.5 Check: `python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Native.Engine.Tests`. Every golden that moved is looked at: a size that changed at a factor of 1 was off the 0.5dp step (design.md, Risks), and anything else is a defect.
  - 2026-12-22: the whole native suite, 6,326 passed and one time-bound test that passes alone. No golden of `main` moved; the four new ones are the type specimen, looked at.

## 4. The shells

- [x] 4.1 **Measure first, iOS simulator** (done: design.md, "Measured while building") (the design could not: `xcrun simctl` did not answer). At each of the twelve content sizes (`xcrun simctl ui <device> content_size <size>`), log `UIFontMetrics.DefaultMetrics.GetScaledValue(x, traits)` for 11, 12, 14, 17, 22, 28 and 34 beside `x` times the Body ratio. Write the table into design.md, D4. If the two are the same at every size, say so there: the shell still hands the platform's function.
- [x] 4.2 **Measure first, Android emulator**, API 34 or later and one below it: log `TypedValue.ApplyDimension(ComplexUnitType.Sp, x, metrics) / metrics.Density` for 11, 14, 16, 22, 28 and 45 at font scales of 1, 1.3 and 2 (`adb shell settings put system font_scale <n>`), and compare with design.md's table. Write what the device answered.
- [x] 4.3 Android: `PhotonActivity` builds `TypeScale.OfPlatform(fontScale, platformSize)` with a function it keeps in a field, which reads the activity's `Resources.DisplayMetrics` at each call.
- [x] 4.4 iOS: `PhotonViewController` computes the Body ratio in single precision and builds `TypeScale.OfPlatform(ratio, size => UIFontMetrics.DefaultMetrics.GetScaledValue(size, traits))` from the traits it read.
- [x] 4.5 Windows and macOS state `TypeScale.Proportional(…)` of the factor each already read. The app icon's rasterizer and the design host state `TypeScale.None`.
- [x] 4.6 Check, on each platform: the Wallet sample with one screen in `MaterialTheme`. Android at a font scale of 2: a BodyM text is laid out at the size 4.2 measured for 14, and the screen keeps its state when the scale changes while the app is in front. iOS at `accessibility-extra-extra-extra-large`: a `Platform` text of 17 is at the size 4.1 measured. Windows on the runner and macOS on this machine: the suites, and a window at a text scale of 1.5 (Windows) through the tester. The A/B on Android: with `TypeScale.Proportional(fontScale)`, the BodyM text is 28dp at a scale of 2 and the check fails.
  - 2026-12-22: Android and iOS driven, each beside its wrong version (design.md, "The Wallet sample on the two phones"): 26 and 28 on Android, 48 and 53 on iOS. No physical device. Windows' suite runs in the pull request's own CI; a Windows window at 1.5 was not driven.

## 5. The web

- [x] 5.1 **Measure first, Safari on an iOS simulator** (design.md D5). A page whose root is set in `font: -apple-system-body`: read the root's computed font size and `1rem` at each of the twelve content sizes. Then the same with the keyword on `body` and `--eq-rem` a registered `<length>` computed there, and read whether the root stays at 16px. Find the test that holds on iOS and not on macOS Safari. Write the three answers into design.md. If `1rem` follows: write the rule, add its scenario to the `typography` delta ("Safari on iOS at a larger text size"), and name the element that carries the keyword. If it does not: write the fidelity ladder's entry in design.md and the plan (section 5), with the measurement.
- [x] 5.2 One description of a size's expression, written by `TokenCss` and by its twin: `FontSize`, `LineHeight` and `LetterSpacing` by design.md D5, numbers to six decimals, a growth of 0 as today's `px`. The fluid form by D6.
- [x] 5.3 `ThemeStylesheet` declares `--eq-rem: 1rem` on the root and writes each role's class from 5.2. The text lowering writes an override and a run's size from 5.2, on the server and in `lowering/text.ts`; the run's hand-written 0.5 step goes from both. A host that lowers at a stated scale (`MarkupHost(typeScale:)`, `WebRealizer.Lower`) writes `--eq-rem` on its root.
- [x] 5.4 The app shell (`Templates/app-shell.html`) gains `<meta name="text-scale" content="scale">` before the viewport tag. The email's document does not.
- [x] 5.5 The frame: `utils/type-scale.ts`, a leaf, with the probe, its `ResizeObserver` and `settleTypeScale(render)`, called by the boot beside `settleReducedMotion`; `type-scale-guard.spec.ts` reads the runtime's source and the boot's for a second read of the root's font size or of `--eq-rem`. A hydration test states the browser's default font size and reads the settle.
- [ ] 5.6 **Measure, Chrome 146 or later on an Android emulator**: a served page at a system font scale of 1 and of 1.3, with and without the tag. Record the root's computed font size in each of the four, in design.md.
  - Not measured on 146: the emulator here carries Chrome 134, which ignores the tag. What the four runs recorded there is in design.md.
- [x] 5.7 The coverage baselines: `style-coverage.web.baseline.txt` loses its two `fence #343` lines, since `TypeStyle.Scaling` now reaches the web. The baselines only shrink: the update (`EQ_UPDATE_STYLE_COVERAGE=1`) drops the lines that no longer occur and writes none, so the email's two lines and the run's are written by hand under the member's new name, each with the reason it had. The diff is those lines.
- [x] 5.8 Tests: the string of each form on the server and in vitest, equal byte for byte; the hydration of a page whose theme states Apple's Body by stops, with no divergence; `EmailRendererTests` holds `17px` and no `var(`.
  - The strings: `TypeCssTests` and `type-css.spec.ts`. The hydration: `TypeScalingHydrationTests`. The email: `EmailRealizerTests`.
- [x] 5.9 Check, in the goldens' Chrome, with the browser's own default font size set (the browser's preference, never the page's root, and never `--eq-rem`; name in design.md how the step sets it): the computed `font-size` and `line-height` of every role of `PhotonTheme`, of `MaterialTheme` and of a test theme that states Apple's eleven styles, at 16px, 20.8px and 49.88px (16 × 53/17), against `TypeStyle.ScaledSize` and `ScaledLineHeight` at the same factors, within 0.01px. The A/B: with a role's ceiling left out of its `clamp()`, Display fails at 32px; with one ramp's slope rounded to two decimals, Large Title fails at `AX3`.

- [x] 5.10 The review of the whole branch: a style's numbers cross to the browser with every digit, a growing one's included (`ThemeBridge`, `DesignSystemTsGenerator`); a `VisualNodeComponent` builds its components at the text size it states, with a theme or without, and reads a stated 1 as none; an argument its own type refuses answers 400, as the endpoint's contract says of a malformed one. Each has a test that fails without it.

## 6. The shipped themes, and the handoff

- [x] 6.1 `docs/design/tokens.json`: each role carries `growth` and `clamp` where it carried `maxScale`, with the handoff's formula; `proposals.json`'s `typeScaling` keeps `modeSwitchFrom` alone, as #2479's. `docs/design/README.md` records that scaled sizes are not held to a 0.5dp step, and why (design.md D2).
- [x] 6.2 `PhotonTheme.Type` states `TypeScaling.Linear(growth, ceiling)` per role, by design.md D7. `HandoffTokenPinTests` reads `growth` and `clamp` per role, and `DesignTokenTests` the same.
- [x] 6.3 `MaterialTheme.Type` states `TypeScaling.Platform` for every role.
- [x] 6.4 Check: `HandoffTokenPinTests` fails with Display's growth set to 0.5, naming the role and both values; the handoff's "largest size" column (39.1, 39.2, 32, 24, 34, 30, 26, 24, 22, 14) is asserted at a factor of 2; the dashboard sample at 130% in a browser and in `samples/PhotonDesktop` through the tester, looked at.

## 7. The goldens, and the two targets held together

- [x] 7.1 One screen, the catalog's type specimen, at factors of 1, 1.3 and 53/17, on Photon (`PhotonTester`) and on the web (the goldens' step of 5.9), under `PhotonTheme`. Six goldens, each looked at.
- [x] 7.2 The same screen under the test theme that states Apple's styles by stops, at 53/17 on both targets: each text measured, on both, at its table's size.
- [x] 7.3 A cross-pin: for every role of the two shipped themes at the three factors, Photon's laid-out line box and the web's computed one agree within 0.01.
- [x] 7.4 Check: the full local suites before the pull request (`python3 scripts/one-build-at-a-time.py -- dotnet test`, the runtime's `TestRuntime`, the conformance suite whole).
  - 2026-12-22: the native suite whole and the runtime specs whole here, with the web, server and conformance tests of the change. The other suites run whole on Linux and Windows in the pull request's own CI.

## 8. Documentation, and the change's own record

- [x] 8.1 The wiki, on a branch of the wiki repository named as this one, in English, Portuguese, Spanish, French and German: `DesignSystem` (how a role states its growth, the three forms, Apple's Body as the worked example of stops), `Photon` and `PhotonInternals` (the type scale as a value, what each shell hands), and the page that documents `ComponentContext` (`TypeScale.Factor`). Under the version mark of the release it ships in.
- [x] 8.2 The wiki's `Upgrading` page, in each language: the two lines of the proposal's "What breaks" that an app meets (`MaxScale`, and `context.TypeScale.Factor`).
- [x] 8.3 `docs/FLUTTER-PARITY.md`: the row for `MediaQueryData`'s `textScaler` names `TypeScale` and `TypeScaling`, and what each does that the other does not.
- [x] 8.4 The plan (`docs/design-systems/2450-…md`): slice 7's row and text as delivered, G6 closed, G16 with its own slice, section 5's ladder corrected by 5.1's answer, and the sources read on 2026-12-20 added.
- [x] 8.5 One ledger entry, a file of its own under `docs/ledger/`, citing #343.
- [x] 8.6 The company site (`../equantic-web`): search it for what it says of text size, Dynamic Type and accessibility, and open its own pull request where a sentence no longer holds.
  - 2026-12-22, `equantic-web` at `bb30914`: the site's source says nothing of text size, Dynamic Type or font scale. Its next bump owes the new shape in its own code: 471 `new TypeStyle(…)` calls in 69 files, `x` written `TypeScaling.Linear(1, x)`.
- [x] 8.7 `./scripts/check-openspec.sh`, then `openspec archive type-grows-per-role-on-the-themes-curve --yes` before the merge, and read the four specs it wrote.
