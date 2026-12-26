# Design

Slice 7 of feature #2450. The plan's decision M3 stands: a type role states how it grows, by the
platform's curve, by a linear growth with a ceiling, or by stops, and one function resolves it. This
page makes each of the three exact against its author, says what the SDK's structure could not reach
and how it changes, and says how each target sets type at the person's text size. Every claim about a
design system, a framework or a platform names its page in "Sources", read on 2026-12-20. What needed
a device this session could not drive is under "Not driven".

## Prior art

**Flutter** replaced a number with a function. `MediaQueryData.textScaleFactor`, a `double`, "exists
only for backward compatibility purposes" beside `textScaler`, a `TextScaler` whose `scale(fontSize)`
answers the scaled size [F1].
The system's one, `SystemTextScaler`, calls `PlatformDispatcher.scaleFontSize`, which asks the
embedder for the scaled size of each whole font size, keeps the answers, and draws a straight line
between two whole sizes; where the platform sends no configuration it multiplies by the factor [F2][F3].
Two system scalers are equal when their factors are, "as their `scale` methods produce the same
output". It got there because Android 14 stopped scaling by one number. What it costs the people who
use it:

- A style states a size and nothing about how the size grows. A heading that should stop growing is
  handed a clamped scaler (`TextScaler.clamp`) at each place it is used.
- On iOS the scaler is Body's ratio for every size (slice 2's design read the embedder's table), so
  a text of 34 is 34 × 53/17 = 106 at the largest accessibility size, where Apple sets its Large
  Title, 34 at the default, at 60. A scaler is handed a size and no style, so it cannot hold a table
  per style.

**Jetpack Compose** carries the same function as `FontScaling`: `TextUnit.toDp()` answers
`FontScaleConverterFactory.forScale(fontScale).convertSpToDp(value)` when the curve is active and
`value × fontScale` otherwise [C1]. Its converter is a copy of the platform's tables inside the
library (`androidx.compose.ui.unit.fontscaling`), five of them where AOSP's `main` holds eight
[C2][A2]. Where both were computed here (14 scaled pixels at 1.1 and at 1.2) the copy's
interpolation and the platform's newer tables agree, at 15.6 and 17.2. The cost is whose tables are
in effect: an app's sizes follow the version of the library it was built with, whatever the device's
own say.

**SwiftUI** grows a custom size by one of Apple's own curves: `Font.custom(_:size:relativeTo:)`
"scales relative to the given `textStyle`", and `ScaledMetric` "scales a numeric value" [S1][S2].
UIKit's `UIFontMetrics` is the same idea one layer down, and `UIFontMetrics.default` "uses the body
style" [P3].

**.NET MAUI** has one flag, `Font.AutoScalingEnabled`. With it, iOS answers
`UIFontMetrics.DefaultMetrics.GetScaledFont(font)` and Android states the size in scaled pixels
(`ComplexUnitType.Sp`); without it Android states it in `Dip` [M1]. So a font grows as the platform
grows it, or not at all, and a role that should stop early has no way to say so.

**Blazor** has no model for type: a component's text is an element and the stylesheet the app wrote,
so it grows with the browser's font size where the app wrote `rem` and not where it wrote `px`. No
claim is made here about its templates (the stylesheet could not be fetched at the path tried).

**What this design does better or differently:**

1. **How a size grows is stated with the size.** A `TypeStyle` carries its scaling, so a role, a
   slot's style and a style written at a call site each grow as their author said, with no wrapper
   at the place they are used.
2. **A table per style is data.** Apple's sizes at each of its twelve text sizes are twelve stops,
   which neither Flutter's scaler nor MAUI's flag can state.
3. **The platform's own curve is asked of the platform.** Compose copies Android's tables; this
   design calls the platform's converter, so the device's own tables are the ones in effect, on a
   vendor's build and on a version not released yet.
4. **One model on the web.** The same three forms lower to CSS the browser resolves, with no script.

