# #2450: every value a design system varies is a theme value

The plan of feature [#2450](https://github.com/eQuantic/equantic-ui/issues/2450) of epic
[#1035](https://github.com/eQuantic/equantic-ui/issues/1035), written on 2026-12-16 against
the tree this branch was cut from (`b24615a52`). The epic's frame is [README.md](README.md). Nothing here is
implemented yet: section 6 is the order the slices land in.

Revised the same day, after the board moved under it (section 1.1): spacing became a token of
the 1.0 lane's (#2448), and this plan builds on it.

Every claim about the tree names the file or the command that shows it. Every claim about a design
system, a framework or a platform names the page it was read on, in section 9, with the date. Two
sites could not be read by the tools of this session, `m3.material.io` and the HTML pages of Apple's
Human Interface Guidelines (both answer a page with no content to a fetch that runs no script):
Material's values were read from Google's own published token files and reference documentation
instead, and the HIG's from the JSON its page is built from. A claim that rests on a search result's
summary, and not on the page itself, says so.

## 1. The start, measured

| Child | What the issue says | What the tree has on 2026-12-16 |
|---|---|---|
| #1040 the app's own slots, and the spacing and motion scales | `IAppTheme` has nowhere to put a design system's other values; `Space` and `Motion` are static | Confirmed. `IAppTheme` (`src/eQuantic.UI.Primitives/Theme/IAppTheme.cs`) holds 18 colour roles, `Colors(variant)`, `Type(role)`, `Elevation(level)`, `Shape(scale)`, two faces, the data and code palettes and 20 component slots, and nothing an app or a design language adds. `eQuantic.UI.Material` keeps Material's `inverse-surface` and `surface-container-highest` in an `internal` class (`MaterialColors.cs` on 2026-12-16; since #2464 it is the public `MaterialColorRoles.cs InverseSurface`), "never a role of the vocabulary", so only its own slots can read them. `Space` and `Motion` are `const` and `static readonly` (both in the vocabulary's `Tokens.cs`): 213 reads of `Space.*` and 28 of `Motion.*` under `src/`. The web declares `--eq-space-s1` to `--eq-space-s16` from the static (in `ThemeStylesheet.cs`) and **nothing reads them** (`rg "eq-space-" src` finds the declaration alone). `theme.With(…)` for a subtree exists (#938, `AppThemeExtensions.With`), for 19 of the component slots and nothing else. |
| #1040, the consumer | Cura keeps 45 colours and 52 type styles outside its theme | 51 `ColorToken` fields in `Cura.Web.Common/Theme/CuraInk.cs` and 58 `TypeStyle` fields in `CuraType.cs`, all static, every ink the same in both modes (`Ink(hex)`). Its `SetBaseStyles` block is gone (#1038). |
| #1039 spacing, sizes and offsets follow the window | only `TypeStyle` takes a `FluidSize` | Confirmed: `EdgeInsets` is four `float` (`LayoutTypes.cs EdgeInsets`), `Positioned`'s offsets are `float?`, `SizeValue` is `Fixed`, `Fill`, `Hug` or `WindowMinus`. Cura's `landing.css` is 145 lines today and holds 19 `clamp()` rules: 9 are font sizes a typed `WithFluidSize` can already say, 10 are paddings and two offsets nothing can. |
| #343 type that grows per role | Photon grows every role by the OS factor up to `MaxScale` | The engine does (`Typography.cs ScaledSize`), and **no shell hands it a factor**: `PhotonHost`'s `typeScale` parameter defaults to 1 and only the tester passes one (`rg "new PhotonHost\(" src`: the iOS, Android, macOS and Windows shells pass none). The web writes every role in `px` (`TokenCss.FontSize`), which the person's font size does not move. So today no target follows the person's text size at all. |
| #344 tonal surfaces, and dragged | the handoff specifies a dark ladder and a derived dragged state | Neither exists. A box has four state diffs, `Hover`, `Focus`, `Pressed` and `Scrolled`, each a `StyleDiff` of `BoxStyle`; `rg "Dragged" src/eQuantic.UI.Primitives` finds none. A carried sortable row has its own look (`SortableTheme`, #1602), apart from any state. Hover is derived in the type, never stated: `VariantColors.Hover => Base.MidpointWith(Pressed)` (`ColorToken.cs VariantColors`). |
| #499 reduced motion is not exposed | only the SDK's CSS honours it; Photon knows on iOS | Confirmed and narrower: `PhotonHost.ReducedMotion` is set by the iOS shell alone (in `PhotonViewController.cs`); the macOS, Android and Windows shells never read it. The runtime asks `matchMedia('(prefers-reduced-motion: reduce)')` in five private places (once in `dom/carry.ts`, once in `shared/animated-builders.ts` and three times in `shared/table-viewports.ts`) and `ComponentContext` has no such member (`Nodes/UiComponent.cs`). |
| #1382 the macOS window follows the system while it runs | appearance and contrast are read once | Confirmed (`AppleAppearance.Resolve` and `.Contrast`, each called once, when the macOS `PhotonWindow` builds its host). Also measured: the Windows shell never sets `PhotonHost.Contrast` (`rg "Contrast" src/eQuantic.UI.Native.Shell.Windows` finds one read and no write), and Android folds its three levels into two (in `PhotonActivity.cs`: any contrast above 0 is `More`). |

What the theme already does right, and this plan keeps: a `ColorToken` carries its light and dark
legs and its legs at `ContrastLevel.More`, a component authors a tree free of the mode, and each
target resolves it (the web through `light-dark()` and a pair of toggles under
`prefers-contrast: more`, Photon once per pass). An app's own `ColorToken` already reaches every mode
on both targets (#1951). So "follows the light, dark and contrast modes" is true today of any colour
written as a token. What is missing is the place to put it, the other kinds of value, and the
person's other settings.

### 1.1 What moved the same day

#1040 is now a parent Feature with three children, and stays this feature's child:

- **#2448, spacing is a token the theme resolves.** In the 1.0 milestone by the owner's decision,
  because it changes the signature of every member that takes a spacing, which after the tag only a
  major could carry. It is another lane's, in flight as #2467 to #2471 (35 points): `Space` becomes a
  value that is a step of the theme's scale or a literal number of dp, `IAppTheme.Spacing` answers a
  `SpaceScale`, every gap, padding, inset and offset takes a `Space`, and each target resolves a step
  against the scale of the nearest `Theme` (the web through `var(--eq-space-s4)` and a scope of
  variables under a `Theme` whose scale differs, Photon in its measure, an email to px). This plan
  builds on it and designs nothing of it.
- **#2464, an app declares its own typed slots on its theme.** Slice 1 here.
- **#2465, the motion roles come from the theme.** Slice 4 here.

## 2. The model

### 2.1 What the reference systems vary

Read from each author's own pages and token files (section 9).

| System | Colour roles and their modes | Type | Spacing | Motion | Depth and states |
|---|---|---|---|---|---|
| Material 3 | 48 roles in one flat scheme (Compose's `ColorScheme`), one scheme per mode and per contrast level; the contrast level is a number from -1 to 1 with 0.5 named medium and 1.0 high | 15 roles, and emphasized variants of them | stated per component | durations and easings as tokens; Compose's `MotionScheme` gives standard and expressive schemes of spatial and effects specs in fast, default and slow | five surface container tones, `surface-dim` and `surface-bright`, chosen by containment and no longer by elevation; a state is a layer of the content colour (hover 0.08, dragged 0.16; focus and pressed 0.12 in token version 0.192 and 0.10 in a later one) |
| Apple's HIG | system colours per appearance and per contrast (standard, increased) | 11 text styles, each with its own size at each of 12 text sizes (Large Title 31 to 60, Body 14 to 53, Caption 2 fixed at 11 for the first four). "macOS doesn't support Dynamic Type." | the platform's | springs | base and elevated backgrounds; materials |
| Fluent 2 | global and alias layers; seven shipped themes in the React package, among them two for the web, four for Teams and a Teams high contrast one | a ramp of its own | 11 steps per axis: 0, 2, 4, 6, 8, 10, 12, 16, 20, 24, 32 | 8 durations from 50 to 500 ms, and named curves | each shadow token is two layers, an ambient one and a key one |
| Carbon | a token keeps its name and role in every theme and its value changes: White, Gray 10, Gray 90, Gray 100 | its own scale | its own scale | its own | layer tokens |
| Primer | base, functional and component tiers; light and dark modes across nine themes | its own | its own | its own | its own |
| Atlassian | colour, elevation, space, typography and opacity tokens; light, dark and high contrast, and themes that are not colour (density, reduced motion, typography) | tokens | tokens | tokens | elevation tokens |
| Ant Design | seed, map, alias and component tiers; default, dark and compact algorithms that combine; a nested provider themes part of a page | tokens | `sizeUnit` and `sizeStep` derive the steps | `motionDurationFast` and easings | control heights |

Polaris and Lightning were not read to a point where a claim could be cited, and this plan makes
none about them. The W3C community group's Design Tokens Format Module 2025.10 types a token as a
colour, a dimension, a font family, a font weight, a duration, a cubic Bézier or a number, and
composes a stroke style, a border, a transition, a shadow, a gradient and a typography from them.

What the table shows, and what decides this feature:

1. **Every system names its own roles and its own scales.** Material has 48 colour roles and the
   vocabulary 18. Fluent's spacing has steps at 2, 6 and 10 that `Space` has not. Material has 15
   type roles, Apple 11, the vocabulary 10. No closed list in the vocabulary can be all of them, and
   a list wide enough to hold them all would speak every author's language at once.
2. **A value belongs to a theme instance, never to a type.** `MaterialTheme.FromSeed(seed)` derives
   every role from the seed, so `surface-container-high` has no static value.
3. **The same value resolves along axes the person sets**: the mode, the contrast (two levels on
   Apple, three in Material, a number on Android), the text size (a table per style on Apple, a
   curve that depends on the size on Android 14, a factor from 1 to 2.25 on Windows), less motion.
4. **Depth, shadow and state are values too**, and the shipped types are narrower than the authors':
   one shadow where Fluent states two, a hover derived as a midpoint where Material states a layer,
   two surfaces where Material has seven.

### 2.2 How the frameworks carry a theme

- **Flutter.** `ThemeData` holds Material's own values as members and everything else in
  `extensions`, a `Map<Object, ThemeExtension>` keyed by the extension's type, read with
  `Theme.of(context).extension<T>()`, whose body is `extensions[T] as T?`. An extension must write
  `copyWith` and `lerp`. Flutter got there because `ThemeData` is Material's: an app's or another
  language's values had no member to live in. It costs the author two hand-written methods per
  record and a nullable read at every use, and it leaves the theme Material-shaped: Cupertino has a
  second theme object (`docs/FLUTTER-PARITY.md`, the `ThemeData` vs `CupertinoThemeData` row). The
  person's settings are `MediaQueryData`: `platformBrightness`, `highContrast`, `disableAnimations`
  and `textScaler`, the last a function from a size to a size (`TextScaler.scale`) that replaced a
  single factor.
- **Jetpack Compose.** Material's values are `MaterialTheme.colorScheme`, `.typography` and `.shapes`.
  A system adds or replaces values with one data class and one `staticCompositionLocalOf` per value
  set, an accessor object, and a wrapper around each Material component that should read them. It
  got there because a composition local is its general mechanism for a value of a subtree. It costs
  a local, a provider and an accessor per set, and Material's own components keep reading Material's
  values until each is wrapped.
- **SwiftUI.** Values of a subtree are `EnvironmentValues`; the person's settings are among them
  (`colorSchemeContrast` with standard and increased, `accessibilityReduceMotion`, the Dynamic Type
  size), and `ScaledMetric` scales a number relative to a text style. A system's own values are keys
  the author adds to the environment.
- **.NET MAUI.** `AppThemeBinding` holds a `Light`, a `Dark` and a `Default` value and picks by the
  requested theme. Its source has no contrast level and no other axis, so a value that steps up
  with contrast is the app's to switch by hand.
- **Blazor's Fluent UI.** Design tokens are set from C# through JavaScript interop, after a component
  has rendered (read from a search result's summary of the library's pages, not from the pages).

### 2.3 The rule that decides every mechanism here

**The theme carries every value, and a value is resolved where the theme of its subtree is known:
read from `context.Theme` when a component builds, or carried as a typed token the target resolves,
when it is written where no theme is in hand or depends on what only the target knows.**

Which of the two a value is follows from where it is written and what it depends on.

- **A token**, when the value is a member of a node, of a slot record or of a static, written by
  code that has no context, or drawn under a `Theme` that stands below the code that wrote it. A
  colour is one: a `ColorToken`, resolved by the mode and the contrast. A distance is one: #2448's
  `Space`, a step of the theme's scale or a literal, resolved against the scale of the nearest
  `Theme`. A type role is one already: a `Text` carries its `TypeRole` and the target cuts the style
  from the theme. A motion role becomes one (M5).
- **A read at build**, when the author has a context and the value depends on nothing the target
  alone knows: a record of the theme's own values (M1), a surface at a level (M7), a component's
  slot. What a read answers is itself made of tokens.

What only the target knows (the mode, the contrast, the window's width, the person's text size, less
motion) never reaches a build as a number. The token carries what the target needs: a `ColorToken`
its legs, a `Space` its step, a type style how it grows, a distance that follows the window both of
its ends. The server has none of those facts, and they change while a page is open.

This rule was first written here as "a spacing step or a motion role is read at build, never a new
kind of token". #2448 shows why that was wrong for spacing: a step is written in a node's member by
code with no context, and a constant is copied into the caller, so no theme could change it. Checked
again against the rest of the plan:

- **Type scaling (M3) holds as written.** The role is resolved by the target already, and how it
  grows is resolved there at the person's text size.
- **Motion did not hold, and M5 is rewritten.** Three of motion's readers are a realizer's own
  animations, which no component writes (a presence's enter and exit, the settle after a drag, a flex
  that glides), the web already reads motion as variables in six places (five rules of the theme's sheet and a
  flex's glide), and
  `TransitionSpec` states its default duration as a constant. So a motion role is a token, on #2448's
  pattern.
- **The values of M1, the surfaces of M7 and the states of M8 hold as written**: each is read by a
  component that has its context, and answers tokens.

A component never picks a color by the mode: a token holds both, and each target resolves it where it
paints. `ComponentContext` carries the person's settings a component's BEHAVIOUR needs (less motion), and,
since #2613, the mode the app draws in, as `AppMode`, for the one kind of component that SHOWS it, a light
and dark switch. The tree stays free of it where it matters: the mode has readers of its own, so a change of
it builds the switch and nothing else, and no component the SDK ships reads it, which
`NoSdkComponentShowsTheModeTests` holds. `AppMode` answers for the app whatever a subtree states, so a
subtree's own mode (#1383) never reaches it. The contrast stays out: nothing shows it.

### 2.4 The decisions

**M1. A theme carries typed values of its own (#2464).** `IAppTheme.Values` answers a `ThemeValues`,
a set of records keyed by their type, empty by default. A design language's package puts its own
roles and scales there (`MaterialColorRoles`), an app puts its own (`CuraInks`, `CuraType`), and a
component reads `context.Theme.Value<CuraInks>().Forest` exactly as it reads `context.Theme.Surface`.
`theme.With(values: [...])` lays records over a theme's for a subtree, beside the component slots.
A record is data: tokens, type styles, numbers, enums, lists and records of them, the rule the
component slots already follow, because it crosses to the browser. It does better than Flutter in
three ways: a C# record already has `with` and value equality, so the author writes neither
`copyWith` nor `lerp`; the read fails naming the record and the theme when the theme has none,
where Flutter's answers null at every use; and the values cross to the browser through the wire
and the hydration spec a Server Action's result already uses, so there is no second serializer.
It does better than Compose by needing no provider, local or accessor per set.

**M2. The person's settings reach every frame (#499, #1382).** One record, `SystemSettings`, with
the mode, the contrast, less motion and the text scale, every member `required`: a shell that does
not state one does not compile. Each shell reads all four at start and follows each while it runs.
A component reads `context.ReducedMotion`, a value of its frame like `Density`, false on the server
and the browser's own answer after hydration.

**M3. A type role states how it grows (#343).** `TypeStyle.MaxScale` becomes `TypeStyle.Scaling`, a
`TypeScaling`: the platform's own curve, a linear growth with a ceiling (the handoff's
`base × min(clamp, 1 + growth × (s − 1))`), or stops (a size per text size, which is how Apple
states its styles). One function resolves it, `TypeStyle.ScaledSize`, which every text service
already calls, at a `TypeScale` that carries the platform's own function. The web writes the same
curve as a function of `var(--eq-rem)`, which is `1rem`, so the browser resolves it with no script.

**M4. A distance follows the window as a case of `Space` (#1039).** After #2448 every gap, padding,
inset and offset takes a `Space`. A distance that follows the window is a third case of that type,
beside the step and the literal: a value at a narrow window and a value at a wide one, each end a
literal or a step of the theme's scale. It is held in init-only members outside the type's primary
constructor, as `TypeStyle.Fluid` is, and `(Step, Value)` hold the wide end, so a target with no
window (an email, a build on the server) draws that end, as `TypeStyle.Size` holds a fluid size's
ceiling. `*` scales both ends and unary `-` negates both, which is how an offset pulls a node past
its edge. No member's signature changes a second time. A SIZE that follows the window is an appended
`SizeKind` and init-only members on `SizeValue`, a type #2448 does not touch.

It is additive after #2448 at any version, because #2448's owner folded four points this plan asked
for into #2467 (confirmed on 2026-12-16; #2467's design credits #1039 for them):

1. `SpaceScale.Of` and `SpaceScale.Resolve`, and their twins, take an optional last `LayoutMetrics`,
   a record that is not positional, with an init-only `WindowWidth`; #2468 puts the same parameter on
   `EdgeInsets.Resolve`. Resolving is the one operation that needs the window, and a parameter added
   to those members after the tag would have been a removal only a major carries.
2. `Space` stays a positional record of two members, since a case arrives beside its constructor and
   never in it.
3. `Space.IsLiteral` is what the resolvers and the writers test, so a later case is not read as a
   literal of its wide end.
4. `*` and unary `-` are written with `with`, so a member the type gains survives them.

The form is the general one fluid spacing systems state, read on Utopia's calculator: one window
range, a value at each end, and a "space value pair" that runs from one step to another, lowered to
`clamp(min, intercept + slope × vw, max)`. `FluidSize(Min, PercentOfWindow, Max)`, the form type has,
is the special case whose line passes through the origin (G15). A theme whose whole SCALE follows the
window (Utopia's own model) is additive the same way, as init-only members of `SpaceScale`; none of
the reference systems read asks for it (Carbon's page says its spacing tokens are not responsive), so
it is not sliced.

**M5. The motion roles are the theme's, and a role is a token (#2465).** The spacing scale is
#2448's. Motion follows its pattern. A transition, an animated value and a presence carry a
`MotionRole` (press, state, enter and exit, today's four, appended to as a language needs) or a
literal duration. The theme states what each role is, a duration and a curve, with Photon's as the
defaults, and `With` lays other roles over a theme for a subtree. Each target resolves a role
against the theme of the subtree: the web through the motion variables its rules already read,
written from the theme and scoped under a `Theme` whose roles differ, as #2448 scopes the spacing
variables; Photon's clocks against the theme its measure tracks. A literal stays that number. A
language's further motion tokens (Fluent has eight durations) are a record of M1.

**M6. A contrast level per level its language defines.** `ContrastLevel` gains `Medium`, and a
`ColorToken` a pair for it, stated with `WithMedium`. A level a token does not state answers the
nearest one it does (Medium its More pair, else its Standard; More its Medium pair, else its
Standard), which is what Android's middle setting paints today and what Material Components applies
when a theme overlay is missing. Built as slice 9 (#2480).

**M7. A surface's tone follows its level (#344).** `IAppTheme.SurfaceAt(level)` and
`SurfaceSubtleAt(level)`, each `Surface` and `SurfaceSubtle` by default. Photon's theme answers the
handoff's dark ladder; Material's answers its container tones.

**M8. Dragged is a state, and each state's look is the theme's to state (#344).** A box declares a
`Dragged` diff beside its four, a draggable and a carried sortable row both enter it, and a
variant's hover, focus and dragged fills are stated by the theme, each derived when it states none.

## 3. Where the SDK keeps a language from its author's values, and the change that closes each

Each row is a limit of ours, never of a target. None is answered by a narrower design.

| # | The gap | Evidence | The structural change | Slice |
|---|---|---|---|---|
| G1 | A language's own roles and scales have no place on a theme | Material's 48 roles against 18; Fluent's 11 spacing steps; `MaterialColors` is `internal` | `IAppTheme.Values`, typed records per instance (M1) | 1 |
| G2 | A type style in a slot crosses to the browser without its face, its slant, its mono flag and its fluid size | `ThemeBridge.SlotValue` writes five numbers for a `TypeStyle` (`ThemeBridge.cs SlotValue`), where the type scale's writer has a tail for the rest | the scale's writer, which has the tail, serves the slots too; a record of M1 crosses through the hydration wire, where a test holds the same | 1 |
| G3 | No shell reads the person's text size, three of four never read less motion, Windows never reads contrast, macOS reads once | section 1 | `SystemSettings` with `required` members, handed by every shell and followed (M2) | 2, 3 |
| G4 | A distance or a size cannot follow the window | section 1 | a case of #2448's `Space` and a kind of `SizeValue` (M4); the resolvers take the window, through the `LayoutMetrics` #2467 carries for it | 5 |
| G5 | The spacing scale is static, a step is a constant copied into its caller, and the web's spacing variables are read by nothing | section 1; #2448's own measurement of the constant | closed by #2448, the 1.0 lane's: `Space` as a token and `IAppTheme.Spacing`, in #2467 to #2471. Not this plan's | #2448 |
| G6 | One factor with a ceiling cannot say Apple's table per style, nor Android 14's curve, which depends on the size ("fonts are no longer scaled with a single scalar value") | Apple's tables; Android 14's notes | `TypeScaling` (M3) | 7 |
| G7 | Contrast has two rungs; Material has three and Android reports a number | Flutter's `contrastLevel`; `UiModeManager.getContrast` | `ContrastLevel.Medium` and a third pair (M6), **delivered** by #2480: Android's shell selects the level, and Material's own medium and high schemes are #2582 | 9 |
| G8 | Two surface tones where Material has seven; no tone by level | Compose's `ColorScheme` | `SurfaceAt(level)` (M7), and Material's named tones through M1 | 10 |
| G9 | Hover is derived in the type, focus and dragged have no fill, and there is no dragged state | `VariantColors.Hover`; Material's state layers | M8 | 11 |
| G10 | A motion role is a duration and a curve; Material's motion schemes are specs that may overshoot | `MotionSpec(int, Curve)`; Compose's `MotionScheme` | a motion role that may be a spring, run by both transition engines. The spring itself is #341's; slice 4 leaves the role ready for it and #341 lands before Material 3 complete (#1045) | 4, #341 |
| G11 | An elevation level is one shadow; Fluent states two layers for every shadow token | `ShadowSpec`; Fluent's `shadows.ts` | `Elevation(level)` answers a list of shadows and Photon draws each. A paint primitive, filed under feature #2451 as #2482, ahead of #2456 and #1045 | #2482 |
| G12 | A state diff cannot recolour what a box holds | #498 | already closed: #614 delivered `StyleDiff.Foreground` and `BoxStyle.Foreground` on both targets (`AForegroundDescendsTests`), found by #2451's plan | — |
| G13 | Less transparency is read nowhere | epic #1035, done when 4 | a fifth member of `SystemSettings`, added by the slice that gives it a reader: materials, #1041 | #2451 |
| G14 | The motion roles are static, their durations are constants copied into the caller, and a realizer's own animations read them where no component is | `Motion`, and `TransitionSpec`'s default duration; Photon's `PresenceClock` and `DragClock`; the web's presence rules | a motion role is a token the target resolves against the subtree's theme (M5) | 4 |
| G15 | A type size that follows the window cannot state an intercept: `FluidSize` is a line through the origin | Utopia's example, 18px at a window of 360 to 20px at 1240, is `17.18px + 0.2273vw`; a line through the origin that starts at 18px reaches 20px at a window of 400 | `FluidSize` gains the form of two ends that a `Space` takes, as an init-only member, additive at any version, written by the one writer | 6 |
| G16 | Read, not yet driven: a `Theme` over a section changes the faces of a `Text` below it and not the size of its role, on either target | the web's role classes are the page's, written once from the app's theme, and a `Theme` scopes its faces alone (#2300); Photon's measure cuts the role from the frame's theme and takes the faces from the nearest `Theme` (`EffectiveTypeStyle.cs Resolve`) | the type scale is tracked by subtree, as the faces are and as #2448 tracks the spacing. Its own slice, after slice 7 | #2585 |

The Photon design system's own rule "exactly one shadow per node" (`PhotonTheme.cs Elevations`) stays Photon's
rule. It is a value of that language, and G11 stops it being the vocabulary's limit.

## 4. The surface that moves

In preview a signature widens and the old one goes. Each slice's own OpenSpec change states its
lines; this is the whole feature's.

| Slice | Arrives | Goes | The line an app meets |
|---|---|---|---|
| 1 | `IAppTheme.Values`, `ThemeValues`, `AppThemeExtensions.Value<T>()`, `With(…, values:)` after #2448's `spacing`; `MaterialColorRoles`; the theme's JSON gains `values`; the runtime's `AppThemeExtensions.value` | `With`'s signature as #2467 leaves it (it gains one parameter) | none: every theme and every call compiles as written |
| 2 | `SystemSettings`; `ComponentContext.ReducedMotion`; `PhotonHost.Settings` | `PhotonHost.Mode`, `.Contrast` and `.ReducedMotion` as three setters, and its `mode` and `typeScale` constructor parameters | a host built by hand passes `new SystemSettings { … }`; an app writes nothing |
| 3 | the macOS observers | nothing public | none |
| 4 | `MotionRole`, the theme's motion roles and `With(…, motion:)`; a transition and an animated value carry a role; the theme's JSON gains the roles | the constant default durations of `TransitionSpec`; `Motion`'s durations as what a default means | `new TransitionSpec(channels)` and `TransitionSpec.Colors()` mean the theme's role; a number still means that number |
| 5 | the case of `Space` that follows the window, and a `SizeKind` for a size that does | nothing: it is additive on #2448's types | none |
| 6 | `FluidSize`'s form of two ends, and the method of `TypeStyle` that states it | nothing | none |
| 7 | `TypeScaling`, `TypeStyle.Scaling` | `TypeStyle.MaxScale` and its constructor parameter | `MaxScale: 1.3f` is written `Scaling: TypeScaling.Linear(1, 1.3f)` |
| 9 | `ContrastLevel.Medium` (appended, value 2), `ColorToken.WithMedium` | nothing | none |
| 10 | `IAppTheme.SurfaceAt`, `.SurfaceSubtleAt` | nothing | none |
| 11 | `BoxStyle.Dragged`; `VariantColors` states hover, focus and dragged | `VariantColors.Hover` as a derived property | a theme that builds a `VariantColors` by position keeps compiling; one that read `.Hover` reads the same member |

Beside the C#: the bridge's pinned JSON (`ThemeBridgeTests`), the runtime's twins
(`theme-bridge.ts`, `theme-slots.ts`, `interface-defaults.ts`, `value-types.ts`), the generated
design system (`DesignSystemTsGenerator`), `docs/design/tokens.json` and its pins, the served
runtime's budget, and `docs/DIAGNOSTICS.md` for each diagnostic a slice adds. The developer surface
outside C# (`developer-surface.baseline.txt`) does not move in any slice: nothing here is an MSBuild
property, a configuration section or a template parameter.

## 5. Each target, and what holds it

| Mechanism | The web | Photon | Email | The guard |
|---|---|---|---|---|
| M1 values | cross in the theme's JSON under the record's full name, in the wire a Server Action's result uses; revived on first read by the record's own hydration spec | read directly | read directly | `OverriddenThemeTests` (a member `OverriddenTheme` leaves to the interface fails); a test that a record's every member type has a wire form; eqc refuses a read of a record it cannot revive; the bridge's round trip in vitest |
| M2 settings | the frame reads the browser's media queries once and follows their change events; the five private reads go | every shell builds a `SystemSettings` and observes its platform's notifications | none (a message is not live) | `required` members; one test per shell that drives the platform's notification and asserts the host asked for a build |
| M3 type | `font-size` from `var(--eq-rem)`: a `calc()` for the platform's curve, a `clamp()` for a linear growth, a sum of clamped ramps for stops; the shell declares the text scale opt-in | `ScaledSize` at the frame's `TypeScale`, which carries the platform's function on Android and iOS | the base size | goldens at 100%, 130% and the largest size on both; a cross-pin of the web's computed size against `ScaledSize` |
| M4 distances | `clamp()`: two literal ends as `clamp(min, calc(intercept + slope × vw), max)`, an end that is a step from the spacing variables | `SpaceScale.Resolve(space, at)` with the window's width, in measure | the wide end | one screen held by a cross-pin golden of the two targets; a test per target that a distance between two steps follows a theme on another grid |
| M5 motion | the motion variables written from the theme, and scoped under a `Theme` whose roles differ; a role lowers to its variables | the clocks resolve a role against the theme of the node's subtree | none (a message does not move) | a source guard with a baseline that only shrinks: no realizer and no component of the catalog reads a duration of `Motion`; a theme with doubled durations doubles a transition, a presence and a settle on both targets |
| M6 contrast | none: no browser reports a middle level (`prefers-contrast` has no value between `no-preference` and `more`; Chromium on Android matches `more` at exactly 1 and nothing at 0.5), so the stylesheet and the classes are written as before and a page paints Standard or More | a third pair in `Resolve`, selected by Android's number: `More` from 2/3, `Medium` from 1/3 | the standard pair | `DesignTokenTests` for the pairs; `EnumValueAbiTests` for the appended value; `TheHostPaintsTheContrastLevelTests` at every member of `ContrastLevel`; `ContrastLevelStylesheetTests` for the web's unchanged text |
| M7 surfaces | a token, resolved as any | a token | a token | a probe theme whose `SurfaceAt` answers a different colour per level, drawn across the catalog |
| M8 states | an atomic rule in a dragged family, as pressed has | the diff applied while a drag is live | none | the state proved with an assertion beside the golden, on both |

**What a target itself cannot do.** These are limits of a platform, each with its evidence, and the
only fallbacks this plan declares:

- **A middle contrast level** is reported by Android alone (a number from -1 to 1). Apple reports
  standard or increased. So `Medium` is selected on Android and nowhere else.
- **The person's text size on macOS**: macOS has the setting (System Settings > Accessibility >
  Display > Text size) and gives an app no public read of it and no announcement of its change. It
  applies to the apps the pane lists, all Apple's, and to the system's own surfaces
  ([Apple's Mac User Guide](https://support.apple.com/guide/mac-help/increase-font-size-and-icons-mchld786f2cd/mac)),
  the Human Interface Guidelines say "macOS doesn't support Dynamic Type"
  ([Typography](https://developer.apple.com/design/human-interface-guidelines/typography)), and
  AppKit keeps its content size category and the notification of its change out of the SDK's
  headers, where App Review accepts only public API
  ([guideline 2.5.1](https://developer.apple.com/app-store/review/guidelines/)). Read on 2026-12-20
  and measured with the slider at its largest on 2026-12-21 (#1382, its design's D4). The macOS
  shell states a text scale of 1.
- **A platform's own curve** reaches a Photon app on Android (`TypedValue.applyDimension`) and on
  iOS (`UIFontMetrics`). On Windows, macOS, the web and the server `TypeScaling.Platform` is a
  factor.
- **The operating system's text scale in a mobile browser** reaches a page only where the browser
  supports the `text-scale` opt-in (Chrome; not Safari on iOS, by a search result's reading of
  caniuse). Where it does not, the page follows the browser's own font size setting. Safari on iOS is the exception the build found (the OpenSpec change `type-grows-per-role-on-the-themes-curve`): the Body keyword on the body reaches it.

## 6. The slices

Vocabulary before realizers, and `main` whole after each. The points are this plan's estimate, for
the orchestrator to set against what the board delivered before. #1040 stays the parent Feature of
slices 1 and 4 and of #2448, which is the 1.0 lane's and is counted there (35 points).

| # | What holds | Type | Points | Issue | Depends on |
|---|---|---|---|---|---|
| 1 | A theme carries a design language's own values and an app's, typed, on the web and on Photon | Task | 8 | #2464, as filed, **delivered** | #2467 merges first: the two touch the same four files |
| 2 | The person's settings reach every frame, and a component can ask for less motion | User Story | 13 | #499, retitled and widened | none |
| 3 | The macOS window follows the system's appearance, contrast and motion setting while it runs | Task | 3 | #1382, as it is, plus the motion setting, **delivered** | 2 |
| 4 | The motion roles come from the theme, and a role is resolved where its subtree's theme is known | Task | 8, filed at 5 | #2465, as filed | #2467 (the scope it imitates), 1 (the same files) |
| 5 | A padding, a gap, a size and an offset follow the window | User Story | 8 | #1039, as it is | #2468 (the layout members take a `Space`) |
| 6 | A type size that follows the window states its size at two window widths | Task | 3 | #2478 | 5 |
| 7 | Type grows per role with the person's text size, on a curve the theme states | User Story | 13 (was 8: two shells' functions, the web's unit, frame and opt-in) | #343, narrowed to this; **delivered**, with G6 closed | 2 |
| 8 | A row that cannot fit at a large text size stacks | User Story | 3 | #2479, split from #343 | 7 |
| 9 | A token steps up at each contrast level its language defines | User Story | 8, filed at 5 | #2480, **delivered** | 2 |
| 10 | A surface's tone follows its level, as the theme states it | User Story | 5 | #344, narrowed to this | 1 |
| 11 | Dragged is a state a box declares, and each state's look is the theme's to state | User Story | 8 | #2481, split from #344 | 10 |

75 points by this estimate (slice 2's own design put it at 13, against the 8 first planned, and slice 9's at 8, against the 5), beside #2448's 35. The six children carried 37 before the split: the
difference is what section 1 measured that the issues had not (no shell reads the text size, three
never read the motion setting, the middle contrast level, the stated states) and what the rule of
section 2.3 asks of motion.

**Slice 1** is #2464 and closes G1 and G2. Done when: a theme answers records through `Values`; a
component reads one with `context.Theme.Value<T>()` on the server, in the browser after hydration
and on Photon; a subtree overrides one with `Theme(context.Theme.With(values: […]), child)`; a
record's colours follow the mode and the contrast on both targets; `MaterialTheme` answers
`MaterialColorRoles` and its slots read it in place of `MaterialColors`' internals; a read of a
record the theme has not fails naming both; and a theme with no values sends the JSON it always
sent. Proof: the bridge's round trip, `OverriddenThemeTests`, the transpiler's conformance for the
read, a sample screen in dark mode on both targets with an assertion beside its golden. Its OpenSpec
change, `a-theme-carries-values-of-its-own`, travels with #2464's pull request, and its design says how it composes
with #2467: `IAppTheme`, `OverriddenTheme`, `AppThemeExtensions.With` and the theme bridge are
touched by both, #2467 merges first, and this slice resolves the conflict by keeping both, #2467's
member first. #2464's second criterion, Cura's site in dark mode, is met in Cura's repository once a
release carries the slice.

**Slice 2** closes most of G3. Done when: every shell states all four settings at start and follows
the ones its platform announces (iOS traits and the motion notification, Android's configuration
and its contrast listener, Windows' setting change, the web's media queries); `context.ReducedMotion`
is false on the server and the browser's answer after hydration, and a change builds its readers
again; the runtime's five private reads are the frame's one. Proof: one test per shell driving the
notification and asserting the host asked for a build, a vitest spec that flips the media query,
the dashboard sample's clock screen (`samples/DefaultUIDashboard/Screens/ClockScreen.cs`, which
advances on `IClock`) at rest under the setting on both targets.

**Slice 3** is #1382 as written, with the motion setting beside the two it names. As built: the
macOS window reads the settings again when AppKit tells its content view that the effective
appearance changed, and when the workspace posts that the accessibility display options changed; the
text size is settled by open question 5.

**Slice 4** is #2465 and closes G14. Done when: a transition, an animated value and a presence carry
a role or a literal; both shipped themes state the roles; a `Theme` whose roles differ changes the
motion of its subtree alone, on the web (a scope of the motion variables) and on Photon (its
clocks); a theme with doubled durations doubles a transition, a presence and a settle on both; and
no realizer and no component of the catalog reads a duration of `Motion`. Its change settles the
theme member's name: `Motion` would hide the static class inside every theme, the reason #2448 names
its member `Spacing`.

**It has one point that the tag decides.** `TransitionSpec`'s constructor and its `Colors` and `All`
state their default duration as a constant (`float DurationMs = Motion.BaseMs`), and C# copies a
constant default into every caller, as #2448 measured for `Space.S4` (not measured again here for
motion). After the tag, a transition written with no duration could not come to mean the theme's
role without changing those parameters' type, which is the break #2448 is in 1.0 to avoid for
spacing. Either this slice lands before the tag, or the 1.0 lane takes that one point alone: the
three defaults become `float? … = null`, null meaning the role's duration, which today resolves to
today's numbers. The rest of the slice is additive after it.

**Slice 5** is #1039 as written, designed on #2448's `Space` (M4): a case of the type the members
already take, so it changes no signature, and it needs #2468 on `main` for the members to take a
`Space` at all. Its own change settles the factories' names. Its measure is Cura's ten rules, among
them a padding of `clamp(72px, 9vw, 128px)` and an offset of `clamp(-28px, -2.4vw, 0px)`, each
written in C# with a cross-pin golden of the two targets, and one screen where a distance between
two steps follows a theme on another grid.

**Slice 6** closes G15: `FluidSize` states a size at two window widths, in the form slice 5 gives a
distance and through the same writer, so a handoff's `17.18px + 0.2273vw` is said exactly. The form
type has today stays, as the case whose line passes through the origin.

**Slice 7** (delivered, #343) closes G6; its design is in the OpenSpec change `type-grows-per-role-on-the-themes-curve`. G16, the test it began with, is its own slice, #2585: the `typography` spec already states it, and the change that closes it (a role cut by the nearest `Theme` on Photon and scoped on the web) rewrites a shipped requirement and both lowerings. Measured on 2026-12-21: iOS's `UIFontMetrics` is not Body's ratio, so the shell hands both; Safari on iOS follows the system's text size through `font: -apple-system-body` on the BODY, which leaves the root at 16px, under `@supports (-webkit-touch-callout: none)`. Done when: each role of Photon's theme has the handoff's growth and ceiling
(`proposals.json`, `typeScaling`, which move into `tokens.json` under `HandoffTokenPinTests`); a
theme can state a role by stops and the HIG's Body and Large Title tables are reproduced exactly at
all twelve sizes in a test; the web follows the browser's font size with no script; and a role is sized
by the platform's own curve where it has one (each shell already hands its text scale, through slice 2). **Slice 8** is the issue's second bullet: the rows that
stack from a scale of 1.5.

**Slice 9** closes G7 (Windows' contrast is read by slice 2, whose record requires it of every shell). As built:
`ContrastLevel.Medium = 2` is appended and is never an order of contrast; `ColorToken.WithMedium`
states a pair beside `WithMore`, each call states one level and the two commute, a pair is kept as
stated, and a token is equal to another when they paint the same six legs; a token that crosses
(`EqJson`, `ThemeBridge`, the generated design system) carries two, four or six colours, the fewest
that say it; and Android's shell maps its contrast number with Material Components' thresholds. The
fidelity ladder, what a target itself cannot do: no browser reports a middle level, and Chromium on
Android matches `prefers-contrast: more` only at exactly 1, so a page on a phone set to the middle
level paints Standard where Photon paints Medium; Apple reports two levels; Windows reports none, only
a contrast theme. Material's own medium and high schemes are #2582 and the person's own palette,
under a Windows contrast theme or forced colours, is #2583. **Slice 10** closes G8 for what a level decides.
**Slice 11** closes G9.

## 7. Measured for this plan

- **The web's type in `rem`, in Chrome 159 (headless, 2026-12-16).** With
  `font-size: min(calc(34px*(1 - .3) + 34*.3/16*1rem), calc(34px*1.15))`, the handoff's Display role
  (growth 0.3, ceiling 1.15), the computed size is 34px at a root size of 16px, 36.55px at 20px and
  39.1px at 24px and at 32px: the formula's own answers. Body (growth 1, ceiling 2) computes 17,
  21.25, 25.5 and 34. A sum of a base and a clamped ramp in `rem` computes as its arithmetic says,
  so a curve of stops is one `calc()` of ramps, with no division of a length by a length.
- **A third contrast toggle, same browser.** `color: var(--t-std, A) var(--t-med, B) var(--t-high, C)`
  with one toggle `initial` and two empty computes A, then B, then C as the toggles move: the shipped
  pair (`--eq-on-std`, `--eq-on-more`) extends to three with no new mechanism.
- **A distance that follows the window, same browser, at windows 500, 800, 1240 and 1600 wide.** A
  spacing variable that holds `clamp(18px, calc(17.1818px + 0.22727vw), 20px)` computes 18.32, 19, 20
  and 20px, and twice that through `calc(var(--eq-space-s4) * 2)`: a scale that follows the window
  needs no class to change. A distance between two steps (8 at a window of 360 to 32 at 1240),
  written from unitless variables with no division of a length by a length, computes 11.82, 20, 32
  and 32px. An offset of `clamp(-28px, -2.4vw, 0px)` computes -12, -19.2, -28 and -28px.
- **The tree**, by the commands section 1 names.

Not measured: anything on a device. The text scale each shell would read, and the notifications
slice 2 and slice 3 observe, are each that slice's first task to measure on its platform.

## 8. Open

1. **`Value<T>()` or a narrower name.** `Values`, `Value<T>()` and `ThemeValues` follow the feature's
   own words. Flutter's word is `extension`. What would settle it: the owner's ear; nothing else
   depends on the name.
2. **Where #341 (the spring) lives.** It is the engine G10 needs and sits in none of the five
   features. This plan asks for it under #2450, after slice 4.
3. **Carbon's layers are positional**: a layer inside a layer takes the next token. `SurfaceAt(level)`
   takes a level the component states. A level inherited from the surface above would need an
   inherited value the SDK provides (`InheritedComponent` is there to build it on). To settle when
   #2458 is planned, by reading Carbon's layer component and its tokens.
4. **A contrast theme on Windows replaces the palette with the person's own colours.** Slice 2 reads
   the setting as a level. Whether Fluent's own behaviour there (the system's colours, whatever the
   theme says) needs a mode of its own is #2456's to settle, by reading Microsoft's pages on
   contrast themes.
5. **The text size setting macOS gained. Answered by #1382:** the setting exists (seen on the owner's
   Mac on 2026-12-19, System Settings > Accessibility > Display > Text size), and no public API hands
   it to an app, so the macOS shell states 1. Section 5 gives the sources. AppKit holds the mechanism
   privately (`preferredContentSizeCategory` and its notification); the day Apple declares it, the
   shell reads it as the iOS shell reads the content size.

6. **Android's "Remove animations". Answered by slice 2's design:** AOSP's Settings writes 0 to the
   window, transition and animator scales, and `ValueAnimator.areAnimatorsEnabled()` (API 26) is false for
   it, for the developer option and for battery saver; its change listener is API 33. Chrome answers
   `prefers-reduced-motion` on Android from the same scale. Driving it on a device is slice 2's first task.
7. **Material's state opacities differ between its token versions** (0.12 and 0.10 for focus and
   pressed). #1045 pins one token version and takes every value from it; slice 11 only has to let a
   theme state them.
8. **Slice 4 and the tag.** Whether #2465 lands before 1.0, or the 1.0 lane takes the one point of
   `TransitionSpec`'s default durations (section 6). The owner's call.
9. **G16 is read, not driven**, and is #2585: whether a `Theme` over a section changes the size of a `Text`'s role
   below it. The `typography` spec states it; the slice that closes it comes after slice 7.
10. **A size that follows the window** is designed here as an appended `SizeKind`. Whether a width
   and a height should instead take the same value a distance takes is slice 5's change to settle;
   both are additive.

## 9. Sources, each read on 2026-12-16

Read as the page itself:

- Compose Material 3, `ColorScheme`: <https://developer.android.com/reference/kotlin/androidx/compose/material3/ColorScheme>
- Android, `UiModeManager.getContrast`: <https://developer.android.com/reference/android/app/UiModeManager#getContrast()>
- Android 14, non-linear font scaling: <https://developer.android.com/about/versions/14/features#non-linear-font-scaling>
- Compose, custom design systems: <https://developer.android.com/develop/ui/compose/designsystems/custom>
- Flutter, `ThemeExtension`: <https://api.flutter.dev/flutter/material/ThemeExtension-class.html>, and its source, <https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/theme_data.dart>
- Flutter, `ColorScheme.fromSeed`: <https://api.flutter.dev/flutter/material/ColorScheme/ColorScheme.fromSeed.html>
- Flutter, `TextScaler`: <https://api.flutter.dev/flutter/painting/TextScaler-class.html>
- Apple, Human Interface Guidelines, Typography, from the page's data: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/typography.json> (the first 100,000 characters of 281,026)
- Material Web, colour: <https://github.com/material-components/material-web/blob/main/docs/theming/color.md>, and its state tokens, version 0.192: <https://github.com/material-components/material-web/blob/main/tokens/versions/v0_192/_md-sys-state.scss>
- Fluent UI's tokens, source: <https://github.com/microsoft/fluentui/tree/master/packages/tokens/src> (`index.ts`, `global/durations.ts`, `global/spacings.ts`, `utils/shadows.ts`)
- Carbon, themes: <https://carbondesignsystem.com/elements/themes/overview/>
- Primer, colour usage: <https://primer.style/product/getting-started/foundations/color-usage/>
- Atlassian, design tokens: <https://atlassian.design/foundations/tokens/design-tokens/>
- Ant Design, customize theme: <https://ant.design/docs/react/customize-theme>
- Design Tokens Format Module 2025.10, editors' draft: <https://www.designtokens.org/tr/drafts/format/> (the first 100,000 characters of 115,332)
- .NET MAUI, `AppThemeBinding.cs`: <https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/AppThemeBinding.cs>
- Utopia, the space calculator: <https://utopia.fyi/space/calculator/>
- Carbon, spacing: <https://carbondesignsystem.com/elements/spacing/overview/>

Read in the repository: #2448's proposal and design, the OpenSpec change named
spacing-is-a-theme-token on the branch feat/spacing-is-a-theme-token (at `609da27a2`, and the working
tree of #2467 above it).

Read only as a search result's summary, so each claim that rests on one says so or is in section 8:

- Material's tone-based surfaces: <https://material.io/blog/tone-based-surface-color-m3>, and Flutter's note on the new roles, <https://docs.flutter.dev/release/breaking-changes/new-color-scheme-roles>
- Compose, `MotionScheme`: <https://developer.android.com/reference/kotlin/androidx/compose/material3/MotionScheme>
- Compose, `Typography` and its emphasized styles: <https://developer.android.com/reference/kotlin/androidx/compose/material3/Typography>
- Flutter, `MediaQueryData`: <https://api.flutter.dev/flutter/widgets/MediaQueryData-class.html>
- SwiftUI, `EnvironmentValues`, `ColorSchemeContrast` and `ScaledMetric`: <https://developer.apple.com/documentation/swiftui/environmentvalues>, <https://developer.apple.com/documentation/swiftui/colorschemecontrast>, <https://developer.apple.com/documentation/swiftui/scaledmetric>
- AppKit, the display options notification: <https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshoulddifferentiatewithoutcolor>
- Windows, `UISettings.TextScaleFactor`: <https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.uisettings.textscalefactor>
- The web's text scale opt-in: <https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/meta/name/text-scale>, <https://drafts.csswg.org/css-env-1/explainers/env-preferred-text-scale.html>, <https://developer.chrome.com/docs/modern-web-guidance/guides/accessibility/respect-os-text-scale>
- Fluent 2, design tokens: <https://fluent2.microsoft.design/design-tokens>

Not reached: <https://m3.material.io> and the HTML of <https://developer.apple.com/design/human-interface-guidelines/>.

**Read on 2026-12-20 for slice 7** (the page of each, with its revision, is under "Sources" in the design of the OpenSpec change `type-grows-per-role-on-the-themes-curve`): Flutter's `TextScaler`, `SystemTextScaler` and `PlatformDispatcher.scaleFontSize`; Compose's `FontScaling` and `FontScaleConverterFactory`; SwiftUI's `Font.custom(_:size:relativeTo:)` and `ScaledMetric`; .NET MAUI's font manager; Apple's typography page's data (eleven styles at twelve sizes); Android 14's non-linear font scaling and AOSP's `FontScaleConverterFactory`, `FontScaleConverterImpl` and `TypedValue.applyDimension`; Material Web's type tokens and Compose's `TypeScaleTokens`; Fluent's font tokens and WinUI's `GetScaledFontSize`; Microsoft's text scaling page; MDN's `<meta name="text-scale">` and the CSS working group's explainer of `env(preferred-text-scale)`; WebKit's system font post. Measured on 2026-12-21: `UIFontMetrics` on an iOS 27.0 simulator and Safari on iOS and on macOS.
