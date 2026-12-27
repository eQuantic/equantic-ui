# Design

Slice 9 of #2450's plan (`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`, decision M6, gap G7), written on 2026-12-20 against `main` at `e4d1ea181`. Every claim about a design system, a framework or a platform names its source in "Sources", each read on 2026-12-20; where a file was read as source and not as its rendered page, the list says so. Every claim about the tree names the file and the member, or the command.

## Prior art

**Flutter** carries the person's contrast as one boolean, `MediaQueryData.highContrast`, which its documentation says is updated only on iOS 13 and later and on Android from API 34 [F1]. `MaterialApp` holds four themes, `theme`, `darkTheme`, `highContrastTheme` and `highContrastDarkTheme`, and picks one by that boolean [F2]. Beside it, `ColorScheme.fromSeed` takes `contrastLevel`, a number whose default is 0, lowest -1 and highest 1, with Material's medium and high contrast at 0.5 and 1 [F3]. So Flutter can compute Material's medium scheme and has no setting that selects it: an app that wants the middle level reads Android's number itself and swaps its own theme. For Cupertino, `CupertinoDynamicColor.withBrightnessAndContrast` holds `color`, `darkColor`, `highContrastColor` and `darkHighContrastColor` in one value [F4], which is the shape `ColorToken` took in #340 (`docs/FLUTTER-PARITY.md`, the `MediaQueryData` row). What it costs the person who uses it: two mechanisms, a whole second theme for Material and a four-legged colour for Cupertino, and no middle level in either.

**Material Components for Android**, Google's own library, is the one that selects among three. An app with a branded theme hands it a medium and a high theme overlay, and it reads `UiModeManager.getContrast()` and applies the high one from 2/3 and the medium one from 1/3; when one overlay is missing it applies the other [M4]. Its guide says an app on dynamic colours needs to do nothing, and that an app's own colours belong in those same two overlays [M5]. The unit it selects is a whole overlay of the theme.

**Jetpack Compose**'s `ColorScheme` is one flat scheme with no contrast of its own (the plan read its reference on 2026-12-16; it was not read again for this design). An app holds the schemes Material's theme builder exported and picks one from the same number: read from a search result's summary of a third party's page, not from Google's, and the thresholds it quotes are the ones of [M4].

**SwiftUI and UIKit** state two levels. `ColorSchemeContrast` is `standard` or `increased` [P2], `UIAccessibilityContrast` is `unspecified`, `normal` or `high` [P1], and AppKit asks `NSWorkspace.accessibilityDisplayShouldIncreaseContrast` [P3]. A colour carries its own variants: the guidelines ask a custom colour for a light and a dark variant and an increased contrast option for each [P4]. That is four values a colour, resolved by the platform, and it is what a `ColorToken` with a More pair is.

**.NET MAUI**'s `AppThemeBinding` holds `Light`, `Dark` and `Default` and no contrast [N1]: a colour that steps up is the app's to switch by hand. **Blazor** was not read to a point a claim could be cited: the plan's section 2.2 read its Fluent library from a search result's summary alone.

What this design does differently: the level is an axis of the colour itself, as Apple's is, so there is no second theme to keep in step and an app's own token follows with the theme's; it has the middle level Material defines, which Flutter and SwiftUI cannot select; the fallback between levels is Google's (the other pair when one is missing), applied to each token; and the shell selects the level, so an app writes nothing.

## What each author defines

