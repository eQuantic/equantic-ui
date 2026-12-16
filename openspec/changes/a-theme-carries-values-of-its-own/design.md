# Design

The plan this change is the first slice of is
`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`; its section 9 lists
every page cited here, each read on 2026-12-16.

## Prior art

**Flutter**, read first. `ThemeData` holds Material's values as members and everything else in
`extensions`: the source declares `final Map<Object, ThemeExtension<dynamic>> extensions`, built from
an iterable into an unmodifiable map keyed by each extension's `type`, and reads it with
`T? extension<T>() => extensions[T] as T?;` (`theme_data.dart`). A `ThemeExtension` must implement
`copyWith` and `lerp`, and `ThemeData.lerp` interpolates the extensions two themes share. Flutter got
there because `ThemeData` is Material's own object: an app's values, and any other language's, had
no member to live in. It costs the author two hand-written methods per record, kept in step with the
record's fields by hand, and a nullable read at every use
(`Theme.of(context).extension<MyColors>()!`). `docs/FLUTTER-PARITY.md` records the larger cost in
its `ThemeData` vs `CupertinoThemeData` row: two theme objects for two languages.

**Jetpack Compose.** Compose's guide to custom design systems gives three depths. To add a value:
an extension property on `ColorScheme`, which it recommends only "for values that are the same in
different themes". To add a set: a data class, a `staticCompositionLocalOf` holding it, a wrapper
composable that provides it and an accessor object that reads it. To build a system: the same per
set (colours, typography, elevation). It got there because a composition local is its one mechanism
for a value of a subtree. It costs a class, a local, a provider and an accessor per set, and
Material's own components keep reading Material's values until each is wrapped.

**.NET MAUI.** `AppThemeBinding` holds a `Light`, a `Dark` and a `Default` object and picks by the
requested theme; a resource dictionary holds the rest by string key. Its source has no contrast
level and no typed read: a key that is missing or of another type is found when it runs.

**Blazor.** Blazor has no theme of its own. Fluent UI's Blazor library sets design tokens from C#
through JavaScript interop, after a component has rendered (read from a search result's summary of
its pages, not from the pages themselves).

**What this design does differently.**

- The author writes a record and nothing else. C# gives a record its copy (`with`) and its
  equality, which is what `copyWith` and half of `lerp` are for. Interpolating between two themes is
  not needed here: a transition animates the resolved value on each target, never the theme.
- The read is typed and fails loudly. `Value<T>()` answers `T`, and a theme with no such record
  throws naming both, where Flutter's read answers null at every call site.
- The values cross to the browser with the theme, in the wire a Server Action's result uses and
  revived by the record's own hydration spec. Flutter and Compose have no server to cross from; this
  is the part nobody's prior art covers, and the part the tree already had a mechanism for.
- One theme object for every language, as today. A language's values are records ON the theme, not a
  second theme.

## Decisions

### 1. The values are a set of records keyed by type, on the theme

`IAppTheme.Values` answers a `ThemeValues`, `ThemeValues.None` by default, the way every member
added after the first arrived (`MonoFamily`, `Data`, the slots): every theme an app wrote keeps
compiling.

`ThemeValues` is immutable. `ThemeValues.Of(params object[] records)` builds one and refuses two
records of one type, a null and a value type. `Get<T>()` answers the record or null. `With(records)`
answers a new set where a record replaces the one of its type. `All` lists them in the order they
were given, which is what the bridge writes and what the theme checks of #1048 will walk.

Keyed by the record's type, as Flutter's map is, and not by a name: the type is the contract a
component compiles against, and two packages cannot collide on it.

Rejected: a generic `T? Value<T>()` ON the interface for each theme to override. A generic method
that switches on its type argument is awkward to write, cannot be enumerated (the bridge and the
checks need every record), and gives `With` nothing to lay a record over.

### 2. The read is an extension that throws

`AppThemeExtensions.Value<T>(this IAppTheme theme)` answers `theme.Values.Get<T>()` or throws an
`InvalidOperationException`: "The theme MaterialTheme carries no CuraInks. Add the record to the
theme's Values, or choose the theme that carries it." A component of a language's package read under
another theme is a mistake of configuration, and it should say so where it happens. A caller that
wants to ask reads `theme.Values.Get<T>()`.