Flutter's idea is taken whole on one point: the person's text size is a function and not a number.
`docs/FLUTTER-PARITY.md` has the row (`MediaQueryData`'s `textScaler`, beside `SystemSettings`); this
change rewrites it.

## What each author states

**Apple.** "A text style specifies a combination of font weight, point size, and leading values for
each text size", and the typography page prints them for eleven styles at twelve sizes [P1]. Three
of them, size/leading, from `xSmall` to `AX5`:

| Style | xS | S | M | L | xL | xxL | xxxL | AX1 | AX2 | AX3 | AX4 | AX5 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Large Title | 31/38 | 32/39 | 33/40 | 34/41 | 36/43 | 38/46 | 40/48 | 44/52 | 48/57 | 52/61 | 56/66 | 60/70 |
| Body | 14/19 | 15/20 | 16/21 | 17/22 | 19/24 | 21/26 | 23/29 | 28/34 | 33/40 | 40/48 | 47/56 | 53/62 |
| Caption 2 | 11/13 | 11/13 | 11/13 | 11/13 | 13/18 | 15/20 | 17/22 | 20/25 | 24/30 | 29/35 | 34/41 | 40/48 |

Two things follow. A style has its own curve (Body grows 3.12 times, Large Title 1.76). And the
leading is not the size's ratio: Body is 14/19 (1.357), 17/22 (1.294) and 53/62 (1.170), so a line
box that "grows with the glyphs" is not Apple's. "macOS doesn't support Dynamic Type", and its
built-in styles are one fixed table (Body 13/16) [P1].

**Android.** From Android 14 "the system applies a nonlinear scaling curve", "`fontScale` … should be
used for informational purposes only because fonts are no longer scaled with a single scalar value",
and `TypedValue.applyDimension()` is how a size is converted [A1]. The curve is a table per font
scale from 8 to 100 scaled pixels, a straight line between two entries, tables for 1.05, 1.1, 1.15,
1.2, 1.3, 1.5, 1.8 and 2, a table interpolated between two of them for a scale in between, and the
plain factor below 1.04 and above 2 [A2][A3]. From those tables, computed for this page:

| Scaled pixels | at 1.3 | at 2 | twice the size |
|---|---|---|---|
| 11 | 14.3 | 22 | 22 |
| 14 | 18.8 | 26 | 28 |
| 16 | 20.2 | 28 | 32 |
| 22 | 25 | 35 | 44 |
| 28 | 28.8 | 37.33 | 56 |
| 45 | 45 | 51.29 | 90 |

The tables are the platform's and have changed since Android 14, which shipped five of today's
eight (the tag `android-14.0.0_r1` has none for 1.05, 1.1 and 1.2) [A5], and a `TextView`
"automatically corrects the `lineHeight` so that your intended proportions are preserved" [A1]. So the exact answer is the device's, asked at the moment a text is sized.

**Material 3.** Its type scale is stated in scaled pixels (Compose's `TypeScaleTokens`) and in `rem`
on the web (`body-large-size: 1rem`, `body-large-line-height: 1.5rem`, `body-large-tracking:
0.03125rem`) [G1][G2]. Material states no curve of its own: each implementation grows the type as its
platform does.

**Fluent 2.** On the web its sizes are `px` tokens (`fontSizeBase300: '14px'`), which a browser's font
size does not move [W1]. On Windows, WinUI grows a size by
`s + max(18 − e × ln(s), 0) × (f − 1)`, the factor `f` from 1 to 2.25 [W2][W3]: 12 becomes 26.06 at
2.25, 14 becomes 27.53, 24 becomes 35.7. It is linear in the factor, with a growth that depends on
the size. The system itself gives a custom renderer nothing but the factor: "DirectWrite, GDI, and
XAML SwapChainPanels do not natively support text scaling" [W3].

**The web.** A browser's own font size sets the root's `font-size`, which `rem` reads. The system's
text size reaches a page only where the browser offers the opt-in `<meta name="text-scale"
content="scale">`, which "opts the page in to having the `<html>` root element's initial `font-size`
scale in proportion to OS and browser-level text scale settings" and "on mobile platforms, this is
not the case by default" [X1]. Chrome supports it from 146 and `env(preferred-text-scale)` from 138;
Firefox and Safari support neither [X2]. The CSS working group's explainer records the rest: "Chrome
on Android – usually no effect", "Safari on iOS – no effect on sites", on Windows "Chrome, Edge and
Firefox all do a full browser zoom", and "macOS – no effect" [X3].

## The start, measured (2026-12-20, at `e4d1ea181`)

| What | Where | Today |
|---|---|---|
| The rule | `Theme/Typography.cs`, `ScaledSize` and `ScaledLineHeight` | `Size × min(max(factor, 0.5), MaxScale)`, rounded to 0.5dp; the line box by the same factor and the same step |
| Who calls it | `git grep ScaledSize\|ScaledLineHeight -- src` | each shell's text service (CoreText, DirectWrite, Android) four times, the stand-in measurer, the layout's run measure, two components at three places (`CodeNoteBuilder`, `CodeCompletionView`) and the web's run override. `BarChart` multiplies a line height by the factor itself, twice, past the role's ceiling |
| The factor | `SystemSettings.TypeScale`, a `float` (#499) | iOS hands Body's ratio, Android `Configuration.fontScale`, Windows the text size setting, macOS 1 |
| The web's roles | `TokenCss.FontSize`, `ThemeStylesheet.cs` | `px`, or `clamp(min, Nvw, max)` for a fluid size; the line box in `px` |
| The web's runs | `WebLoweringVisitor.Text.cs`, `lowering/text.ts` | `px` of the size rounded to 0.5, by hand in the twin |
| The web's frame | `MarkupHost`, `photon-context.ts` | a type scale of 1, a parameter nothing reads from a browser |
| The fences | `style-coverage.web.baseline.txt` | two lines, `BoxStyle.Content.Type.MaxScale` and `Text.styleOverride.MaxScale`, each "fence #343: the server lowers text at no text scale" |
| The 0.5 step | `TextRasterCache.cs` | text is one raster per block, keyed by content, style, type scale and width; `git grep -il atlas -- src/eQuantic.UI.Native.*` finds icon rasterizers only. No glyph atlas holds sizes, and a fluid heading is already set at sizes off the step |
| Material's ceilings | `MaterialTheme.cs`, `Type` | 1.2, 1.25, 1.3 and 1.4 per role, which Material states nowhere |
| The handoff | `docs/design/proposals.json`, `typeScaling` | a growth and a ceiling per role, `status: request`; `tokens.json` carries `maxScale` per role |
| Tracking on Photon | the three shells' text services | none reads `TypeStyle.Tracking` (`git grep -i "tracking\|kern\|letterSpacing"` over the three files finds nothing); only the stand-in measurer adds it |
| A role under a `Theme` | `openspec/specs/typography`, "The nearest theme sets the faces…" | "with the role cut by the app's theme and the face given by the nearest theme": the plan's G16, stated by a spec |

## Decisions

### D1. Three ways to grow, and why they are enough

```csharp
public enum TypeScalingKind : byte { Platform = 0, Linear = 1, Stops = 2 }
public readonly record struct TypeStop(float Scale, float Size, float LineHeight);
public readonly record struct TypeScaling   // default(TypeScaling) is Platform
{
    public static TypeScaling Platform { get; }
    public static TypeScaling Fixed { get; }                       // Linear(0, 1)
    public static TypeScaling Linear(float growth, float ceiling = float.PositiveInfinity);
    public static TypeScaling Stops(params IReadOnlyList<TypeStop> stops);
    public TypeScalingKind Kind { get; }
    public float Growth { get; }
    public float? Ceiling { get; }                               // null: none
    public IReadOnlyList<TypeStop> Table { get; }
}
public readonly record struct TypeStyle(float Size, float LineHeight, FontWeight Weight, float Tracking,
    TypeScaling Scaling, bool Mono = false, bool Italic = false, FontFamily? Family = null);
```

Each author's behaviour, and the form that says it exactly:

| Author | Its behaviour | The form |
|---|---|---|
| The handoff (Photon) | `base × min(clamp, 1 + growth × (s − 1))`; "line height keeps its ratio to the size; tracking does not change" | `Linear(growth, ceiling)` |
| Apple | a size and a leading per style at each text size | `Stops`, twelve of them, each a factor, a size and a line box |
| Material 3 | scaled pixels, grown by the platform | `Platform` |
| Android | the converter's tables | `Platform`, answered by the device (D3) |
| Fluent 2 on Windows | `s + max(18 − e ln s, 0)(f − 1)` | `Linear((18 − e × ln s) / s)` with no ceiling: linear in the factor, so exact |
| Fluent 2 on the web | `px` | `Fixed` |
| A brand | its own | any of the three |

A stop carries its line box because Apple's leading is not the size's ratio. A linear growth takes no
ceiling by default because WinUI's has none. `Fixed` exists because Apple's Caption 2 at the small
sizes, a tab's title ("they don't expect the tab titles to increase in size" [P1]) and Fluent's web
tokens all need it, and a growth of 0 says it with no fourth kind.

The type follows `SizeValue` and its `SizeKind`: one value and a kind, appended to as a language
needs, pinned by `EnumValueAbiTests`. A record struct, so `default(TypeStyle)` grows by the
platform's curve, and every constructor and `OfSize` ask for the scaling with no default: `TypeStyle.OfSize` took
`maxScale = 1.3f`, Photon's reading ceiling written into the vocabulary, and a ceiling of 1.3 on a
style that stated none keeps a person at 200% from the text size they asked for.

A table states the role at a factor of 1, and that stop is the style's own size and line box:
`TypeStyle` refuses a table whose stop at 1 says otherwise, `WithStops(…)` builds a style from its
table, and `WithSize` scales the table with the size.

### D2. One resolution, and no step

Let `s` be the factor and `P(x)` the size the platform sets a text of `x` dp (D3).

| | Size | Line box | Tracking |
|---|---|---|---|
| `Platform` | `P(Size)` | `LineHeight × P(Size) / Size` | `Tracking × P(Size) / Size` |
| `Linear(g, c)` | `Size × k`, `k = min(c, 1 + g × (max(s, 0.5) − 1))` | `LineHeight × k` | `Tracking` |
| `Stops` | the straight line between the two stops `s` stands between; the first stop's below it, the last's above | the same, over the stops' line boxes | `Tracking × size / Size` |

`ScaledSize`, `ScaledLineHeight` and a new `ScaledTracking` read one private resolution. The line box
of `Platform` keeps its ratio because that is the platform's own rule on Android [A1], what `rem` does
on the web, and what a ratio means on Apple. The tracking of `Linear` stays because the handoff says
so; elsewhere it keeps its ratio, as `em` and scaled pixels do.

**The 0.5dp step goes.** The handoff asked for it "to bound glyph memory" in an atlas of sizes from 8
to 40. The engine has no such atlas (the table above), a fluid heading is already set off the step,
and the step would draw Android's 18.8dp at 19 and its 9.2dp at 9. It also made the web and Photon
disagree by construction: CSS computes 36.55px where the step gave 36.5. `docs/design/README.md` records the divergence from the handoff's engine note.

### D3. The person's text size is a function, carried as one value

A number cannot say Android's answer (14 becomes 18.8 and 45 stays 45 at one font scale), so
`SystemSettings.TypeScale`, a `float` since #499, cannot reach it. The structure changes:

```csharp
public sealed record TypeScale
{
    public static TypeScale None { get; }                                  // Proportional(1)
    public static TypeScale Proportional(float factor);
    public static TypeScale OfPlatform(float factor, Func<float, float> size);
    public float Factor { get; }
    public float SizeOf(float size);                                       // P(x)
}
```

It stands wherever the `float` stood: `SystemSettings.TypeScale`, `ComponentContext.TypeScale`,
`LayoutContext.TypeScale`, the text services' `Measure` and `Rasterize`, the raster cache's key, and
`TypeStyle.ScaledSize(TypeScale)`. Every call keeps its shape and no site can forget the platform,
because the function is inside the value it already passes.

The alternatives, and why not:

- **A member on `ITextMeasurer`.** Smaller, and the plan's own words ("through the shell's text
  service"). But `TypeStyle.ScaledSize(float)` would stay public and answer wrong for a `Platform`
  style on Android, and the components that compute a row's height from a style, at three places,
  would need a second way to ask. Two answers to one question is the defect `EffectiveTypeStyle` was written to
  end.
- **The tables as data in the settings.** A shell can only sample the platform's function (Flutter
  samples each whole size), and the converter's tables are not public, so a table would be an
  approximation wherever a vendor's knots are not whole numbers.
- **The tables copied into the SDK**, as Compose does. They are the platform's and have changed since
  Android 14.

`TypeScale` is a class so that no `default` holds a factor of 0, and a record so that two reads at
the same text size are equal: a shell keeps its function in a field and builds the value from it.
`PhotonTester` keeps its flat `typeScale` and gains `platformTypeSize`, so a test states a platform's
function on any machine.

### D4. What each shell hands

| Shell | Factor (as #499 left it) | `P(x)` |
|---|---|---|
| Android | `Configuration.fontScale` | `TypedValue.ApplyDimension(ComplexUnitType.Sp, x, metrics) / metrics.Density`, `metrics` the activity's, read at each call: the converter from Android 14, `x × scaledDensity` below [A4] |
| iOS | Body's size at the traits over Body's at the default, in single precision | `UIFontMetrics.DefaultMetrics.GetScaledValue(x, traits)` [P2][P3] |
| Windows | `UISettings.TextScaleFactor` | `x × factor`: the system gives a custom renderer nothing else [W3] |
| macOS | 1 (#1382 reads the setting it gained) | `x × factor` |
| The web, the server, an email | D5; 1; 1 | `x × factor`: `rem` is linear |

iOS computes its factor in single precision so that `14f / 17`, written in a table of stops, is the
bits the shell reports (measured below: the double quotient narrowed is the same single at all
twelve sizes, so this holds either way). WinUI's curve is Fluent's, a design language's, and a theme
states it per role with `Linear` (D1): the Windows shell does not carry a framework's formula as the
system's.

### D5. The web

**The unit.** The theme's stylesheet declares `:root { --eq-rem: 1rem; }`, the length 16dp of type
becomes at the person's text size, and every type size is a function of `var(--eq-rem)`. One
property, and not `rem` written out, because it is the one place a browser that needs another source
is answered (iOS, below), and a host that lowers a tree at a stated scale (`MarkupHost(typeScale:
TypeScale.Proportional(1.3f))`) writes it on its root, so the parameter means on the web what it means on Photon.

**The expressions**, `B` the size, `n` a number to six decimals:

- `Platform`: `calc(n(B/16) * var(--eq-rem))`.
- `Linear(g, c)`: `clamp(px(B(1 − g/2)), calc(px(B(1 − g)) + n(Bg/16) * var(--eq-rem)), px(Bc))`. The
  floor is the size at a factor of 0.5, which is the resolution's own floor, so `clamp()` says both
  ends. No ceiling is `max(floor, calc(…))`. A growth of 0 is `px(B)`, today's bytes. A growth of 1
  has no `px` term.
- `Stops`: `calc(px(v₀) + clamp(0px, calc((var(--eq-rem) - px(16s₀)) * n(m₀)), px(v₁ − v₀)) + …)`, one
  ramp per stretch, stretches on one line written as one (Apple's Body is one line through the
  origin: it is 17 times the factor at every stop), flat ones left out. No length is divided by a
  length.

The line box is the unitless ratio for `Platform` and `Linear`, as a fluid size's already is, and a
sum of ramps over the stops' line boxes for `Stops`. The tracking is `em` at the style's ratio,
except `Linear`, which stays `px`. `TokenCss` and its twin write the same bytes from one description
of the expression.

**The opt-in.** The app shell gains `<meta name="text-scale" content="scale">` (`served-document`).
With it Chrome 146 and later sets the root from the system's text size; a browser that does not know
it ignores it.

**iOS, where neither the tag nor the environment variable exists.** WebKit has had a font keyword for
it since 2015: `font: -apple-system-body` sets an element in the system's Body style [X4], whose
size "is different to the de facto 16px initial font-size" at the default text size [X3] (Apple's
Body is 17 there [P1]). The design takes it: under a rule that holds on iOS alone, the root is set in
that keyword and `--eq-rem` becomes `calc(1rem * 16 / 17)`. It is gated by its measurement (task 5.1,
in Safari on a simulator at each content size): whether `1rem` follows, which element may carry the
keyword without moving an app's own `rem`, and which test names iOS and not macOS, whose Body is 13
[P1]. If the measurement refutes it, the fidelity ladder's entry is written with what was measured,
and the page follows Safari's own text setting.

**The frame.** A component that computes geometry from a style (a code block's row) needs the text
size as a value. One module, `utils/type-scale.ts`, puts a hidden probe `var(--eq-rem)` wide in the
document, reads its width over 16, and follows it with a `ResizeObserver` (measured: one call per
change of the root's font size). The page hydrates at 1, as the server built it, settles to the
browser's answer in one render, and a guard reads the runtime's source for a second read, as
`reduced-motion-guard.spec.ts` does. No cookie carries it to the server, as none carries the motion
setting (#499's design, D5): the type itself is right from the first byte, and only computed geometry
waits for the settle.

### D6. A size that follows the window

`clamp(min, Nvw, max)` has a share of the window that no text size can multiply without dividing a
length by a length. So its two ends grow and its middle follows the window:
`clamp(grown(min), Nvw, grown(max))`, where `grown(x)` is D5's expression for a size of `x`. Photon
resolves the same rule in `AtWindow(windowWidth, scale)`, which answers a style whose scaling is
`Fixed`, so the text service does not grow it twice. `WithFluidSize` refuses a style that grows by
stops: a table states its sizes and a window cannot state others. #2478's form, a size at two window
widths, has an intercept that grows, and is the full answer.

### D7. The shipped themes, and the handoff

`PhotonTheme` states the handoff's pair per role: Display 0.3/1.15, Heading 0.5/1.4, Title and
TitleSmall 0.8/1.6, BodyL, BodyM, Label, Caption and LabelSmall 1/2, Overline 0.6/1.4.
`docs/design/tokens.json` carries `growth` and `clamp` where it carried `maxScale`,
`HandoffTokenPinTests` reads both, and `proposals.json` keeps only what #2479 owes
(`modeSwitchFrom`). `MaterialTheme` states `Platform` for every role and loses its four ceilings.
`Markdown`'s code style takes its prose's scaling through `WithSize`.

### D8. The wire, the twins and the surface

- The theme's JSON: a type style's fifth value is its scaling, `0` for `Platform`, `[growth,
  ceiling]` with `null` for none, or the list of stops, each `[scale, size, lineHeight]`.
  `ThemeBridgeTests` pins it.
- `value-types.ts` gains `TypeScaling`, `TypeStop` and `TypeScale` and loses `maxScale`;
  `theme-bridge.ts`, `theme-slots.ts`, `nodes.ts`, `component-boundary.ts`, `core/types.ts`,
  `photon-context.ts` and the generated design system follow.
- `PublicAPI.Unshipped.txt` of `eQuantic.UI.Primitives`: `*REMOVED*` for `TypeStyle.MaxScale`, the
  constructor, its `Deconstruct`, `OfSize`, `ScaledSize(float)`, `ScaledLineHeight(float)`,
  `AtWindow(float)`, the `float` of `SystemSettings.TypeScale` and of `ComponentContext.TypeScale`,
  each with the line that replaces it, beside the four new types. The native track's lines are
  experimental. The developer surface outside C# does not move.

## Each target, and what holds it

| Target | How a text is sized | What fails when it is not |
|---|---|---|
| The web | CSS, from `var(--eq-rem)`: no script sizes type | the cross-pin of the computed size against `ScaledSize`, for every role of the shipped themes and of Apple's styles at three text sizes (task 5.9); the string of each form, equal on the server and in the runtime |
| The web's frame | one module reads the unit and follows it | the guard that reads the runtime's source for a second read |
| Photon, every shell | the text service calls `ScaledSize(scale)`, and the scale carries the platform's function | `SystemSettings.TypeScale` is `required` and a `TypeScale` has no public constructor and no `default`: a shell states `Proportional` or `OfPlatform`, by name |
| Android, iOS | the platform's function | a `Platform` text measured on the device against the platform's own answer (task 4.6) |
| An email | each style at its own size, in `px` | `EmailRendererTests`; the email's coverage baseline keeps its fence, renamed |
| Every realizer | reads `TypeStyle.Scaling` | the style coverage suite: the web's two `fence #343` lines go, and a member a realizer stops reading fails, naming both |
| The themes | the handoff's pairs; the platform's curve | `HandoffTokenPinTests`; `EnumValueAbiTests` for the kind; `ThemeBridgeTests` for the wire |

**What a target itself cannot do**, each a limit of a platform and the only fallbacks declared:

- **A text size on macOS**: "macOS doesn't support Dynamic Type" [P1]. The shell states what it reads
  (1, until #1382 reads the setting the system gained).
- **The system's text size in Firefox and in desktop Safari**: neither supports the opt-in nor the
  environment variable [X2]. The page follows the browser's own font size there.
- **The system's text size in Safari on iOS**: reached through the Body keyword if task 5.1 confirms
  it, and declared here with its measurement if it does not.
- **A platform's function in a browser**: Chrome on Android applies the font scale to the root as a
  factor [X1]. Android's tables size a Photon app's type and not a page's, which is also what
  Material's own web tokens do [G2].

## Where this departs from the plan, and from the handoff

1. **`SystemSettings.TypeScale` changes its type.** The plan left it a number and put Android's curve
   "through the shell's text service". D3 says why a value that carries the function is the
   structure that holds.
2. **iOS hands a function too.** The plan named Android alone. Apple's own way to scale a size that
   is not a text style is `UIFontMetrics`, and asking it is exact by construction.
3. **A stop carries a line box.** The plan's stops were sizes. Apple's leading says otherwise.
4. **The 0.5dp step goes** (D2), against the handoff's engine note.
5. **The web's unit is a custom property**, and iOS is reached through it, where the plan declared
   the page "follows the browser's own font size setting" there.
6. **G16 is its own slice.** The plan gave this slice a first task, "the test G16 asks for". The
   `typography` spec already states it (the table above), so nothing is left to show, and the change
   that closes it, a role cut by the nearest `Theme` on Photon and scoped on the web, rewrites a
   shipped requirement and both lowerings. It is #2585, under #2450, to land after
   this one, on the writer this change builds: a role's class reads its expressions through
   variables a `Theme` sets on its child, as its faces are.
7. **The estimate.** The plan gave 8 points. With the type of the text size, two shells' functions,
   the web's unit, frame and opt-in, it is 13, without G16.

## What this change leaves, named

- **Rows that stack from a factor of 1.5**: #2479.
- **A role under a `Theme`** (G16): #2585.
- **Tracking on Photon.** No shell's text service draws `TypeStyle.Tracking`. Found here, not this
  slice's: `ScaledTracking` is what a shell reads when it does.
- **Fluent's and Apple's themes.** This change makes them expressible and ships neither: #2456 states
  WinUI's growth per role, and the Apple language its tables.

## Measured for this design

- **CSS, in Chrome 159 (headless, 2026-12-20).** The ten handoff roles in D5's `clamp()` form and
  four of Apple's styles in its ramps, at eighteen root sizes from 12px to 36px: the computed size
  and line box differ from the arithmetic by at most 0.0001px. Apple's Body, Large Title, Caption 2
  and Subhead computed their table, size and leading, at all twelve sizes. Through
  `var(--eq-rem)`, and through a second variable set on an ancestor, the answers were the same.
  `env(preferred-text-scale)` resolved (to 1).
- **A probe followed by a `ResizeObserver`, same browser, driven in real time over the DevTools
  protocol.** A hidden element `1rem` wide reported 16, then 18, 21, 24 and 27 as the root's font
  size was set to each: one call per change.
- **Single precision.** `n / 17` for Apple's twelve Body sizes is the same single whether divided in
  single or in double and narrowed.
- **Apple's tables**, parsed from the page's data: eleven styles at twelve sizes, as printed above.
- **Android's tables**, read from AOSP's `main`, and the six rows above computed from them.
- **WinUI's formula**, read from `microsoft-ui-xaml` at `ce8220b26304`: the code multiplies
  `ln(s)` by `e` and adds 18, where its comment writes 2.5 and 15.
- **The tree**, by the commands the table names.

## Measured while building (2026-12-21)

**iOS, `UIFontMetrics` against Body's ratio (task 4.1).** An iPhone 17 simulator (iOS 27.0), a process spawned in it
(`xcrun simctl spawn`) calling `UIFontMetrics.default.scaledValue(for: x, compatibleWith: traits)` at each of the twelve content
size categories, beside `x` times Body's ratio (`Body at the size / Body at Large`). Setting the system's size with
`xcrun simctl ui <device> content_size accessibility-extra-extra-extra-large` gave the same answer as explicit traits (17 became 48).
**They are not the same.** The function is not a ratio at all, and is lower than Body's ratio at every size above the default:

| Size | xS | S | M | L | xL | xxL | xxxL | AX1 | AX2 | AX3 | AX4 | AX5 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Body's ratio | 0.8235 | 0.8824 | 0.9412 | 1 | 1.1176 | 1.2353 | 1.3529 | 1.6471 | 1.9412 | 2.3529 | 2.7647 | 3.1176 |
| 11, by the function | 9.667 | 10 | 10.667 | 11 | 12 | 13 | 14.667 | 17 | 20 | 24 | 28 | 31 |
| 17, by the function | 14.667 | 15.333 | 16.333 | 17 | 18.667 | 20 | 22.333 | 26.333 | 31 | 37 | 43.333 | 48 |
| 17, by Body's ratio | 14 | 15 | 16 | 17 | 19 | 21 | 23 | 28 | 33 | 40 | 47 | 53 |
| 34, by the function | 29.333 | 31 | 32.333 | 34 | 37 | 40.333 | 44.667 | 52.667 | 61.667 | 74.333 | 86.667 | 95.667 |
| 34, by Body's ratio | 28 | 30 | 32 | 34 | 38 | 42 | 46 | 56 | 66 | 80 | 94 | 106 |

So the shell does hand the platform's function, as D4 says, and a `Platform` text of 17 is set at 48 at the largest size, where Apple's
Body is 53: a role that must be Apple's Body states Apple's table (`Stops`), which is what the table is for.

**Safari on iOS (task 5.1, D5).** The same simulator, Mobile Safari, a served page that reported its computed values to a local
server, at each of the twelve sizes (and once in desktop Safari on this machine):

- With nothing set, the root stays at 16px and `1rem` is 16 at every size: "no effect on sites" is measured.
- With `html { font: -apple-system-body }` the root's computed font size is 14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47 and 53: Apple's Body
  column, exactly, and `1rem` follows it.
- **The keyword can be carried by `body`, and the root stays at 16px.** `@property --eq-rem { syntax: "<length>"; inherits: true }` with
  `body { font: -apple-system-body; --eq-rem: calc(1em * 16 / 17) }` computed `--eq-rem` at 13.171875, 14.109375, 15.046875, 16, 17.875,
  19.75, 21.640625, 26.34375, 31.046875, 37.640625, 44.234375 and 49.875 (WebKit's layout units are 1/64 px: 13.1765, 14.1176, 15.0588, 16, 17.88,
  19.76, 21.65, 26.35, 31.06, 37.65, 44.24 and 49.88 exactly), while `1rem` stayed 16. So no other element than the root is needed to avoid
  moving an app's own `rem`, and the design's accepted side effect (Open, 2) is not taken: the body carries it. What moves is `em` and the
  default text size of the body, which is Apple's Body.
- The test that holds on iOS and not on macOS: `@supports (-webkit-touch-callout: none)`. `CSS.supports` answered true on the iPhone and false in
  desktop Safari (whose keyword computes 13px); `(hover: none) and (pointer: coarse)` is true on the iPhone and false there as well, but it is
  also true on Android, which has no keyword. `ThemeStylesheet` writes the rule under it, after the body rule, and says the face again since the
  shorthand resets it. A browser that does not know `@property` (Safari before 16.4) would resolve `1em` at each use: not guarded, named here.

**The dashboard at 130% (task 6.4), looked at.** The sample served from its build and opened in headless Chrome with its own default font size set in its
preferences, 16px and 21px (a factor of 1.3125, the nearest whole pixel to 130%), 1280px wide. At 21px every text is larger, and as the roles say: the
page title and the stat figures (Display and Heading, which grow 0.3 and 0.5) grow by a fifth, the body, labels and captions (growth 1) by the full
31%, and the chrome's fixed boxes (the sidebar's rows, the pills, the toggle) keep their geometry, so a label that no longer fits is cut:
"Search worksp…" in the search box, the dates in the table ("09:…") and a card's method column running into the date beside it. That is the risk the
design names ("A layout that cannot fit overflows until #2479"), seen: the type is right and the rows that must stack at a larger size are #2479's. The 16px
page is the page as it was.

**Android, `TypedValue.applyDimension` (task 4.2).** Two emulators, a class run with `app_process` that makes the system `Resources` at a font
scale and reads `applyDimension(COMPLEX_UNIT_SP, x, metrics) / density` (density 2.625), with nothing set on the device. API 36: at 1.3, 11, 14, 16,
22, 28 and 45 become 14.3, 18.8, 20.2, 25, 28.8 and 45; at 2, 22, 26, 28, 35, 37.333332 and 51.285713, exactly the table the design computed from AOSP's
tables. API 28, below the converter: at 1.3, 14.299999, 18.199999, 20.8, 28.599998, 36.399998 and 58.5, and at 2 each size twice, so the size times
the scale, as the scenario for Android below 14 says. The shell asks the platform at each call, so both are what a device answers.

**Chrome for Android (task 5.6) was not driven to its end.** The emulator's Chrome is 134 (the opt-in is 146's), so the four runs recorded what
a browser without it does: the root's computed font size and `1rem` were 16px at a system font scale of 1 and of 1.3, with the tag and without it,
and `env(preferred-text-scale)` parsed (138's). "Chrome on Android: usually no effect" is measured for 134. The tag is inert there, so the route
is kept (a browser that does not know it ignores it) and the task is left unchecked: its scenario waits for a Chrome of 146 or later.

**The Wallet sample on the two phones (task 4.6, 2026-12-22).** The sample under `MaterialTheme`, whose roles grow by the platform's curve, with
three more texts of 11, 17 and 34, and one line logged by each text service saying the size it draws at. Android 16 (API 36, density 2.625) and an
iPhone 17 simulator (iOS 27.0):

- Android at a font scale of 2, changed while the app was in front: BodyM's 14 is drawn at **26** in a line box of 37.142857 (20 x 26 / 14), where twice
  would be 28; 11, 22, 28 and 45 are drawn at 22, 35, 37.333332 and 51.285713, the platform's own numbers above. The screen kept its state (the tab, a
  switch turned on, a counter at 4) in the same process, and a cold start at 2 gives the same sizes.
  With the shell handing `TypeScale.Proportional(fontScale)` in its place, the same 14 is drawn at **28** in a box of 40, live and on a cold start, and
  17, 34 and 45 at 34, 68 and 90, so a check for 26 fails. 11 is 22 either way: twice and the curve agree there, and a check on 11 alone would tell nothing.
- iOS at `accessibility-extra-extra-extra-large`, changed while the app was in front and again on a cold start: a text of 17 is drawn at **48** in a line
  box of 62.117645, 34 at 95.666664 and 11 at 31, as the function answers above. With the shell handing Body's ratio in its place
  (`TypeScale.Proportional`), 17 is drawn at 53 and 34 at 106, so a check for 48 fails.
- Looked at: every text is larger, and rows that hold one line cut it with an ellipsis (a name in the ledger, the balance beside its button), which is
  #2479's. The components' own labels (`Button`, `Chip`, `BottomNavigation`) stop at 1.3, as they state.

**What the build found, against the design:**

1. **A run's size grows as its paragraph does.** `EffectiveTypeStyle.Resolve(run, paragraph)` takes the run's size through `paragraph.WithSize`, so
   a run is set by its paragraph's scaling. The web writes the same: the paragraph's style (its override, else the theme's role) at the run's
   size, through `TokenCss.FontSize`, on the server and in the runtime (`lowering/text.ts`, `paragraphStyle`).
2. **A size that follows the window keeps its tracking at the style's ratio in every scaling.** `AtWindow` writes `Tracking × size / Size`, and the
   web `em`, also for `Linear`: the window sets the size, and the tracking follows it. A non-fluid `Linear` keeps `px` (the handoff).
3. **`TypeStyle`'s constructor validates the table through the property's initializer**, so `style with { Scaling = … }` is refused as the
   constructor is, and `with { Size = … }` on a style by stops is not (use `WithSize`, which scales the table).
4. **A scaling on the wire, both ways.** A scaling without a ceiling answers `null` in .NET (`Ceiling` is a `float?`), since JSON writes no
   infinity and a theme record that carried a style was refused; the theme's wire writes the same `null` (`ThemeBridge`). A `TypeStyle` that crosses as
   component state, or comes back through a Server Action, keeps its scaling: `TypeScalingJsonConverter` writes `{ kind, growth, ceiling, table }` and
   reads it back through the factories (`TypeStyleRoundTripTests`), where the browser's hydration spec now names the four members as singles (a size that
   crossed as `13.6` is the single the table holds).

**Found while its pull request was proved (2026-12-23):**

1. **A line's ratio is rounded up.** A browser keeps a line box in 64ths of a pixel and drops the rest, so a ratio rounded to the nearest
   millionth set 2,350 of 5,701 pairs of a size and a line a 64th short in Chrome, and what stood under them left the whole pixel
   (`check-cross-target-goldens`). `TypeCss.LineRatio` and its twin round up, unless the ratio is a whole number of millionths, and one pair of
   the 5,701 still falls short (62.5 in 81.5). `TypeScaleInTheBrowserTests` measures each role's box.
2. **`<meta name="text-scale">` crashes Chromium 145 where a script parses a page.** `DOMParser`, `createHTMLDocument` and an XHR's document bring the
   renderer down in 145.0.7632.6, with that one line for a document; a template, `innerHTML` and a navigation do not, nor do Chrome 159 and
   Firefox 146 in any form. No script of the SDK parses a page so, and the line stays: the browser suite, whose Chromium that is, parses a
   page without it (`tests/e2e/support/markup.ts`).

**Migration lines (the `*REMOVED*` lines of `eQuantic.UI.Primitives`):**

- `new TypeStyle(13, 18, FontWeight.SemiBold, 0, 1.3f)` is `new TypeStyle(13, 18, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f))`;
  `TypeStyle.OfSize(…, maxScale: 1.3f)` is `TypeStyle.OfSize(…, tracking, TypeScaling.Linear(1, 1.3f))`, and `OfSize` takes its scaling with NO default (a call that left it out grew with no ceiling: say `TypeScaling.Platform` for the platform's curve); `style.MaxScale` is `style.Scaling.Ceiling`.
- `context.TypeScale * x` is `context.TypeScale.Factor * x`, or `style.ScaledLineHeight(context.TypeScale)`; `new SystemSettings { TypeScale = 1.3f }` is
  `TypeScale = TypeScale.Proportional(1.3f)`; `ComponentContext(theme, 1.3f)` is `ComponentContext(theme, TypeScale.Proportional(1.3f))`.
- `style.ScaledSize(1.3f)` is `style.ScaledSize(TypeScale.Proportional(1.3f))`; `style.AtWindow(width)` is `style.AtWindow(width, TypeScale.None)`.
- A text service's `Measure(content, style, 1.3f, …)` and `Rasterize(…)` take a `TypeScale`.

**Migration lines of `eQuantic.UI.Web`**, whose `float typeScale = 1` is a `TypeScale? typeScale = null`:

- `WebRealizer.Lower(node, theme, 1.3f)` is `WebRealizer.Lower(node, theme, TypeScale.Proportional(1.3f))`.
- `new MarkupHost(theme, 1.3f)`, `MarkupHost.ForPage(theme, 1.3f)` and `MarkupHost.Structural(theme, 1.3f)` take the same value.
- `new VisualNodeComponent(node, theme, 1.3f)` is `new VisualNodeComponent(node, theme, TypeScale.Proportional(1.3f))`.

## After the pre-ship review (2026-12-22)

The review of `ff86b30e0` found six defects, all agreed, each fixed with a test that fails without it:

1. `Button` and `CodeBlock.MetricsFor` called `OfSize` with no scaling and took the default's growth with no ceiling. Both state `Linear(1, 1.3f)`, and `OfSize`'s scaling has no default now.
2. The TS `TypeStyle` constructor holds `Math.fround` of its size, line box and tracking, so a table written at 13.6/16.4 materializes, and the hydration spec names a scaling's members as singles.
3. `WithSize` over a table rounds every stop's line box to the half dp as the stop at 1 does, and a stop of the style's own size takes the new size itself (both languages; Apple's Caption 2 has four flat rows). `with { Size = … }` cannot be refused in an initializer: the `Scaling` doc says `WithSize` and `WithStops` are how a table is resized.
4. A run in a fluid paragraph is resized from the paragraph BEFORE its window was resolved (`Resolve(run, paragraph, original, theme)`), so a run that states a size grows as the paragraph's own scaling grows that many dp, as the web writes it.
5. **The code row, and what the web answers.** The server builds a page at a factor of 1 (it cannot know the browser's) and the browser's hydration builds at 1 too; `settleTypeScale` then reads the page's `--eq-rem` through a probe and renders again at the person's factor, and `context.TypeScale`, `MeasureText` and `MonoAdvance` all read that frame (`getPhotonTypeScale`). So after the first settle the row is `Round(ScaledLineHeight(context.TypeScale) * 1.15)`, and the gutter, caret, selection and notes read that one number. Until it settles the server's bytes hold the row at the factor-1 number while the type is already at the person's size: a price of the server not knowing, paid for one frame and named. The proof in Chrome at a default size of 24px holds the row to its line box (`ACodeRow_HoldsItsLineBox_AtADefaultFontSizeOf24`); the caret at column 40 in the real editor needs the hydrated page and is not driven here.
6. The TS twin of `ScopeTypeScale` is `scopeTypeScale` (`lowering/tree.ts`), called by `VisualNodeComponent.render`, so a tree lowered at a stated text size keeps `--eq-rem: 16 × factor px` through hydration.
   The variable is an atomic class on both sides, one of `StyleAtomizer.SubtreeVariables` beside the two face variables of #2300: the first
   version left it inline, and `mergeAtomicDeclaration`, which writes classes alone, dropped it, so the browser's render lost the text size the
   server had written. The runtime's spec found it; the entry in the shared atomizer fixture and `ATreeAtAStatedTextSize_HoldsTheUnitOnItsRoot_AsAClass`
   hold the two lists together.

Hardening in the same change: `TypeScaling.Linear` refuses a growth over 2 (a negative size at the factor 0.5), in both languages.

## After the first whole build (2026-12-22)

1. **`TypeScaling.Table` is null for a scaling with no stops, as `Ceiling` is.** The fix 2 above wrote the hydration spec's table by hand in the
   fixtures, and the compiler wrote none when they were generated: `Table` answered an empty list through a getter of its own
   (`field ?? EmptyTable`), and a reader of the assembly knows a property a value holds from one it computes by the getter the compiler
   generates (`StoredPropertyExtensions`). A theme's record whose style grows by a table crossed with every number of it as the double its text
   parses to, so `13.6` was not the size the style holds and the scaling did not equal the one the server built. An auto-property is the
   structural answer, and it has to be able to say "none". `ThemeBridgeTests.CuraType.Caption` and `theme-bridge.spec.ts` hold it: with the spec
   the old getter gave, the runtime's test fails.
2. **The look census reads a value with no member a style can set** (`TableSpans`, a layout's delegate) as data when it compares whole trees, and
   refuses it only where it reads looks: the guard added here refused a table's axis, which main reads. The vocabulary's seven types of that shape
   were listed by reflection, and `WebContent`, the one a node with no child holds, is content, as a drawing is.
3. **`lowering-strategies.spec.ts` reads each module's imports once.** It read the tree again for each lowering and passed vitest's 5 seconds on a
   busy machine, on main too (4.8 to 7.5 s here).

## Not driven

- **`UIFontMetrics.default` on a simulator**: driven; see "Measured while building".
- **`font: -apple-system-body` in Safari on iOS** (D5): driven; see "Measured while building".
- **`TypedValue.applyDimension` on an emulator**: driven, see "Measured while building".
- **The opt-in on Chrome for Android**: task 5.6.
- **A `.NET` run of the new functions**: they do not exist yet. The scenarios' numbers are the
  arithmetic; task 1.6 measures each on .NET and writes the digits .NET answers.

## Risks

- **Text grows on the web from this release**, in every app, by the browser's font size, and by the
  system's on Chrome for Android. A layout that cannot fit overflows until #2479. It is the person's
  setting honoured, and each role stops at its ceiling.
- **Every pinned stylesheet changes once**: the role classes, the overrides and the runs. The diff of
  each pin is read; a size that changed at a factor of 1 is a defect.
- **A size off the 0.5dp step at a factor of 1** (a run of 15.3dp was drawn at 15.5): the goldens
  that hold one move by under a pixel, and each is looked at.
- **`ComponentContext.TypeScale` is no longer a number.** An app that multiplied by it meets a
  compile error, and the line it writes is `context.TypeScale.Factor`, or better
  `style.ScaledLineHeight(context.TypeScale)`.
- **The largest sizes are large**: Apple's Large Title is 60dp. A raster of a long line at that size
  is big; the raster cache is bounded by count, not by bytes.

## Open

Settled on 2026-12-20 by the epic's session:

1. **Photon's own theme goes past a factor of 2.** The handoff stopped at 2 "until the atlas is larger", and there is no atlas, so its reason no longer holds: a role follows the factor the platform reports, up to iOS's 3.12.
2. **The iOS route's side effect** (D5) is accepted if task 5.1 finds no element but the root can carry the keyword: an escape hatch's own `rem` then follows the person's text size, which is what `rem` is for. If another element can carry it, that one is used. (Measured: the body can, so it does; see "Measured while building".)
3. **A table keyed by the factor** is read on the line between two of Apple's stops on Android and the web. It is the only continuous reading; the Apple language's package (#2454) may choose another.
4. **The estimate** is 13 points, and G16 is [#2585](https://github.com/eQuantic/equantic-ui/issues/2585). Tracking on Photon is [#2584](https://github.com/eQuantic/equantic-ui/issues/2584), with the Bug Hunter.

## Sources

Read on 2026-12-20.

- [F1] Flutter, `TextScaler`: <https://api.flutter.dev/flutter/painting/TextScaler-class.html>
- [F2] Flutter, `SystemTextScaler` in `media_query.dart`, at `c6699b11bc6f`: <https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/media_query.dart>
- [F3] Flutter's engine, `PlatformDispatcher.scaleFontSize`: <https://github.com/flutter/flutter/blob/master/engine/src/flutter/lib/ui/platform_dispatcher.dart>
- [C1] Compose, `FontScaling.android.kt`, at `9ca0b820a588`: <https://github.com/androidx/androidx/blob/androidx-main/compose/ui/ui-unit/src/androidMain/kotlin/androidx/compose/ui/unit/FontScaling.android.kt>
- [C2] Compose, `fontscaling/FontScaleConverterFactory.android.kt`, same revision: <https://github.com/androidx/androidx/blob/androidx-main/compose/ui/ui-unit/src/androidMain/kotlin/androidx/compose/ui/unit/fontscaling/FontScaleConverterFactory.android.kt>
- [S1] SwiftUI, `Font.custom(_:size:relativeTo:)`: <https://developer.apple.com/documentation/swiftui/font/custom(_:size:relativeto:)>
- [S2] SwiftUI, `ScaledMetric`: <https://developer.apple.com/documentation/swiftui/scaledmetric>
- [M1] .NET MAUI, `FontManager.iOS.cs`, `FontManager.Android.cs` and `Font.cs`, at `58945bf7765a`: <https://github.com/dotnet/maui/tree/main/src/Core/src/Fonts>
- [P1] Apple, Human Interface Guidelines, Typography, from the page's data (all 281,141 bytes, parsed): <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/typography.json>
- [P2] Apple, `UIFontMetrics` and `scaledValue(for:compatibleWith:)`: <https://developer.apple.com/documentation/uikit/uifontmetrics>, <https://developer.apple.com/documentation/uikit/uifontmetrics/scaledvalue(for:compatiblewith:)>
- [P3] Apple, `UIFontMetrics.default`: <https://developer.apple.com/documentation/uikit/uifontmetrics/default>
- [A1] Android 14, non-linear font scaling to 200%: <https://developer.android.com/about/versions/14/features#non-linear-font-scaling>
- [A2] AOSP, `FontScaleConverterFactory.java`, `main`: <https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/content/res/FontScaleConverterFactory.java>
- [A3] AOSP, `FontScaleConverterImpl.java` and `FontScaleConverter.java`, `main`: <https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/content/res/FontScaleConverterImpl.java>
- [A4] AOSP, `TypedValue.java`, `applyDimension`, `main`: <https://android.googlesource.com/platform/frameworks/base/+/refs/heads/main/core/java/android/util/TypedValue.java>
- [A5] AOSP, `FontScaleConverterFactory.java` at the tag `android-14.0.0_r1`: <https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-14.0.0_r1/core/java/android/content/res/FontScaleConverterFactory.java>
- [G1] Compose Material 3, `TypeScaleTokens.kt`: <https://github.com/androidx/androidx/blob/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/TypeScaleTokens.kt>
- [G2] Material Web, the type scale's tokens, version 0.192, at `86a9ab8b346e`: <https://github.com/material-components/material-web/blob/main/tokens/versions/v0_192/_md-sys-typescale.scss>
- [W1] Fluent UI, `packages/tokens/src/global/fonts.ts`, at `9744cd31c3f3`: <https://github.com/microsoft/fluentui/blob/master/packages/tokens/src/global/fonts.ts>
- [W2] WinUI, `TextFormatting::GetScaledFontSize`, at `ce8220b26304`: <https://github.com/microsoft/microsoft-ui-xaml/blob/main/dxaml/xcp/core/text/common/TextFormatting.cpp>
- [W3] Microsoft, text scaling (updated 2026-06-25): <https://learn.microsoft.com/en-us/windows/apps/design/input/text-scaling>
- [X1] MDN, `<meta name="text-scale">`: <https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/meta/name/text-scale>
- [X2] MDN's browser compatibility data, `html/elements/meta.json` and `css/types/env.json`, at `f48c776983bf`: <https://github.com/mdn/browser-compat-data>
- [X3] CSS working group, the explainer of `env(preferred-text-scale)`: <https://drafts.csswg.org/css-env-1/explainers/env-preferred-text-scale.html>
- [X4] WebKit, "Using the System Font in Web Content" (2015-07-27): <https://webkit.org/blog/3709/using-the-system-font-in-web-content/>
- Chrome, respecting the system's text scale: <https://developer.chrome.com/docs/modern-web-guidance/guides/accessibility/respect-os-text-scale>

`m3.material.io` and the HTML of Apple's pages answer a fetch with no content, as the plan found:
Material's values were read from Google's token files and Apple's from the JSON its pages are built
from. Not read, and no claim rests on them: Blazor's templates, and Compose's handling of a line
height in scaled pixels.