| Author | The levels | How a person selects one | What a colour states |
|---|---|---|---|
| Material 3 | A number from -1 to 1: -1 the minimum, 0 the design as specified, 1 the maximum [M2]. Every role's contrast is stated at four points, the levels -1, 0, 0.5 and 1, and read by linear interpolation between them [M1]. Named: standard, medium (0.5), high (1) [F3][A2] | Android 14 and later: `UiModeManager.getContrast()`, a float from -1 to 1 [A1]. Android's own source says a person chooses among three levels today: standard 0, medium 0.5, high 1 [A2] | one colour per role per mode per level, computed from the role's curve [M3] |
| Apple | two: standard and increased [P2] | Increase Contrast, under Accessibility [P2][P3] | light, dark, and an increased contrast variant of each [P4] |
| Windows | none of the theme's: a **contrast theme** is a constrained palette of eight system colours the person picks and can edit, which Microsoft tells an app not to confuse with the light and dark themes [W1] | Settings, Accessibility, Contrast themes [W1] | nothing of its own: under a contrast theme an app hard-codes no colour and reads the system's colour resources [W1] |
| The web | `prefers-contrast`: `no-preference`, `less`, `more`, `custom` [C1]. Beside it `forced-colors: active`, where the browser enforces a limited palette the person chose [C1] and overrides the author's colours [C2] | the browser, from the system | the author's own, under each query |
| Photon's design language | two: "Contrast levels (Standard / More)" (`docs/design/status.json`, `contrast-levels`) | the target's | a More pair for 18 of its 42 tokens (the four-argument calls of `PhotonTheme`'s `Token` helper against all of them, counted with `grep -c`) |

Three things follow.

1. **The levels a theme's palette steps through are at most three on any platform that selects them**: standard, medium and high. Apple has the outer two; Material all three.
2. **Material's fourth point, -1, is selected by nothing.** Android's own code maps the number to the nearest of its three levels, so every negative value is standard [A2], Material Components applies no overlay below 1/3 [M4], and Chromium's source notes that in practice the interface exposes only 0, 0.5 and 1 [C4]. The web's `less` is matched by Chromium, in the providers read (the shared one, Android's, macOS's and Windows'), only under forced colours, when the person's palette has a ratio of 2.5 or less [C4], where the browser replaces the page's colours anyway [C2]. So no target can paint a reduced pair today (see "What this change leaves").
3. **A contrast theme on Windows and forced colours on the web are not a level.** Microsoft and the CSS specifications both define them as the person's palette replacing the theme's, and CSS says of forced colours: "This does not necessarily indicate a preference for more contrast" [C1]. A pair on a token cannot say that, whatever it is named (see "What this change leaves").

## The start, measured

On `e4d1ea181`, 2026-12-20.

- `ContrastLevel` is `Standard = 0` and `More = 1` (`Theme/ContrastLevel.cs`), pinned by `tests/eQuantic.UI.Web.Tests/Coverage/enum-values.baseline.txt`. 131 tracked files name it (`git grep -l ContrastLevel | wc -l`).
- `ColorToken` (`Theme/ColorToken.cs`) is `Light`, `Dark` and two private nullable legs. Its private constructor stores a More leg as null when it equals its Standard one, leg by leg, so that "a token stated with More equal to Standard and a token stated without it are the same value". `Resolve(mode, contrast)` is one switch. It is 18 bytes.
- Every paint reaches a colour through `Resolve`: 60 calls under `src` pass a contrast (`git grep -n '\.Resolve(' -- 'src/*.cs' | grep -ci contrast`), and the engine and `eQuantic.UI.Native.Components` name no level: they pass on the one they were handed (`git grep -n "ContrastLevel\.\(More\|Standard\)" -- src` finds the shells, the two tools and the tester's default, the token, and the web's writers). Nothing compares a level by order (`git grep -nE "[Cc]ontrast[[:space:]]*(>=|<=|>|<)[[:space:]]" -- src tests` finds the Android shell's float and a palette audit's ratio).
- A token is built leg by leg from another in three places: `ColorToken.WithOpacity`, `ColorToken.MidpointWith` and `ReferenceTones.Derive` (`Theme/ReferenceTones.cs`), each with its twin in the runtime (`shared/value-types.ts`, `shared/reference-tones.ts`). Each names the four legs by hand.
- A token is written for another process in three places, each asking `DiffersAtMore`: `EqJson`'s `ColorTokenConverter` (the wire of a Server Action and of a theme's own records), `ThemeBridge.Token` (the theme's JSON, an array of two or four colours, read by `theme-bridge.ts` as `t.length === 4`) and `DesignSystemTsGenerator.Token` (the runtime's generated design system).
- The web paints More through CSS alone: the theme's stylesheet declares its colour variables again under `@media (prefers-contrast: more)`, and an app's own token is written behind two toggles, `--eq-on-std` and `--eq-on-more` (`TokenCss.Value`, `ThemeStylesheet.Generate`, `PatternLayers`). The runtime keeps no copy of the level (`openspec/specs/system-settings`, "The browser is asked for less motion once").
- The shells: Android reads `modes.Contrast > 0` as `More` (`PhotonActivity.Contrast`), iOS reads `UIAccessibilityContrast.High` (`PhotonViewController`), macOS reads Increase Contrast (`AppleAppearance.Contrast`), Windows reads `HCF_HIGHCONTRASTON` (`WindowsSettings.From`).
- **`MaterialTheme` states no pair above Standard**: `git grep -n 'WithMore\|MoreLight\|MoreDark' -- src/eQuantic.UI.Material` finds nothing. `MaterialColors.FromSeed` gives each role one fixed tone per mode, where Google's algorithm computes the tone from the role's curve at the scheme's contrast level [M3]. A Material app paints the same at every level today.
- `ColorTokenMembersConformanceTests` reads every public member of `ColorToken` on both sides, found by reflection, with every name of an enum parameter. A member and a level added here are asked without a line of that test naming them.

## Decisions

### 1. `ContrastLevel.Medium`, appended, and never an order

`Medium = 2` goes after `More = 1`, as `EnumValueAbiTests` requires. The numbers are then the order the levels arrived in, and a comparison by order (`contrast >= ContrastLevel.More`) would read Medium as the highest. Nothing compares one today, and the type's documentation says the numbers are no order. The guard is behavioural and enumerates the enum (decision 7): every level is painted with a token whose legs all differ, so code that treats one level as another fails by painting the wrong leg.

`Medium` is the word of both authors who define the level ("medium contrast" in Material's libraries [M4][M5], `CONTRAST_LEVEL_MEDIUM` in Android [A2]), and it is no element, property or resource of any target. The vocabulary keeps `More` for the highest level, which Material calls high and Apple increased.

No level is added for a reduced contrast: see "What this change leaves".

### 2. A token states a pair at each level, in any order

`WithMedium(Color light, Color dark)` beside `WithMore(Color light, Color dark)`. Each states the token's pair at one level and leaves the other as it was. The token keeps what was stated: a level that was never stated holds nothing.

A level a token does not state answers the nearest one it does:

| Read | Answers |
|---|---|
| Medium | its Medium pair; else its More pair; else its Standard pair |
| More | its More pair; else its Medium pair; else its Standard pair |

This is Google's rule for a missing overlay [M4], applied to each token: a theme that states only More paints it at Medium (what the issue asks, and what Android's middle setting paints today), and a token that states only Medium keeps it at More, so a person who asks for the most contrast never gets less than at the level below.

Why not the store the type has. Today a leg equal to its Standard one is stored as no leg. Carried over to a third pair, that loses a statement in two ways, each measured ("Measured", 2 and 3):

- A token written "the same at Medium as at Standard, stepping up at More" would have its Medium pair dropped as equal, and then follow the More pair stated after it. That is a real palette: Material's `surface-container-low` keeps its light tone, 96, at standard and at medium and moves it to 95 at high, and its accent roles ask the same ratio, 7, at medium and at high [M3].
- A More leg equal to its Standard one, dropped, would then answer the Medium leg stated beside it.

So a stated pair is kept as stated, both legs, and the two calls commute.

Why not one call that states every level at once, or `WithMore` setting both upper levels: the first leaves no way to say only what a language defines (Apple's and Photon's two), and the second makes `WithMedium(…).WithMore(…)` silently lose the pair written first.

### 3. A token is what it paints

`ColorToken`'s equality and hash read the six legs it answers, never what was stated, so a token that states a Medium pair equal to its More pair equals one that does not. C# lets a record struct declare its own `Equals(ColorToken)` and `GetHashCode`, and `==`, a containing record's equality, `EqualityComparer<T>.Default` and a dictionary's keys all follow it ("Measured", 4). The public signatures do not move: they are the ones `PublicAPI.Shipped.txt` already declares.

This keeps the contract the type documents, and the one `ColorTokenMembersConformanceTests` holds: a token built anew from what another answers equals it and hashes alike.

One corner is stated and not hidden. Two equal tokens can differ in what they state (a Medium pair stated equal to the More pair, against none stated), and a later `WithMore` then moves the Medium of one and not of the other. It needs a level restated on a token that already states it, and it is what the person who stated the Medium pair asked for.

### 4. One place enumerates the levels of a derived token

A token built from another's legs goes through one internal constructor that takes the six legs and states the fewest pairs that answer them (decision 5's rule). `WithOpacity`, `MidpointWith` and `ReferenceTones.Derive` call it, each mapping every leg, and the twin has the same one function. `ReferenceTones` matters most: a spreadsheet reference's tone is derived against the surface's leg at the same level, so a tone that fell back to the More one at Medium would be measured against the wrong surface and could miss its 4.5:1.

