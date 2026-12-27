# Design

Slice 2 of feature #2450. The plan's decision M2 stands: one record with `required` members, every shell states and follows it, and a component reads less motion from its context. This page says how, target by target, and what was read to decide it. Every claim about a platform or a framework names its page in "Sources", with the day it was read. What needs a device this session could not run is marked **not driven**.

## Prior art

**Flutter** carries the person's settings in `MediaQueryData`: `platformBrightness`, `highContrast`, `textScaler`, `disableAnimations` and `reduceMotion`. A widget reads one with `MediaQuery.disableAnimationsOf(context)`, which "will cause the given context to rebuild any time that the `MediaQueryData.disableAnimations` property of the ancestor `MediaQuery` changes" [F1]. Each embedder fills the data from its platform:

- iOS takes the text scale as Body's size at the person's content size category over its size at the default one (14 to 53 over 17, from a table in the embedder), and follows `UIContentSizeCategoryDidChangeNotification` and the trait callback [F4].
- Android sets `disableAnimations` when `Settings.Global.TRANSITION_ANIMATION_SCALE` is 0 and watches that setting with a `ContentObserver`; high contrast is `UiModeManager.getContrast()` folded to a boolean [F5].
- Windows reads the text scale from the registry value `Software\Microsoft\Accessibility\TextScaleFactor`, watched with `RegNotifyChangeKeyValue`, and high contrast again on `WM_THEMECHANGED`. The three embedder files read contain no read of the animation setting [F6].

It got there because `MediaQuery` is its one object for what the window and the person say, and an inherited model lets a widget depend on one aspect. What it costs the people who use it:

- Less motion is two flags. `disableAnimations` "corresponds to Android's 'Remove animations' accessibility setting. On iOS, reduced motion is exposed separately via `dart:ui.AccessibilityFeatures.reduceMotion` and does not set this flag" [F2], and `reduceMotion` is "Only supported on iOS" [F3]. A widget that wants to rest asks both and knows which platform sets which.
- Every member of `MediaQueryData` has a default (`disableAnimations = false`, `highContrast = false`) [F7], so an embedder that hands none compiles and answers "no request" for ever. That is the failure this issue measured in our own shells.

**.NET MAUI** has no object for the settings. Its animation `Ticker` carries `SystemEnabled`, and each platform ticker sets it [M1]: Android from `ValueAnimator.AreAnimatorsEnabled()`, followed from API 33 through `ValueAnimator.RegisterDurationScaleChangeListener`; iOS from `UIAccessibility.IsReduceMotionEnabled` and its status notification; Windows from `UISettings.AnimationsEnabled` and its event. It serves MAUI's own animations: when the system disables them, they finish at once. A page that runs its own timer has nothing to ask.

**Blazor** has no member for the system's settings in its component model. A component asks the browser through JavaScript interop, and `OnAfterRender` is "not called when prerendering, only after the component renders interactively" [B1], so the answer arrives after the first paint and the app writes the JavaScript. The product principle rules that out here.

**What this design does better or differently:**

