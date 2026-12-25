# Proposal

Closes #343, a sub-issue of feature #2450 (every value a design system varies is a theme value) in epic #1035. It is slice 7 of that feature's plan (`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`, decision M3, gap G6), and builds on #499, which made every shell hand its platform's text size.

## Why

A person who sets a larger text size is answered by each design language in its own way, and one factor with a ceiling per role, which is what `TypeStyle.MaxScale` is, can say none of them. Read from each author on 2026-12-20 (design.md, "What each author states"):

- **Apple** gives each of eleven text styles a size and a leading at each of twelve text sizes. Body goes from 14/19 to 53/62, Large Title from 31/38 to 60/70, and Caption 2 stays at 11/13 for the first four.
- **Android** has sized type by a table per font scale since Android 14: at 1.3, 14 becomes 18.8 and 45 stays 45. "Fonts are no longer scaled with a single scalar value."
- **Material 3** states its type in scaled pixels, and each platform grows them its own way.
- **The handoff** gives each role a growth and a ceiling: `size = base × min(clamp, 1 + growth × (s − 1))`.
- **WinUI**, Fluent's reference on Windows, grows a size by `s + max(18 − e × ln s, 0) × (f − 1)`.

And today two targets do not grow type at all the way a person asked. The web writes every size in `px`, which the browser's font size does not move: its coverage baseline carries two lines fenced on this issue. Photon multiplies every role by the factor up to a ceiling, so at a font scale of 1.3 Material's 45dp display role is drawn at 54dp on Android, where the platform sets 45.

## What Changes

- **A type style states how it grows.** `TypeStyle.Scaling` is a `TypeScaling`: `Platform` (the size the platform itself sets, the default), `Linear(growth, ceiling)` (the handoff's formula), `Stops(…)` (a size and a line box at each text size, which is how Apple states a style), or `Fixed`. One resolution sets type on every target, and it rounds to no step.
- **The person's text size is a value that carries the platform's own function.** `SystemSettings.TypeScale` and `ComponentContext.TypeScale` are a `TypeScale`: the factor, and the size the platform sets a text of a given size. Android answers through `TypedValue.applyDimension`, so the device's own tables size the type, and iOS through `UIFontMetrics.default`. Windows and macOS state the factor.
- **The web follows the browser's text size with no script.** Every size a style sets is written as a function of one length, `var(--eq-rem)`, which the theme's stylesheet declares as `1rem`: a product for `Platform`, a `clamp()` for `Linear`, and a sum of ramps for `Stops`. The line box grows with it. The document opts in to the system's text size where a browser offers it (`<meta name="text-scale" content="scale">`, Chrome from 146), and on iOS the unit is taken from the system's Body style, once its measurement confirms it.
- **A page's frame knows the text size too**, for a component that computes geometry from a style: the runtime reads it in one module, hydrates at 1 as the server built the page, and settles.
- **A size that follows the window grows at its two ends**, on both targets.
- **Photon's roles carry the handoff's growth and ceiling**, which move from `proposals.json` into `tokens.json` under `HandoffTokenPinTests`. **Material's roles grow by the platform's curve**, and its four ceilings, which Material states nowhere, go.
- **The testers state it.** `PhotonTester` gains `platformTypeSize`, so a test states a platform's function on any machine.

## What breaks

The SDK is in preview, so the old shape goes with no shim.

- `TypeStyle.MaxScale`, and the fifth parameter of its constructor, go. A style written `new TypeStyle(13, 18, FontWeight.SemiBold, 0, 1.3f)` is written `new TypeStyle(13, 18, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f))`, which grows exactly as it did. `TypeStyle.OfSize`'s `maxScale` parameter becomes `scaling` and has no default: a call that left it out stopped at 1.3 and now does not compile (CS7036), so it says `TypeScaling.Linear(1, 1.3f)` to grow as it did, or `TypeScaling.Platform`.
- `ComponentContext.TypeScale` and `SystemSettings.TypeScale` are no longer a number. A component that read the factor reads `context.TypeScale.Factor`, and a host built by hand states `TypeScale = TypeScale.Proportional(1.3f)`.
- `TypeStyle.ScaledSize` and `ScaledLineHeight` take that `TypeScale`, and no longer round to half a dp.
- `TypeStyle.AtWindow(windowWidth)` takes the type scale as well.
- On the web, type now grows with the browser's font size, and with the system's on Chrome for Android. A layout that cannot fit at a large text size overflows until #2479.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `typography`: how a type style grows with the person's text size, stops, a size that follows the window, the web's expressions, and what the shipped themes state.
- `system-settings`: the type scale carries the platform's function, each shell hands it, a component reads it, and the browser's is read once and followed.
- `transpiler-vocabulary-values`: a `TypeStyle` scales in the browser as .NET scales it, in each of the three forms and with no step.
- `served-document`: the document asks the browser for the system's text size.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `TypeScaling`, `TypeScalingKind`, `TypeStop` and `TypeScale` arrive; `TypeStyle`, `SystemSettings`, `ComponentContext` and `PhotonTheme` change. `PublicAPI.Unshipped.txt` carries the removals named above.
- **The web realizer** (`TokenCss`, `ThemeStylesheet`, the text lowering) and **the runtime** (`value-types.ts`, the lowering's twin, `theme-bridge.ts`, `theme-slots.ts`, `photon-context.ts`, a new `utils/type-scale.ts`, the boot): the expressions, the unit, the frame's read.
- **The server**: the app shell's head gains one tag.
- **Photon**: the layout engine, the host, the raster cache and the three text services take a `TypeScale`; the Android and iOS shells hand their platform's function. The native track's surface is experimental.
- **eqc**: the three new vocabulary types are values a component builds, as `TypeStyle` is.
- **`eQuantic.UI.Material`, the components that build a `TypeStyle`, the samples and the tests**: every construction states a scaling.
- **The developer surface outside C#** (`developer-surface.baseline.txt`) does not move: no MSBuild property, configuration section or template parameter is added. The templates and the SDKs are not reached.
- **Documentation**: the wiki's theming and typography pages in five languages, `docs/design/tokens.json` and its README, `docs/FLUTTER-PARITY.md`'s row for the text scaler, a ledger entry, and the company site searched for what it says of text size.

## Principles

It follows `docs/PRINCIPLES.md` 1 (a developer states a growth in C#, and writes no `rem`, no `sp` and no Dynamic Type table by hand outside a theme), 4 (one resolution, realized per target), 5 (`TypeScaling`, `TypeScale` and `Stops` name no platform; the platform's curve is asked for by the word `Platform`), 6 (Flutter's `TextScaler` read first, and its function taken as the model of the text size), 7 (the handoff's growth and ceiling are pinned), 9 (the platform's converter in place of a copy of its tables, and a value that cannot forget its function in place of a parameter that can), 13 (`MaxScale` goes) and 14 (three gaps found and named in design.md, none worked around).

It bends 7 in one place: the handoff's engine note says scaled sizes snap to a 0.5dp step, and this change drops the step. design.md, D2, says why: the atlas the note protects does not exist, and the step keeps a platform's own size from being drawn.