The guard is a test that finds every public member of `ColorToken` answering a `ColorToken`, by reflection, and reads it on a token whose six legs all differ: the answer's six legs differ too. A member added later is asked without being named.

### 5. A token crosses with the fewest legs that say it

The three writers share one rule, read from two questions the token answers: `DiffersAtMore` (a More leg differs from its Standard one, as today) and `DiffersAtMedium` (a Medium leg differs from its More one).

- The More pair is written when the token differs from Standard at either level: `DiffersAtMore || DiffersAtMedium`.
- The Medium pair is written when `DiffersAtMedium`.

A reader states each pair it finds. Every shape comes back equal ("Measured", 5), among them the two a simpler rule loses: a token that steps up at More only (its Medium pair is written, equal to Standard), and one that steps up at Medium and is back at Standard at More (its More pair is written, equal to Standard).

`DiffersAtMedium` is measured against More, not against Standard, because that is the question a writer has, and a target that tells the two levels apart has: whether the middle level has a pair of its own. Against Standard the question is `Resolve`'s.

- `EqJson`: `mediumLight` and `mediumDark` beside `moreLight` and `moreDark`.
- `ThemeBridge.Token`: an array of two, four or six colours, the Medium pair last. `theme-bridge.ts` reads the length.
- `DesignSystemTsGenerator.Token`: `.withMedium(…)` after `.withMore(…)`.