1. **One flag for less motion on every target.** `ReducedMotion` is true where the person asked their system for less motion, whatever the platform calls it. A component asks once.
2. **A setting cannot be left out.** Every member of `SystemSettings` is `required`, so the compiler refuses a shell that does not state one, where Flutter's defaults and our three setters accepted silence.
3. **A build never learns the mode or the contrast.** Flutter hands a widget `platformBrightness`. Here a colour is a token that carries its legs and the target resolves it (the plan's rule 2.3), so `ComponentContext` gains only what a component's behaviour needs: less motion.
4. **The web's answer is reactive with no JavaScript of the app's.** The frame reads the media query, hydrates as the server wrote the page, and builds the readers again when the answer differs or changes.

Flutter's finer point is not taken: it rebuilds only the dependents of the one aspect that changed. Here a reader of less motion is registered with the readers of the frame's other values (theme, density, type scale), and a change builds all of them. A system setting changes a few times in an app's life, and a list of readers of its own would cost every component position a field (the route has one because a navigation is frequent).

`docs/FLUTTER-PARITY.md` has one row near this, `MediaQuery` insets and `devicePixelRatio` ("PARTIAL: there is no single query object"). This change adds the row for the person's settings.

## The start, measured (2026-12-16, at `b24615a52`; checked again on 2026-12-17 against `origin/main` at `366275d50`)

| Setting | iOS | Android | Windows | macOS | The web |
|---|---|---|---|---|---|
| Mode | read, followed (traits; the callback below iOS 17) | read, followed (`OnConfigurationChanged`, `UiMode` declared) | read from the registry, followed on `WM_SETTINGCHANGE` naming `ImmersiveColorSet` and on `WM_THEMECHANGED` | read once | the browser's own: `color-scheme` and `light-dark()` |
| Contrast | read, followed (trait) | read from API 34, folded to two levels, followed (its listener) | **never read** | read once | the browser's own: `prefers-contrast: more` |
| Less motion | read once, **never followed** | **never read** | **never read** | **never read** | CSS for the SDK's own animations; **five private reads** in script; **no component can ask** |
| Text size | **never read** | **never read**, and a change **rebuilds the activity** | **never read** | **never read** | sizes are written in `px` (#343) |

Where each is read today:

- `PhotonHost` has three independent setters (`Mode`, `Contrast`, `ReducedMotion`) and a constructor parameter `typeScale = 1f` that only `PhotonTester` passes (`rg "new PhotonHost\(" src`).
- iOS: `PhotonViewController.ViewDidLoad` and `FollowTraits`. Android: `PhotonActivity` (`Mode()`, `Contrast()`, `FollowContrast`, `OnConfigurationChanged`). Windows: `WindowsTheme.SystemMode` and `PhotonWindow.FollowSystemTheme`. macOS: `AppleAppearance.Resolve` and `.Contrast`, in `PhotonWindow`.
- The generated Android launcher declares nine configuration changes and not the font scale (`PhotonProgramGenerator.cs`, the `ConfigurationChanges` block). Android's manifest reference says of a change that is not declared: "the activity shuts down and restarts by default" [A5]. The host is a field of the activity, so the screen and every component's state go with it. **Measured** (2026-12-19, Android 16 emulator, API 36.1, the Wallet sample in Debug): on the Cards tab, sent to the background, the system's font size set to 1.3 and the app opened again, the launcher without `FontScale` was relaunched (`WindowManager: finishDrawing of relaunch` for the Wallet's window) and came back on its first tab, Home; with `FontScale` declared it came back on the Cards tab with its dialog still open, laid out larger, with no relaunch line, and the shell logged `the system's settings reached the host (configuration): … TypeScale = 1.3`.
- The runtime: `dom/carry.ts` (one function), `shared/animated-builders.ts` (one function) and `shared/table-viewports.ts` (three inline reads). `ComponentContext` has no member (`Nodes/UiComponent.cs`, and its twin in `shared/photon-context.ts`).
- `BuildOwner.FrameValuesDiffer` compares the theme, the density and the type scale, and marks the positions that read any of them. It is the mechanism a fourth frame value needs, and it exists.
- 469 constructions of `PhotonHost` and 73 calls of `PhotonRealizer.Realize` outside `src` pass a mode by position, all of them in `tests/eQuantic.UI.Native.Engine.Tests` (the samples and the benchmarks construct neither), beside 8 and 1 under `src`. Counted again on the merged tree at `366275d50` (`rg "new PhotonHost\(" tests src samples`, `rg "PhotonRealizer\.Realize\(" tests src`); the first count, 466, was taken at `b24615a52`.

`origin/main` moved under this design (#2446, #2472, #2474, #2466 and others). None touches these seams: the three setters, `FrameValuesDiffer` and the Windows handling of `WM_SETTINGCHANGE` are as measured. #2505, about to merge, changes other lines of `dom/carry.ts` and `PhotonHost.Zones.cs` and not the read of the media query (its patch names neither `matchMedia` nor `ReducedMotion`).

## Decisions

### D1. The record

```csharp
namespace eQuantic.UI.Primitives;

public sealed record SystemSettings
{
    public required ThemeMode Mode { get; init; }
    public required ContrastLevel Contrast { get; init; }
    public required bool ReducedMotion { get; init; }
    public required float TypeScale { get; init; }
}
```

- **In the vocabulary**, beside `ThemeMode`, `ContrastLevel` and `Density`: the layout engine (`eQuantic.UI.Native.Framework`) and the host both take it, and the feature's later slices add to it (a middle contrast level, less transparency in #2451).
- **A class, not a struct.** `default` of a struct would be a record nobody stated, with a type scale of 0.
- **No `Default` and no factory.** Either would be the way around `required`. A tester builds the record from its own parameters, and the test projects keep their own named values.
- **`TypeScale`, not `TextScale`.** The plan's prose says "text scale". The number is the one `ComponentContext.TypeScale`, `LayoutContext.TypeScale` and `PhotonTester`'s `typeScale` already name, and the vocabulary's word for typography is "type" (`TypeRole`, `TypeStyle`). It is the factor the platform's body text grows by at the person's setting, 1 at the platform's default. It refuses a value that is not above 0.
- **`Mode` is the mode the frame draws in**: the system's, or the one the app fixed (`PhotonOptions.Mode`) or switched to through `IThemeController`.

### D2. The host, and what follows the system

- `PhotonHost(root, theme, settings, width, height, measurer, boundary)`: `settings` stands where `mode` stood, and `typeScale` goes.
- `PhotonHost.Settings { get; set; }`: assigning an equal record does nothing. Assigning a different one asks for a frame and nothing more. The next frame is handed the new values; the owner builds again the positions that read a frame value that changed (`FrameValuesDiffer`, which gains `ReducedMotion`); a change of the mode or the contrast builds nothing, because no build can read either. No shell calls `Invalidate()` for a setting any more.
- `PhotonRealizer.Realize` takes `SystemSettings settings` where it took `mode` and `contrast`, and its `typeScale` and `reducedMotion` parameters go. It is the other public way to draw a frame, and a default of `false` there is the same hole one layer down.
- `LayoutContext` makes the frame's `ComponentContext` in its constructor, before an initializer could set `ReducedMotion`. So it takes less motion where it takes the type scale, and the init-only member goes.
- **`SystemSettingsFollower`** (`eQuantic.UI.Native.Components`): what a shell hands each fresh read of its system. It keeps the last read, and lays over the host's settings only the members whose SYSTEM value changed; the mode never, when the app fixed it. Without it, one read assigned whole would undo a mode the app switched to through `IThemeController` the next time the person changed their text size. It is platform-neutral, so its rules are tested on every machine, and a shell's own code is two things: read the four, and call it from each notification.

### D3. What each shell reads, and what it follows

| | Mode | Contrast | Less motion | Type scale |
|---|---|---|---|---|
| **iOS** (floor 15) | `TraitCollection.UserInterfaceStyle` | `TraitCollection.AccessibilityContrast`, high is `More` | `UIAccessibility.IsReduceMotionEnabled` [P1] | Body's size at the screen's traits over Body's size at the default category, both asked of `UIFont.preferredFont(forTextStyle:compatibleWith:)` [P4] |
| follows | the trait registration from iOS 17, `TraitCollectionDidChange` below [P6] | the same | `UIAccessibility.reduceMotionStatusDidChangeNotification` on the default centre [P2] | the same registration with `UITraitPreferredContentSizeCategory` added [P5]; below 17 the callback already answers every trait |
| **Android** (floor 26) | `Configuration.uiMode` | `UiModeManager.getContrast()` from API 34, above 0 is `More` [A4] | from API 33 `!ValueAnimator.areAnimatorsEnabled()` [A1]; below it `Settings.Global.ANIMATOR_DURATION_SCALE` is 0 [A2] (measured, see below) | `Configuration.fontScale` [A6] |
| follows | `OnConfigurationChanged` | `addContrastChangeListener` [A4] | from API 33 `ValueAnimator.registerDurationScaleChangeListener` [A1]; below it a `ContentObserver` on `Settings.Global.getUriFor(ANIMATOR_DURATION_SCALE)` [A2], and a fresh read when the activity resumes | `OnConfigurationChanged`, with `FontScale` added to the launcher's declared changes [A5] |
| **Windows** | the Personalize registry value, as today | `SPI_GETHIGHCONTRAST`, `HCF_HIGHCONTRASTON` is `More` [W1][W3] | `SPI_GETCLIENTAREAANIMATION` false [W1] | `UISettings.TextScaleFactor`, 1 to 2.25 [W4], reached through its ABI as the shell's other COM calls are |
| follows | every `WM_SETTINGCHANGE` and `WM_THEMECHANGED` reads all four again [W2] | the same | the same | `UISettings.TextScaleFactorChanged` [W5], posted to the window's thread, where all four are read again |
| **macOS** | `AppleAppearance.Resolve` | `AppleAppearance.Contrast` | `NSWorkspace.accessibilityDisplayShouldReduceMotion` [P7] | 1: "macOS doesn't support Dynamic Type" (the plan's source) |
| follows | #1382 | #1382 | #1382 (`accessibilityDisplayOptionsDidChangeNotification` [P8]) | nothing to follow |

Why each:

- **iOS, the type scale.** The platform has no factor: it has twelve content size categories and a size per text style at each. Body's ratio is the number Flutter hands too, from a table [F4]. Here both sizes are asked of the platform, so no table and no literal 17 is written. **Measured** (2026-12-19, iOS 27.0 simulator, iPhone 18 Pro, the Wallet sample in Release): the shell's read at each of the twelve categories, set with `xcrun simctl ui <device> content_size <size>` while the app was in front, logged 0.8235294, 0.88235295, 0.9411765, 1, 1.117647, 1.2352941, 1.3529412, 1.6470588, 1.9411764, 2.3529413, 2.764706 and 3.1176472, from `extra-small` to `accessibility-extra-extra-extra-large`. Times 17 they are 14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47 and 53, Apple's Body table exactly. Each reached the shell through the iOS 17 registration with `UITraitPreferredContentSizeCategory` added, in the same process (no relaunch), and a launch at `accessibility-large` read 1.9411764 at start, so the controller's traits carry the content size by `ViewDidLoad`. Only iOS 27.0 is installed on this machine, so the callback below 17 is **not driven**.
- **iOS, the simulator.** `xcrun simctl ui` (Xcode 27.2, measured) sets `appearance`, `increase_contrast` and `content_size`, and has no option for Reduce Motion. **Measured** (2026-12-19): a scripted way exists. `xcrun simctl spawn <device> defaults write com.apple.Accessibility ReduceMotionEnabled -bool true`, then `xcrun simctl spawn <device> notifyutil -p com.apple.accessibility.reduce.motion.status`, makes UIKit post `UIAccessibility.reduceMotionStatusDidChangeNotification` once in the running app, and `UIAccessibility.IsReduceMotionEnabled` reads the new value in its handler; `false` and the same notification turn it back. Posting `com.apple.accessibility.cache.reduce.motion` instead raises the notification twice. Both names were read from the runtime's shared cache. The switch in the simulator's Settings app was not moved by hand, so that it writes this same key is inferred from UIKit's own read agreeing with it, **not driven**.
- **Android, "Remove animations" (the plan's open question 6).** Settled by reading AOSP: the switch writes 0 to `WINDOW_ANIMATION_SCALE`, `TRANSITION_ANIMATION_SCALE` and `ANIMATOR_DURATION_SCALE`, and reads as on when all three are 0 [A3]. `areAnimatorsEnabled()` is false when "the user sets a Developer Option to set the animator duration scale to 0 or by Battery Savery mode being enabled (which disables all animations)" [A1]. So one call from the shell's floor answers the accessibility switch, the developer option and battery saver, and it is MAUI's choice too [M1]. Chrome answers `prefers-reduced-motion` on Android from the same scale [C1], so a page and a Photon app agree on one device. Flutter reads the transition scale, which the switch sets with the others. **Measured** (2026-12-19, the Wallet sample in Debug, with the shell's line `the system's settings reached the host (…)`, which exists only when a read changed the host's settings):
  - Android 16 emulator (API 36.1): the real "Remove animations" switch, moved in Settings with the app behind it, reached the follower through the duration-scale listener (`ReducedMotion = False` when it went off), and an app started with it on built its host at `ReducedMotion = True`. Writing 0 to the three scales, or to `animator_duration_scale` alone (the developer option), and 1 again, gave one listener call each way, and `areAnimatorsEnabled()` already held the new answer inside the call. The listener was called on a binder thread, a different one each time, not on the main thread the reference names, so the shell posts the read to the thread that draws (Risks).
  - Battery saver (`dumpsys battery unplug`, `low_power 1`) did not turn the animators off on Android 16 nor on Android 9 (API 28): the default policy prints `disable_animation=false` and `animation_disabled=false`. It switched both images to the dark mode, which reached the host as a configuration change. So "and battery saver" holds only for a policy that disables animations, which neither image has.
  - Android 9 emulator (API 28), the content observer: 8 toggles of `animator_duration_scale` reached the follower 9 times of 16 when the observer read `areAnimatorsEnabled()`, and a run of 4 ended with the host on less motion while the setting was back at 1. The process learns its scale from the window manager after the setting is written, and the observer is usually told first, so its read is stale. Below 13 the shell therefore reads the setting itself, which both switches write; then 6 toggles left the host on the setting's answer every time (two reads coalesced while the main thread drew with the Reference backend, the image having no Vulkan). A battery saver whose policy does disable animations writes no setting, and below 13 it is not followed.
- **Android, the font scale.** `Configuration.fontScale` is "for informational purposes only" since scaling became non-linear [A6]. It is the factor the person chose, which is what this slice hands. Sizing a role by the platform's curve is slice 7's (`TypeScaling`, through the shell's text service). Declaring `FontScale` is what keeps the app's screen: `"fontScale"` is "a change to the font scaling factor, such as when the user selects a new global font size", and a declared change calls `onConfigurationChanged()` in place of a restart [A5].
- **Windows, one rule for following.** "In general, when you receive this message, you should check and reload any system parameter settings that are used by your application" [W2]. So the window reads all four again on every `WM_SETTINGCHANGE` and `WM_THEMECHANGED`, and the follower drops a read that changed nothing. The test for `ImmersiveColorSet` goes.
- **Windows, the text scale.** Microsoft's page on text scaling says "DirectWrite, GDI, and XAML SwapChainPanels do not natively support text scaling" and tells a custom framework to "handle the `TextScaleFactorChanged` `UISettings` system event" [W5]. The shell draws with DirectWrite, so it scales itself, from the documented member. Flutter reads a registry value Microsoft's reference does not name [F6]; it is not taken. The shell activates no WinRT class today, so this is new code in `Com`: activation, one slot of `IUISettings2` to read, and a handler object for the event, handed to COM as the file drop's is (`FileDropComWrappers`). The event is the documented way to follow, so the design rests on it. **Not measured**: whether a change of the text size also raises `WM_SETTINGCHANGE` (Win32's own menus and toolbars follow it, which suggests the window metrics change). A scripted run cannot move that setting, so it takes a person at a Windows machine; if it does, the handler object is redundant and goes, with the measurement written beside the read.
- **Windows, less motion.** Chrome answers `prefers-reduced-motion` on Windows from the same `SPI_GETCLIENTAREAANIMATION` [C1].
- **A contrast theme on Windows** also replaces the palette with the person's colours. This slice reads it as a level, as the plan decided; its open question 4 stays #2456's.
- **macOS, less motion at start.** The window and the screenshot path read the four through one method (`MacSystemSettings.Read`), and the window logs the record it built its host with. Measured on this Mac (2026-12-19, macOS 27.2.1, `samples/PhotonDesktop` with `--Photon:MaxFrames 30`): with Reduce Motion off it logged `ReducedMotion = False` beside the system's dark mode. The leg with the setting on is **not driven**: `defaults write com.apple.universalaccess reduceMotion` is refused ("Could not write domain"), since the domain is protected from a process without Full Disk Access, so it takes a person switching it in System Settings and reading the same line.
- **macOS, the text size it gained** (the plan's open question 5) stays slice 3's to read before it states 1.

### D4. A component asks for less motion

- `ComponentContext.ReducedMotion`: a frame's context answers what it was handed; a position reads its owner's frame and is registered as a reader of the frame, as for `Density`.
- The constructor gains a last parameter, `reducedMotion = false`, so every existing call and every transpiled `new ComponentContext(…)` keeps its meaning. The default is honest for a context no host draws (an icon built once, a message). The frames that matter cannot forget it: Photon's comes from `SystemSettings`, and the runtime's from the one module that asks the browser (D5).
- The contexts the web realizer makes for a subtree (under a `Theme`, under an `InFlow`) and the email realizer's copy the value from the context they stand in. An email states false: a message does not move.
- The server states false. It cannot know the browser's answer before the browser asks for the page.

### D5. The web

- **The mode and the contrast are the browser's.** Every colour is `light-dark()` under `color-scheme`, with the contrast toggles under `prefers-contrast: more`: the browser resolves and follows both with no script and no build. Nothing in the runtime reads either to draw (`rg "ThemeMode|contrastLevel" src/eQuantic.UI.Runtime/src`), so the frame keeps no copy. A copy would be a second answer to keep in step with `IThemeController`.
- **The text size** reaches the web when sizes are written in `rem`, which is #343 (slice 7), by the plan. Until then the web's type scale stays 1, as it is.
- **Less motion** is the one setting a component's behaviour reads, so it is the one the frame holds in script: one module asks `matchMedia('(prefers-reduced-motion: reduce)')` once, keeps the list, and listens for its `change` event [X1][X2]. The carry's lean, the animated builders and the table's glides call it. A guard reads the runtime's source, and the boot's (`src/eQuantic.UI.Sdk/Resources`), and fails when any other file names the query (`utils/reduced-motion-guard.spec.ts`); the module is `utils/reduced-motion.ts`, a leaf, since `core/`, `dom/` and `shared/` all read it.
- **Hydration.** The server built with motion as written, so hydration builds with false too and adopts the served markup. Then the page settles to the browser's answer in one render, when it differs, exactly as `settleDensity` does for the density. Read in the source, **not driven**: an `AnimatedBuilder` asks the browser directly today, so under the setting its first client build may differ from what the server wrote. One value for the whole pass removes that.
- **No cookie.** The density leaves a cookie so the next request is built right from its first byte. This does not: a page is built with motion as written and corrected after hydration. Open question 2 has the alternative.

### D6. The testers and the sample

- `PhotonTester` keeps its flat parameters and gains `contrast` and `reducedMotion`. It builds the record itself.
- `ComponentTester` and `MarkupHost` gain `reducedMotion`.
- A hydration test states what the browser asks (`HydrationOptions.ReducedMotion`, handed to happy-dom's `device.prefersReducedMotion`), so the settle is proved in a real browser, and reads what the page shows once it settled (`HydrationReport.Html`, the body after the renders the boot asks for right after hydration).
- `RenderChannels` carries the answer as it carries the density, so a bridge drawn once inside a render (`MarkupHost.DrawOnce`) builds with the tester's; the server's states false.
- **The clock screen** reads `context.ReducedMotion` in `Build`, draws its resting state, and its tick does nothing while the last build read less motion. A stateful component has no context in `OnMount` or `OnDependenciesChanged` today, and a page holds no position on the web, so it cannot stop its subscription at the moment the setting changes. That gap is wider than this slice (open question 1).

## Where this departs from the plan

1. **The Windows shell reads the contrast here.** The plan gave that to slice 9 (#2480). With `required` members the shell must state a contrast now, and a constant written for something Windows can report would be a fallback for a limit of ours. #2480 keeps `ContrastLevel.Medium` and Android's three levels.
2. **The shells hand the type scale here.** The plan's gap table says so (G3, slices 2, 3 and 9) and #343's text lists it too. #343 keeps how a role grows (`TypeScaling`), the web's `rem` and Android's curve. From this slice a Photon app's text grows by the rule the engine has always had: the factor, up to each role's `MaxScale`.
3. **The web's frame reads one query in script, not three.** The mode and the contrast stay the browser's to resolve (D5).
4. **`TypeScale` is the member's name**, for the reason in D1.
5. **The estimate.** The plan gave 8 points. With the two reads above, the Android launcher and the WinRT reach, it is 13. If it must stay 8, the piece that separates cleanly is the Windows text scale, moved to #343 with the shell stating 1 and the issue named beside it.

## Risks

- **Text grows on phones from this release.** A layout that cannot fit at a large text size overflows until #2479 (rows that stack). It is the person's setting finally honoured, and each role stops at its ceiling.
- **A notification on another thread.** Android's contrast listener is given the main executor, and the content observer a handler on the main looper. The duration-scale listener is "called on the main thread" by its reference [A1], and measured on an Android 16 emulator it is called on a binder thread, so the shell posts it with `RunOnUiThread`. iOS posts on the thread that raised it. Windows raises `TextScaleFactorChanged` on a thread of its own, and the window posts it to its own thread as a message. A shell assigns `Settings` on the thread that draws.
- **A contrast change rebuilds the Android activity.** Measured on the Android 16 emulator (2026-12-19): writing `contrast_level` 1.0 relaunched the Wallet's activity (`ActivityTaskManager: Config changes=80000000`, `CONFIG_ASSETS_PATHS`: the system swaps its resource overlay), so its host was built again from the app's root, at `Contrast = More`, and the screen's state was lost. `android:configChanges` has no value for that change, so no launcher can declare it. This predates #499 (the listener came with #340) and contradicts this change's `system-settings` requirement that a change reach the frame "with no restart of the app and no loss of its state". What would settle it: a host that outlives its activity, which is a decision of its own.
- **The 542 call sites outside `src`** change mechanically. A test project's own named records keep them one token long.

## Open

1. **A stateful component reads its frame outside a build.** `OnMount` and `OnDependenciesChanged` take no context, and a page on the web holds no position. Flutter's `State` has `context` and calls `didChangeDependencies` after `initState`. What would settle it: a design of `StatefulComponent.Context` on both targets, as an issue of its own (proposed in the report).
2. **The first byte under less motion.** Chromium sends the request as a client hint a server opts into (`Sec-CH-Prefers-Reduced-Motion`, from memory, **not read**). Reading its specification and its support would say whether the server can build right the first time on those browsers, with no cookie.
3. **Whether Windows raises `WM_SETTINGCHANGE` for the text size.** It decides only whether the event's handler object can go. A person at a Windows machine settles it: move the slider under Accessibility, Text size, and read the messages the window logs.
4. **Battery saver below Android 13**, where no listener reports it. Measured (2026-12-19): the default policy on the Android 9 and 16 emulators disables no animation, so battery saver does not ask for less motion there. Below 13 the shell reads the setting the two switches write, and a battery saver whose policy disables animations is not followed.

## Sources

Read on 2026-12-16 unless a line says 2026-12-17.

- [F1] Flutter, `MediaQuery.disableAnimationsOf`: <https://api.flutter.dev/flutter/widgets/MediaQuery/disableAnimationsOf.html> (2026-12-17)
- [F2] Flutter, `MediaQueryData.disableAnimations`: <https://api.flutter.dev/flutter/widgets/MediaQueryData/disableAnimations.html> (2026-12-17)
- [F3] Flutter, `AccessibilityFeatures.reduceMotion`: <https://api.flutter.dev/flutter/dart-ui/AccessibilityFeatures/reduceMotion.html> (2026-12-17)
- [F4] Flutter's iOS embedder, `FlutterViewController.mm` (`textScaleFactor`, `onUserSettingsChanged`): <https://github.com/flutter/flutter/blob/master/engine/src/flutter/shell/platform/darwin/ios/framework/Source/FlutterViewController.mm>
- [F5] Flutter's Android embedder, `AccessibilityBridge.java`: <https://github.com/flutter/flutter/blob/master/engine/src/flutter/shell/platform/android/io/flutter/view/AccessibilityBridge.java>
- [F6] Flutter's Windows embedder, `settings_plugin.cc`, `flutter_windows_engine.cc`, `flutter_window.cc`: <https://github.com/flutter/flutter/tree/master/engine/src/flutter/shell/platform/windows>
- [F7] Flutter, `MediaQueryData`: <https://api.flutter.dev/flutter/widgets/MediaQueryData-class.html> (2026-12-17)
- [M1] .NET MAUI, `Ticker.cs` and `PlatformTicker.Android.cs`, `.iOS.cs`, `.Windows.cs`: <https://github.com/dotnet/maui/tree/main/src/Core/src/Animations> (2026-12-17)
- [B1] ASP.NET Core, prerendering of Razor components: <https://learn.microsoft.com/en-us/aspnet/core/blazor/components/prerender?view=aspnetcore-10.0> (2026-12-17)
- [A1] Android, `ValueAnimator` (`areAnimatorsEnabled`, added in API 26; `getDurationScale` and `registerDurationScaleChangeListener`, API 33): <https://developer.android.com/reference/android/animation/ValueAnimator>
- [A2] Android, `Settings.Global` (`ANIMATOR_DURATION_SCALE`, `getUriFor`): <https://developer.android.com/reference/android/provider/Settings.Global>
- [A3] AOSP, the Settings app's `DisableAnimationsPreferenceController.java`: <https://android.googlesource.com/platform/packages/apps/Settings/+/refs/heads/main/src/com/android/settings/accessibility/DisableAnimationsPreferenceController.java>
- [A4] Android, `UiModeManager` (`getContrast`, `addContrastChangeListener`, API 34): <https://developer.android.com/reference/android/app/UiModeManager>
- [A5] Android, the manifest's `<activity>` element, `android:configChanges`: <https://developer.android.com/guide/topics/manifest/activity-element>
- [A6] Android, `Configuration.fontScale`: <https://developer.android.com/reference/android/content/res/Configuration#fontScale>
- [C1] Chromium, `ui/gfx/animation/animation_win.cc`, `animation_mac.mm`, and `AccessibilityState.java` (`prefersReducedMotion`): <https://chromium.googlesource.com/chromium/src/+/refs/heads/main/ui/gfx/animation/>, <https://chromium.googlesource.com/chromium/src/+/refs/heads/main/ui/accessibility/android/java/src/org/chromium/ui/accessibility/AccessibilityState.java> (2026-12-17)
- [P1] Apple, `UIAccessibility.isReduceMotionEnabled`: <https://developer.apple.com/documentation/uikit/uiaccessibility/isreducemotionenabled>
- [P2] Apple, `UIAccessibility.reduceMotionStatusDidChangeNotification`: <https://developer.apple.com/documentation/uikit/uiaccessibility/reducemotionstatusdidchangenotification>
- [P3] Apple, `UIContentSizeCategory.didChangeNotification` and `UITraitCollection.preferredContentSizeCategory`: <https://developer.apple.com/documentation/uikit/uicontentsizecategory/didchangenotification>, <https://developer.apple.com/documentation/uikit/uitraitcollection/preferredcontentsizecategory>
- [P4] Apple, `UIFont.preferredFont(forTextStyle:compatibleWith:)`: <https://developer.apple.com/documentation/uikit/uifont/preferredfont(fortextstyle:compatiblewith:)>
- [P5] Apple, `UITraitPreferredContentSizeCategory` (iOS 17): <https://developer.apple.com/documentation/uikit/uitraitpreferredcontentsizecategory-swift.struct>
- [P6] Apple, `traitCollectionDidChange(_:)`, deprecated in iOS 17 for `registerForTraitChanges`: <https://developer.apple.com/documentation/uikit/uitraitenvironment/traitcollectiondidchange(_:)>
- [P7] Apple, `NSWorkspace.accessibilityDisplayShouldReduceMotion` and `…ShouldIncreaseContrast`: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshouldreducemotion>
- [P8] Apple, `NSWorkspace.accessibilityDisplayOptionsDidChangeNotification`: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayoptionsdidchangenotification>
- [W1] Microsoft, `SystemParametersInfoW` (`SPI_GETCLIENTAREAANIMATION`, `SPI_GETHIGHCONTRAST`, `SPIF_SENDCHANGE`): <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow>
- [W2] Microsoft, `WM_SETTINGCHANGE`: <https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-settingchange>
- [W3] Microsoft, `HIGHCONTRASTW`: <https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-highcontrastw>
- [W4] Microsoft, `UISettings.TextScaleFactor` and `TextScaleFactorChanged`: <https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.uisettings.textscalefactor>, <https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.uisettings.textscalefactorchanged>
- [W5] Microsoft, text scaling: <https://learn.microsoft.com/en-us/windows/apps/design/input/text-scaling>
- [X1] MDN, `prefers-reduced-motion`: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/At-rules/@media/prefers-reduced-motion> (2026-12-17)
- [X2] MDN, `MediaQueryList`'s `change` event (and `addListener`, deprecated): <https://developer.mozilla.org/en-US/docs/Web/API/MediaQueryList/change_event> (2026-12-17)

Apple's pages were read as the JSON their site is built from (`https://developer.apple.com/tutorials/data/documentation/<path>.json`), since the HTML answers a fetch with no content. Measured on this machine: `xcrun simctl ui` on Xcode 27.2, and the tree by the commands named above.