It lives on `AppThemeExtensions` because the browser's theme is built from JSON and has no members
of the app's theme class: a call that crosses goes to the runtime's static home with the theme
first, as `With` does (#1614).

### 3. A record is data, and a build says so

A record's members are the types the theme already carries to the browser: `ColorToken`,
`VariantColors`, `TypeStyle`, `FontFamily`, `Space` (a step of the theme's scale or a literal, once
#2467 is on `main`), `EdgeInsets`, `ShadowSpec`, `MotionSpec`, `Curve`, a number, a flag, a string, an
enum, a list of these and a record of these. No delegate and no node:
the rule the component slots follow, for the same reason (`docs/ELEMENT-TREE-PLAN.md` 3.10).

Held three times, each where it can fail:

- **When the app compiles, on both SDKs.** An analyzer in `src/Shared`, which both generators carry
  (`openspec/specs/build-analyzers`), reports an error on a type passed to `ThemeValues.Of` or named
  by `Value<T>()` that has a public member with no form on the wire. A native app meets it too,
  although Photon never crosses, so a record written for one target works on the other.
- **When eqc lowers the read.** A record whose hydration spec cannot be written is refused there,
  naming the member.
- **When the server writes the theme.** The writer throws naming the member, as `ThemeBridge.SlotValue`
  does for a slot.

### 4. The values cross in the wire a Server Action's result uses

The server writes each record under its type's full name, in a `values` member of the theme's JSON,
with `EqJson`, the serializer a Server Action's result is written by. The browser revives it with
the record's twin, whose `static $hydration` eqc already writes for any in-source record
(`HydrationSpec`): a `ColorToken`, a `TypeStyle` with its face and a list of them come back as the
runtime's own classes. One wire and one reviver, both already there.

`EqJson` is in `eQuantic.UI.Server` and `ThemeBridge` in `eQuantic.UI.Web`, which the server
references and not the other way (`AssemblyLayeringTests`). So the server hands the bridge the
writer: `ThemeBridge.SerializeJson` takes the function that writes one record, and throws when a
theme has values and it was handed none. A caller that writes a theme with no values passes nothing,
and its JSON is byte for byte what it was, which the bridge's pinned test holds.

Revival is lazy, on the first read of a record: only the read's call site knows the twin, since eqc
passes it there. The runtime keeps the revived record, so a second read is the same instance, as on
.NET.

Rejected: writing a record with the bridge's own slot writer (`SlotJson`). It is positional and
untyped on the browser's side (each slot has a hand-written builder in `theme-slots.ts`), which an
app's record cannot have.

### 5. eqc lowers the read with the record's name and its twin

`context.Theme.Value<CuraInks>()` becomes
`AppThemeExtensions.value(context.theme, "Cura.Theme.CuraInks", CuraInks)`: the full name finds the
payload the server wrote, and the twin revives it and tests an instance a subtree's `With` laid
over. One strategy in `CodeGen/Strategies/Invocation`, born on the IR, bound by the symbol and never
by the name, beside `InheritedLookupStrategy`, which hands `DependOn<T>()` its twin for the same
reason: a type argument does not reach JavaScript. `ThemeValues.Get<T>()` lowers the same way. An
open type argument is refused.

### 6. A subtree lays records over the theme's

`With` gains `IReadOnlyList<object>? values = null`. `OverriddenTheme.Values` is the wrapped theme's
with the given records laid over, built once. A record replaces the one of its type whole: an app
that wants one member changed writes `inks with { Paper = … }`, which is the member-by-member
override C# already has. `OverriddenThemeTests` fails on a member the wrapper leaves to the
interface, and so holds `Values`.

### 7. Material publishes what it derives, under Material's names

`MaterialColorRoles` is a public record of `eQuantic.UI.Material` whose members are named as
Material names its roles (`Surface`, `OnSurface`, `SurfaceVariant`, `OnSurfaceVariant`, `Outline`,
`OutlineVariant`, `InverseSurface`, `InverseOnSurface`, `SurfaceContainerLow`,
`SurfaceContainerHighest`, `Primary`, `OnPrimary`, `PrimaryContainer`, `OnPrimaryContainer` and the
same four for secondary, tertiary and error), each holding the token `MaterialColors` derives today
for it, by the role its own comments name (`MaterialColors.FromSeed`). `MaterialTheme.Values` answers
it, for the baseline and for a seed. Before a role is public, its baseline value is compared with the
baseline scheme Google publishes (the light and dark palettes of Material Web's
`docs/theming/color.md`): a value that differs is corrected in this change, since publishing it under
Material's name is a claim that it is Material's.

It is the roles the package derives today and no more. A member is added only with a value read from
Google's own scheme, which is #1045's work, with the token version it pins: a role invented here to
fill the record would be the approximation the epic forbids. Success, Warning and Info are the SDK's
additions to Material and stay out of a record named for Material's roles.

### 8. A slot's type style crosses whole

`ThemeBridge.SlotValue` writes a `TypeStyle` as five numbers, and `slotType` in `theme-slots.ts`
reads five: a slot's type style loses its face, its slant, its mono flag and its fluid size in the
browser. The scale's writer already has the tail for them. The slot's case uses that writer and the
slot's reader reads the tail, so the two places a type style crosses in the bridge are one.

### 9. Composing with #2448

#2448 makes spacing a token the theme resolves, and its first slice, #2467, touches the same four
places this change does. The order is settled: **#2467 merges first, and this change merges `main`
and resolves the conflict.** Every resolution is the same one, keep both with #2467's first, and
none needs a decision:

| Place | #2467 adds | This change adds | After both |
|---|---|---|---|
| `IAppTheme` | `SpaceScale Spacing => SpaceScale.Default` | `ThemeValues Values => ThemeValues.None` | two default members, independent |
| `AppThemeExtensions.With` | `SpaceScale? spacing = null`, after `sortable` | `IReadOnlyList<object>? values = null` | `…, sortable, spacing, values`: a parameter is appended and never inserted |
| `OverriddenTheme` | a `spacing` constructor parameter and `Spacing => spacing ?? inner.Spacing` | a `values` parameter after it and `Values`, the wrapped theme's with the records laid over | both members; `OverriddenThemeTests` fails on one a merge dropped |
| `ThemeBridge.Write` | `"spacing":{…}` after the shape, only for a scale that is not the default | `"values":{…}` after the slots, only for a theme that carries a record | two keys the other never reads; the JSON of a theme with neither is byte for byte what it was |
| `theme-bridge.ts` | `ThemeData.spacing?` and the theme's `spacing` | `ThemeData.values?` and the theme's `values` | two optional members |
| `interface-defaults.ts`, the generated `photonTheme` | the default `spacing` | the default `values` | both |

Three things the order makes matter:

- **The twin's `with` is positional.** eqc lowers a call's named arguments into the signature's
  order, so the runtime's `AppThemeExtensions.with` takes `spacing` and then `values`, in the C#
  order, and `theme-slots.spec.ts` gains a call that passes both by name.
- **A merge that is clean can still be wrong here.** Two changes that each append a parameter to one
  signature merge without a marker and compile into a call that passes the wrong argument. After the
  merge: build, then `OverriddenThemeTests`, `ThemeBridgeTests`, `theme-bridge.spec.ts` and the
  parity spec, before anything else.
- **A record may hold a distance.** A member of a record that is a `Space` or an `EdgeInsets` stays
  unresolved in the record, crosses by #2467's twin of `Space`, and is resolved by the target against
  the scale of the subtree it is drawn in, as any `Space` is. So a design language's own paddings,
  kept in its record, follow a section's grid with nothing written here.

If this change were ready first, it would wait: #2467 is in the 1.0 milestone and this is not.

## What is not in this change

- The spacing scale, which is #2448's, and the motion roles, which are #2465's (slice 4 of the plan).
- Material 3's whole scheme, its three contrast levels and its type scale (#1045).
- Reading tokens from a design tool into a record (#1047), and checking a theme's records when it
  builds (#1048). `ThemeValues.All` is what both will walk.
- Moving Cura's inks: the consumer's own change, once this ships.