A token that states no Medium pair of its own is written exactly as before, so `PhotonTheme`'s JSON, the generated design system and the fixtures (`theme-values.fixture.json`, `style-coverage.fixture.json`) do not move. That is the proof nothing was added to a page that has nothing to add.

### 6. The twin

`shared/value-types.ts`: the stated pairs, `mediumLight`, `mediumDark`, `differsAtMedium`, `withMedium`, `resolve` over three levels, `equals` and `getHashCode` over the six legs, `toJSON` by decision 5, and the printed form. C#'s record printer writes public members in declaration order, so the new ones are declared after `DiffersAtMore` and the printed text gains them at its end ("Measured", 6), on both sides. `$primary` gains the two legs, since a revived token is built through the constructor. `ContrastLevelValue` in `enums.generated.ts` gains `'medium'` by the generator.

### 7. Each target, and what holds it

| Target | What it does at each level | The guard |
|---|---|---|
| Photon, every shell | `Resolve(mode, level)`, as every paint already calls it. No other code changes | `TheHostPaintsTheContrastLevelTests` draws one tree at every member of `ContrastLevel` (`Enum.GetValues`), with a token whose six legs differ, and reads each level's own leg from the display list |
| Android | maps the number: `More` from 2/3, `Medium` from 1/3, `Standard` below and before Android 14. It logs its settings when it builds its host, as the iOS and macOS shells do | the mapping is a pure function, proved at Google's thresholds on every machine; an emulator at each of the three settings, read from that log line |
| iOS, macOS | `More` under Increase Contrast, as today: Apple defines two levels, and both are said exactly | their existing tests |
| Windows | `More` under a contrast theme, as #499 left it | its existing tests; see "What this change leaves" |
| The web | Standard, and More under `prefers-contrast: more`, as today. No CSS for Medium | `ContrastLevelStylesheetTests`: a theme whose tokens state a Medium pair writes the stylesheet and the classes it writes without it; `tests/e2e/tests/contrast.spec.ts` unchanged |
| Email | the Standard pair, as today | unchanged |

