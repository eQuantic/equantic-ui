# Tasks

The order is the vocabulary, then Photon's host, then each shell, then the web with its twin, then the testers and the sample. Every group ends with the check that proves it against the real thing, and every fix is proved both ways as `docs/PROVING.md` says: the test fails without the change and with the most plausible wrong one.

## 0. Before any code

- [x] 0.1 Bring the branch up to `main`: `git fetch origin main && git merge origin/main`. It was cut at `b24615a52`, and #2446, #2472 and #2474 changed `PhotonHost.cs` and the Windows `PhotonWindow.cs` since. Wait for #2505 to be on `main` first: it changes `dom/carry.ts` and `PhotonHost.Zones.cs`, which this change edits too. Build after the merge. **Done:** merged three times as main moved; the last at bc9f1e083.
- [x] 0.2 Count the start again on the merged tree, and correct design.md where a number moved: the reads of the media query (`rg "prefers-reduced-motion" src/eQuantic.UI.Runtime/src --glob '!*.spec.ts'`, five in three files), the host's three setters, `rg "new PhotonHost\(" tests src samples` and `rg "PhotonRealizer\.Realize\(" tests src`.

## 1. Measure each platform, before its shell is written

What the design read and could not drive. Each answer goes into design.md beside the claim it settles.

- [x] 1.1 iOS simulator: log the type scale the screen would read at each of the twelve content size categories (`xcrun simctl ui <device> content_size <size>`), and compare with Apple's Body table over 17. Confirm the trait registration is told of the content size from iOS 17, and the callback below it if a 15 or 16 runtime is installed.
- [x] 1.2 iOS simulator: turn Reduce Motion on and off in the simulator's Settings while the app is in front, and log the notification. `simctl ui` has no option for it; if a scripted way is found, record it for the check of group 4.
- [x] 1.3 Android emulator, API 34 or later: log `ValueAnimator.AreAnimatorsEnabled()` and the duration-scale listener while "Remove animations" is switched, while the developer option's animator scale goes to 0, and while battery saver turns on. Repeat the read on an image below API 33 with the content observer.
- [x] 1.4 Android emulator: change the system's font size with the app in the background, with and without `FontScale` among the launcher's declared changes, and record which run rebuilds the activity.
- [x] 1.5 Windows runner, by a throwaway workflow on a branch of its own: a window that logs every `WM_SETTINGCHANGE` and `WM_THEMECHANGED` it receives, while client-area animations and the high contrast feature are switched through `SystemParametersInfoW` with `SPIF_SENDCHANGE`. Record whether a test process's window receives the broadcast there. **Measured (runs 50484083481 and 50484513563):** with `SPIF_SENDCHANGE` alone the client-area animation's `WM_SETTINGCHANGE` never reached the test's window; written to the profile as Settings writes it (`SPIF_UPDATEINIFILE | SPIF_SENDCHANGE`) it did, and the high contrast feature arrived either way, through `WM_THEMECHANGED`.
- [x] 1.6 Windows runner: activate `Windows.UI.ViewManagement.UISettings` through its ABI and read `TextScaleFactor`. Record the value, and whether it follows the registry value Flutter reads when that value is written and restored, which would make the read's own test discriminate a wrong slot. **Measured:** `UISettings` activates on the runner and `TextScaleFactor` reads through slot 6 with its change registered (`OnWindows_TheTextScaleIsRead_AndItsChangeIsRegisteredFor`); moving the text size itself takes a person at a Windows machine, so the registry comparison was not run.

## 2. The vocabulary