**Android's thresholds.** Two of Google's own sources map the number, and they differ between the values a setting writes ("Measured", 7): Android's settings code takes the nearest of 0, 0.5 and 1, so its boundaries are 0.25 and 0.75 [A2]; Material Components takes 1/3 and 2/3 [M4]. They agree at 0, 0.5 and 1, which are the only values the system's own interface writes [A2][C4]. This design takes Material Components', because it is the library's rule for exactly this decision: a theme of the app's own choosing among its three palettes. The mapping is a function in `eQuantic.UI.Native.Components`, beside `SystemSettingsFollower`, so `eQuantic.UI.Native.Engine.Tests` proves it without a device, and the shell's own code is one call.

**The fidelity ladder: what a target itself cannot do.** Each is a platform's limit, with its evidence, and none is a limit of ours.

- **No browser reports a middle level.** `prefers-contrast` has four values and none between `no-preference` and `more` [C1]. On Android, Chromium matches `more` when high contrast text is on or the contrast level is exactly 1 (`contrastLevel == 1f`), and nothing at 0.5 [C4]. So a page on a phone set to medium paints Standard, where a Photon app on the same phone paints Medium. No script can close it: no API hands a page the number. The Medium pair is therefore painted by Photon on Android alone. If a browser ever reports one, the web's two toggles extend to a third with no new mechanism (measured by the plan, section 7, in Chrome 159).
- **Apple reports two levels**, on iOS and on macOS [P1][P2][P3]. A theme's Medium pair is never selected there.
- **Windows reports no level at all**: a contrast theme is on or off, and its colours are the person's [W1].

## Measured

A standalone program, `dotnet run` on .NET 10.0.301, 2026-12-20, with a struct of the proposed shape (two legs and four nullable ones, the two fallbacks, equality over the six answers).

1. **Size.** `Color` is 4 bytes and `Color?` 5. The token is 18 bytes today and 28 with the Medium pair.
2. **Order.** `x.WithMedium(m).WithMore(h)` equals `x.WithMore(h).WithMedium(m)`. A token that states only More answers More's pair at Medium; one that states only Medium answers Medium's at More.
3. **What the present store would lose.** `x.WithMedium(standard).WithMore(h)` answers Standard at Medium and `h` at More. `x.WithMore(standardLight, hd).WithMedium(m)` answers the Standard light leg at More.
4. **Equality.** A token that states a Medium pair equal to its More pair equals one that states none, and hashes alike; so do a record that holds one, a dictionary keyed by one, `EqualityComparer<T>.Default` and `object.Equals`. A More pair stated equal to Standard equals the plain token.
5. **The wire's rule**, on six shapes (flat; steps once; Medium only; steps twice; steps at More only; Medium, and More back at Standard): each is revived equal, with the More pair written for all but the flat one and the Medium pair for the last three.
6. **The printed form** lists `Light`, `Dark`, `MoreLight`, `MoreDark`, `DiffersAtMore`, `MediumLight`, `MediumDark`, `DiffersAtMedium`, in the order declared.
7. **Android's two mappings**, over fifteen values from -1 to 1: they agree at -1, -0.5, 0, 0.2, 0.25, 1/3, 0.4, 0.5, 0.6, 0.8 and 1, and differ at 0.3 (Android's nearest level says medium, Material Components standard) and at 2/3, 0.7 and 0.75 (medium against high).

### Measured while building (2026-12-21)

**The start, counted again on the merged tree** (`origin/main` had not moved since `e4d1ea181`'s design commits). Two numbers moved: 136 tracked files name `ContrastLevel` (131), and 46 lines under `src` name `ContrastLevel.More` or `.Standard` (the count the design did not give). The 60 calls of `Resolve` that pass a contrast, the three places a token is derived leg by leg, the three writers that ask `DiffersAtMore` (four with `ThemeStylesheet`, which only reads the More pair) and `src/eQuantic.UI.Material` stating no pair above Standard are as designed.

**The android shell already logs its settings.** Task 4.2 asked for a log line when the shell builds its host. `PhotonActivity` has written `the host draws at {settings}` since #499, and `the system's settings reached the host (contrast)` when a change reaches a live host, so the check reads both and the shell needed no new line.

8. **Android emulator, API 36.1 (`eq_a11y`, Android 16), the Wallet sample** installed with `dotnet build samples/WalletMobile -f net10.0-android -t:Install`; the setting written with `adb shell settings put secure contrast_level <n>`, the host's settings read from `adb logcat -s Photon:I`:

   | `contrast_level` | The host's `Contrast` |
   |---|---|
   | 0.5, at start | `Medium` |
   | 0.5 (from 0) | `Medium` |
   | 1.0 | `More` |
   | 0.0 | `Standard` |
   | 0.7 | `More` (Android's own nearest-level rule would say medium) |
   | -1.0 | `Standard` |
   | 0.3, from 0.0 | no line: `Standard` stays `Standard`, so nothing reached the host |

   The app read at least 2/3 after 0.7 was written, so the system does not round the number to its nearest level before `UiModeManager.getContrast()` hands it over, and the two thresholds of "Android's two mappings" are the app's to choose between. **The A/B**: with `modes.Contrast > 0` kept, the run at 0.5 logs `Contrast = More`. **No restart this time**: in these runs the process (pid 7309) was the same before and after every change, the live host received `the system's settings reached the host`, and no new `host draws at` line followed within six seconds, where #499's measurement of 2026-12-19 saw the Wallet's activity relaunched at 1.0 (`Config changes=80000000`, which the system log shows here too). Whether the relaunch depends on the emulator image or on the state of the app is not settled here, and nothing in this change depends on it.

9. **The A/Bs, each run on the tree with one wrong line** (the host's lock, the filter the task names):

   | The wrong code | What failed |
   |---|---|
   | `WithMore` drops a leg equal to its Standard one, as the store did | `AMoreLegStatedEqualToItsStandardOne_IsNotReplacedByTheMediumLeg`, and the reference tones at Medium |
   | `WithMore` states both upper levels | `WithMedium_AndWithMore_GiveTheSameTokenInEitherOrder`, `ATokenThatStepsUpAtMoreAlone_…`, `TokensThatDifferAtOneLevel_AreNotEqual`, `WithOpacity_…` and the reflection test |
   | Medium answers Standard when unstated | `ATokenThatStatesOnlyMore_AnswersItAtMedium` and `AMediumPairStatedEqualToTheMoreOne_…` |
   | `WithOpacity` built from four legs | `WithOpacity_KeepsEverySixLegsAtHalfItsAlpha` and `EveryMemberThatAnswersAToken_KeepsAllSixLegsApart` |
   | the twin drops a leg equal to its Standard one | the three tests of `ColorTokenMembersConformanceTests` |
   | `EqJson` writes the Medium pair only when it differs from Standard | `AColorToken_CrossesWithTheFewestLegsThatSayIt_AndReadsBackEqual` for the tokens that state only More, only Medium, and step up at More alone |
   | `ThemeBridge` writes it so | `TheThemesJson_WritesTwoFourOrSixColours_AndReadsBackEqual` for the same three, and the Photon theme's no-six-colour test |
   | `Resolve` has no Medium arm | `AFillWhoseTokenStatesSixLegs_…` and `AChangeOfLevelAlone_…` at Dark, Medium, and `AtMedium_PhotonsDarkPrimary_PaintsTheMoreLeg` |
   | the stylesheet writes a block for Medium | `AThemeWhoseTokenStatesAMediumPair_WritesWhatItWritesWithoutIt` |
   | PhotonTheme gives `TextMuted` a Medium pair that is not its More one | `HandoffTokenPinTests.More` |
   | the twin's `equals` ignores the Medium legs | `color-token-levels.spec.ts`, "tells two tokens that differ at one level apart" |

10. **Decision 3's corner showed in the conformance suite.** A token that states only a Medium pair crosses as its More pair (the fewest legs that say what it paints), so a token revived in the browser paints the same six legs and states one pair fewer, and a `WithMore` asked of it moves the Medium leg too, where on .NET the Medium pair it stated stays. `ColorTokenMembersConformanceTests` reads that one token's six legs when it is revived, and every member when it is built in the browser; the corner is the design's own ("Two equal tokens can differ in what they state") and no code of the SDK's calls `WithMore` on a token it received.

11. **The web in a browser** (Chrome, the dashboard built from this tree, `tests/e2e/tests/contrast.spec.ts` unchanged: 3 passed). The dashboard's `/colors` screen, which draws the brand's specimen, painted the brand ink's Standard pair under `prefers-contrast: no-preference` and its More pair under `more`, in light (`#9a3a12`, `#5e1f04`) and in dark (`#f4a278`, `#ffd2ba`), and never its Medium pair (`#7c2d0b`, `#f9ba98`) in any of the four.

### What the larger token costs

The first frame of the desktop sample's gallery (its layout section, `StudioShell`) through `PhotonTester`, 1180 by 2400 dp, a fresh tester each time, three runs of twelve on the tree before this change (`bb843f529`, a disposable worktree) and three on this one, the lock held for each:

| | first frame (JIT included) | every later frame, median |
|---|---|---|
| before | 66.0, 71.6, 69.3 ms | 1.2 to 1.3 ms |
| after | 73.9, 68.9, 71.1 ms | 1.3 to 1.4 ms |

Within the noise of the runs (the first frame's spread before is 5.6 ms, the difference of the medians 1.8 ms): the larger token (28 bytes against 18) moves no frame this instrument can see, so the stated pairs stay four nullable legs and the shared-set fallback of "Risks" is not taken.

## What this change leaves

**A reduced level.** Material's curves have a value at -1 [M1] and CSS has `prefers-contrast: less` [C1]. No target selects either apart from a palette the person forces (see "What each author defines", 2), so a pair for it would be a value nothing paints. It is additive when one does: an appended member and one more optional pair, by the mechanism of this change, at any version.

**Material's own medium and high schemes.** With this change a token can hold them and Android selects them. `MaterialTheme` still states neither: its tones are fixed per mode, and the values of the two schemes come from each role's contrast curve, tone-delta pairs and background [M3], which the package does not have. That port, pinned against values Google's utilities compute, is a slice of its own, #2582. Until it lands no shipped theme has a Medium pair that is not its More pair, and Photon's never will: its language defines two levels.

**The person's own palette.** On Windows this change keeps what #499 delivered: a contrast theme selects `More`, and the frame is drawn in the theme's More pairs in the mode Windows reports for apps. That is not what Microsoft specifies, which is the person's eight colours in place of the theme's, whatever the mode [W1]. On the web the browser forces those colours itself, and what a page owes is the rest: a boundary where a fill was the only one, a focus ring that is not a shadow (`box-shadow` computes to `none` there [C2]), and system colours where a fill carries meaning. Both need the palette as a setting of its own, a theme's answer to it and a pass over the catalog, and neither is a pair on a token. The plan's open question 4 left it to #2456; it is a slice of #2450, #2583, since it holds for every theme on Windows and every page under forced colours, with or without Fluent. Not measured here: our pages under `forced-colors: active`. It is that slice's first task.

**A canvas's inks on the web** stay at their Standard pair at every level (`SvgCanvasPainter.Ink`: presentation attributes take no `var()`). That fence predates this change and is not widened by it.

## Risks

- **A larger token.** 28 bytes against 18, in every `BoxStyle` and every theme. The suites' own performance gates stay green (`CodeEditorPerfTests`, the spreadsheet's), and the first frame of the desktop sample's gallery is timed through `PhotonTester` before and after, the two numbers written here (tasks, group 1). If it moves, the stated pairs become one reference to a small immutable set of pairs, which changes no public member.
- **A fourth place that enumerates levels by hand.** Decision 4's test finds a derived token that drops a level, and decision 7's a paint that does. A writer that drops one is found by its round trip over the six shapes.
- **Equality that ignores what was stated** (decision 3's corner).
- **A contrast change still rebuilds the Android activity** (measured by #499's design on an Android 16 emulator: the system swaps its resource overlay). The host is built again at the new level, and the screen's state is lost as before. A host that outlives its activity is a decision of its own.

## Open

Settled on 2026-12-20 by the epic's session:

1. **Material's medium and high schemes** are [#2582](https://github.com/eQuantic/equantic-ui/issues/2582), under #1045 with the rest of Material 3. This change merges first.
2. **The person's own palette** is [#2583](https://github.com/eQuantic/equantic-ui/issues/2583), a slice of #2450, since it holds for every theme on Windows and every page under forced colours. Fluent's own nuances stay with #2456.
3. **The estimate** is 8 points on the board.

## Sources

Each read on 2026-12-20. "Source" means the file was read as text from its repository, not as a rendered page.

- [A1] Android, `UiModeManager` (`getContrast`, `addContrastChangeListener`, API 34): <https://developer.android.com/reference/android/app/UiModeManager>
- [A2] AOSP, `UiModeManager.java`, the hidden `ContrastUtils` (source): <https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/app/UiModeManager.java>
- [M1] material-color-utilities, `contrast_curve.ts` (source): <https://github.com/material-foundation/material-color-utilities/blob/main/typescript/dynamiccolor/contrast_curve.ts>
- [M2] material-color-utilities, `dynamic_scheme.ts` (source): <https://github.com/material-foundation/material-color-utilities/blob/main/typescript/dynamiccolor/dynamic_scheme.ts>
- [M3] material-color-utilities, `color_spec_2021.ts` (source): <https://github.com/material-foundation/material-color-utilities/blob/main/typescript/dynamiccolor/color_spec_2021.ts>
- [M4] Material Components for Android, `ColorContrast.java` (source): <https://github.com/material-components/material-components-android/blob/master/lib/java/com/google/android/material/color/ColorContrast.java>
- [M5] Material Components for Android, `docs/theming/Color.md`, "Contrast Control" (source): <https://github.com/material-components/material-components-android/blob/master/docs/theming/Color.md>
- [F1] Flutter, `MediaQueryData.highContrast`: <https://api.flutter.dev/flutter/widgets/MediaQueryData/highContrast.html>, and `media_query.dart` (source): <https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/media_query.dart>
- [F2] Flutter, `MaterialApp.highContrastTheme`, `app.dart` (source): <https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/app.dart>
- [F3] Flutter, `ColorScheme.fromSeed`: <https://api.flutter.dev/flutter/material/ColorScheme/ColorScheme.fromSeed.html>
- [F4] Flutter, `cupertino/colors.dart` (source): <https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/cupertino/colors.dart>
- [P1] Apple, `UIAccessibilityContrast`, from the page's data: <https://developer.apple.com/documentation/uikit/uiaccessibilitycontrast>
- [P2] Apple, SwiftUI `ColorSchemeContrast`, from the page's data: <https://developer.apple.com/documentation/swiftui/colorschemecontrast>
- [P3] Apple, `NSWorkspace.accessibilityDisplayShouldIncreaseContrast`, from the page's data: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshouldincreasecontrast>
- [P4] Apple, Human Interface Guidelines, Color, from the page's data: <https://developer.apple.com/design/human-interface-guidelines/color>
- [W1] Microsoft, "Contrast themes" (source of the Learn page): <https://learn.microsoft.com/windows/apps/design/accessibility/high-contrast-themes>
- [C1] CSS, Media Queries Level 5, sections 12.3 and 12.4: <https://drafts.csswg.org/mediaqueries-5/>
- [C2] CSS, Color Adjustment Module Level 1, section 3: <https://drafts.csswg.org/css-color-adjust-1/>
- [C3] MDN, `prefers-contrast` (source), and its compatibility data (Chrome 96, Firefox 101, Safari 14.1; `forced-colors` Chrome 89, Firefox 89, Safari 16): <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/At-rules/@media/prefers-contrast>
- [C4] Chromium, `ui/native_theme/os_settings_provider.cc`, `os_settings_provider_android.cc`, `os_settings_provider_mac.mm`, `os_settings_provider_win.cc`, and `AccessibilityStateDelegateImpl.java` (source): <https://chromium.googlesource.com/chromium/src/+/refs/heads/main/ui/native_theme/>, <https://chromium.googlesource.com/chromium/src/+/refs/heads/main/ui/accessibility/android/java/src/org/chromium/ui/accessibility/AccessibilityStateDelegateImpl.java>
- [N1] .NET MAUI, `AppThemeBinding.cs` (source): <https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/AppThemeBinding.cs>

Not reached: <https://m3.material.io> answers a page with no content to a fetch that runs no script, as it did for the plan. Material's levels are taken from Google's libraries instead ([M1] to [M5], [A2]), and the claim that its guidelines name three is Flutter's sentence [F3], not the guideline's own page.