- [x] 2.1 `SystemSettings` in `eQuantic.UI.Primitives`, one file: four `required` members, a type scale that refuses a value not above 0, no default and no factory.
- [x] 2.2 `ComponentContext.ReducedMotion`: a last constructor parameter `reducedMotion = false`, and the property, which a position reads from its owner's frame as it reads `Density`.
- [x] 2.3 `BuildOwner.FrameValuesDiffer` compares it.
- [x] 2.4 The twins, in the same commit: the runtime's `ComponentContext` (`shared/photon-context.ts`) and `RenderContext` (`core/types.ts`, required as `density` is), and the transpiled element engine regenerated (`EQ_UPDATE_TRANSPILED=1`), whose diff is the one comparison in `BuildOwner.ts`.
- [x] 2.5 Tests: a `SystemSettings` built without a member does not compile (a compilation in the test, asserting CS9035 and the member's name); a frame that hands the other answer builds the reader again, tells a stateful one through `OnDependenciesChanged` first, and leaves a component that read nothing; a reader under a `Theme` and under an `InFlow` reads the frame's answer.
- [x] 2.6 `PublicAPI.Unshipped.txt` of `eQuantic.UI.Primitives`. Read the diff: it is `SystemSettings`, the property and the constructor's new shape.
- [x] 2.7 Check: the element tree's suites on .NET and on the transpiled engine (`dotnet test tests/eQuantic.UI.Web.Tests`, `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`). The A/B: with `FrameValuesDiffer` left as it was, the reader's test fails on both engines. **Done (prover):** with `FrameValuesDiffer` left as it was, and with `|| now.ReducedMotion`, the reader's test fails on .NET and on the transpiled engine; passes with the fix.

## 3. Photon's host

- [x] 3.1 `PhotonHost`: the constructor takes `settings` where it took `mode`, and `typeScale` goes. `Settings` replaces `Mode`, `Contrast` and `ReducedMotion`: an equal record asks for nothing, a different one asks for a frame and no rebuild of every component. Every read inside the host (`Sorting`, `Zones`, the smooth scroll, the realize call) reads the record.
- [x] 3.2 `PhotonRealizer.Realize` takes `SystemSettings settings` where it took `mode` and `contrast`; `typeScale` and `reducedMotion` go.
- [x] 3.3 `LayoutContext` takes less motion in its constructor, where it makes the frame's `ComponentContext`, and its init-only `ReducedMotion` goes. A value set by an initializer would arrive after the context was made.
- [x] 3.4 `SystemSettingsFollower` in `eQuantic.UI.Native.Components`: keeps the last read of the system, lays over the host only what the system changed, and never the mode when the app fixed it.
- [x] 3.5 The tools state all four themselves: the app icon's rasterizer (`eQuantic.UI.Native.Build`) and the design host (`eQuantic.UI.Design.Photon`).
- [x] 3.6 The tests' call sites, mechanically: the native test project keeps its own named records (light, dark), so a site stays one token where it passed a mode. No such value is added to the vocabulary or to a shipped package.
- [x] 3.7 Tests, on every machine: the three scenarios of "A host draws at its settings" (a mode change wants a frame and builds no component, counted through the owner; an equal record wants none; less motion builds the reader and not its neighbour) and the three of the follower.
- [x] 3.8 `PublicAPI.Unshipped.txt` of `eQuantic.UI.Native.Components` and `eQuantic.UI.Native.Framework`, with a `*REMOVED*` line for each member that goes.
- [x] 3.9 Check: `python3 scripts/one-build-at-a-time.py -- dotnet test tests/eQuantic.UI.Native.Engine.Tests`, whole. The A/B for 3.1: a setter that calls `Invalidate()` fails the test that counts builds after a mode change; a setter that only stores fails the one that wants a frame. **Done (prover):** a setter calling `Invalidate()` fails 4 tests, one that only stores fails 4, dropping the equality guard fails `TheSameSettingsAgain_WantNoFrame`.

## 4. The shells

Each shell has one method that reads its four settings, called when the host is built and from each notification, which hands the read to the follower. No shell assigns a member of the host's settings anywhere else, but the app's `IThemeController`.

- [x] 4.1 `eQuantic.UI.Native.Shell.Apple`: `AppleAppearance.ReducedMotion()` beside `Contrast()`, from `NSWorkspace`.
- [x] 4.2 macOS: the window states all four when it builds its host, with a type scale of 1 and the reason beside it. Following is #1382, and the theme controller's hand writes `Settings with { Mode = … }`.
- [x] 4.3 iOS: the read (traits, `UIAccessibility.IsReduceMotionEnabled`, Body's two sizes); the registration gains the content size trait from iOS 17; an observer of the Reduce Motion status notification, held so it does not keep the controller alive and removed with it.
- [x] 4.4 Android: the read (`AreAnimatorsEnabled`, the configuration's font scale beside the two it has); the duration-scale listener from API 33, the content observer below it, both removed with the contrast listener; a fresh read in `OnResume` and in `OnConfigurationChanged`.
- [x] 4.5 `PhotonProgramGenerator`: `FontScale` among the launcher's `ConfigurationChanges`, with the comment's list of what the host follows. The generator's test pins the attribute.
- [x] 4.6 Windows: `WindowsSettings` reads the four (the mode's registry read moves in from `WindowsTheme`, which keeps the title bar); `Com` gains the activation of a WinRT class and the two members of `IUISettings2`, each slot spelled beside its call; `WM_SETTINGCHANGE` and `WM_THEMECHANGED` read all four again; the text scale's event posts to the window's thread. The title bar and the app's theme controller stay in step with the mode, as `FollowSystemTheme` kept them. The screenshot path (`WindowsPhotonRunner`) states all four too.
- [x] 4.7 Check, macOS: on this Mac, start `samples/PhotonDesktop` with Reduce Motion on and read the first build's answer from the log. **Done (2026-12-19):** with Reduce Motion switched on in System Settings by a person (macOS refuses a script that writes it), `--Photon:MaxFrames 30` logged `settings at start: SystemSettings { Mode = Dark, Contrast = Standard, ReducedMotion = True, TypeScale = 1 }` and presented 32 frames; with it off, the same run logged `ReducedMotion = False`.
- [x] 4.8 Check, iOS simulator: the scenarios of "A shell follows each setting" for the content size (scripted) and Reduce Motion, on the Wallet sample, with a line in the unified log that exists only when the notification reached the follower. The A/B: a build without the observer logs nothing when the switch moves.
- [x] 4.9 Check, Android emulator: "Remove animations" switched with the app in front; the font size changed with the app in the background, which now returns on the tab it left. The A/B is 1.4's launcher without `FontScale`.
- [x] 4.10 Check, Windows runner: a test that opens the real window, switches client-area animations through `SystemParametersInfoW` with `SPIF_SENDCHANGE`, pumps messages, and asserts the component that reads `context.ReducedMotion` built again with true, then restores the setting in a `finally`. It runs on CI's Windows leg if 1.5 showed the broadcast arrives there, and behind `EQ_DRIVE_THE_SETTINGS=1` elsewhere, as the pointer's tests run behind theirs. The same for the high contrast feature, and the read of the text scale as 1.6 allows. **Done:** both tests pass with the fix and fail with the follower taken out of `WM_SETTINGCHANGE` and `WM_THEMECHANGED` (run 50484513563), and CI's Windows leg runs them (`EQ_DRIVE_THE_SETTINGS` set for `windows-latest`).

## 5. The web

- [x] 5.1 C#: `WebRealizer` states false for the server; `MarkupHost` gains `reducedMotion`; the contexts `WebLoweringVisitor` makes for a subtree and the email realizer's copy the value from the context they stand in.
- [x] 5.2 The runtime's frame: one module asks the media query once, keeps the list, follows its `change` event and answers the frame's value, which is false until the page settles. `photonComponentContext`, `themedLoweringContext` and the page's context hand it on.
- [x] 5.3 `dom/carry.ts`, `shared/animated-builders.ts` and `shared/table-viewports.ts` call it, and their own reads go.
- [x] 5.4 The boot: after the page mounts, settle to the browser's answer in one render when it differs, beside `settleDensity`, and render again on every change after it.
- [x] 5.5 A guard that reads the runtime's source and fails when a file other than the frame's module names the query. It fails on today's tree, naming three files.
- [x] 5.6 Vitest: flipping the stubbed query's `change` event asks the page for a render and the reader builds with the new answer; a table that glides, an animated builder and a carried row ask the browser once between them; a lean, a glide and an animated value each rest under the frame's answer, driven as the browser drives them.
- [x] 5.7 The served runtime's budget (`ServedRuntimeBudgetTests`): one module replaces five reads, so it should not grow. If it does, `EQ_UPDATE_RUNTIME_BUDGET` with the sentence on what the bytes bought.
- [x] 5.8 Check, in a real browser: the three scenarios of the `hydration-contract` delta, with the browser reporting `prefers-reduced-motion: reduce`. The A/B: a build of the runtime that reads the browser's answer during hydration reports a difference on the page that composes by the setting.

## 6. The testers and the sample

- [x] 6.1 `PhotonTester`: `contrast` and `reducedMotion` after `typeScale`, with their properties; it builds the record itself.
- [x] 6.2 `ComponentTester`: `reducedMotion`. `HydrationOptions`: what the browser reports for the setting.
- [x] 6.3 The scenarios the `component-testing` delta adds, in `tests/eQuantic.UI.Testing.Tests` and `tests/eQuantic.UI.Native.Testing.Tests`.
- [x] 6.4 `samples/DefaultUIDashboard/Screens/ClockScreen.cs`: reads `context.ReducedMotion` in `Build`, shows its resting step, and its tick does nothing while the last build read less motion. If the screen is in a README capture, `ReadmeCapturesTests` names it: take the picture again before recording the file.
- [x] 6.5 `PublicAPI.Unshipped.txt` of both testing packages and of `eQuantic.UI.Web`.
- [x] 6.6 Check, both targets: the clock screen in a browser with reduced motion emulated, and on Photon through `PhotonTester` with `reducedMotion: true` (the Photon sample does not show this screen, so the native tests build the same file, linked as `samples/PhotonDesktop` links its screens), each asserted beside its picture (the step shown, and that a second of the clock changes nothing), and again without the setting, where it advances.

## 7. Documentation

- [x] 7.1 The wiki, on a branch named like this one, each page in English, Portuguese, Spanish, French and German: the person's settings and `context.ReducedMotion` where the context is documented; the testers' new parameters; what a Photon app now follows on each platform; and Upgrading's entry under the next release's mark for a host built by hand (the constructor, `Settings`, `PhotonRealizer.Realize`).
- [x] 7.2 `docs/FLUTTER-PARITY.md`: a row for `MediaQueryData`'s settings, with the two motion flags Flutter has and the one this SDK has.
- [x] 7.3 One entry for the ledger, a file of its own under `docs/ledger/`, citing #499.
- [x] 7.4 Check: the docs guards with `EQ_WIKI_DIR` at a worktree of the wiki's branch.

## 8. Before the pull request

- [x] 8.1 The whole suites through the lock: `python3 scripts/one-build-at-a-time.py -- dotnet test`, and `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`. **Done:** `dotnet test` 12 assemblies, 21,918 passed, 0 failed; TestRuntime 4,429 passed; after the last merge the native suite 6,012 passed, 0 failed.
- [ ] 8.2 `openspec archive the-persons-settings-reach-every-frame --yes`, then `./scripts/check-openspec.sh`.
- [ ] 8.3 `/code-review high` on the branch, and the pull request with the measurements of group 1 in its body.
