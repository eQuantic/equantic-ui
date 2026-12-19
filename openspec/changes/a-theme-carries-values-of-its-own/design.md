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

**A language that ships as a package** (decision 10; each page below read on 2026-12-19).

- **Flutter.** A pub package is Dart source: "A minimal package consists of" a `pubspec.yaml` and a
  `lib` directory that "contains the public code in the package"
  (<https://docs.flutter.dev/packages-and-plugins/developing-packages>), and the app's own compiler
  compiles it with the app: "The production compiler performs tree shaking to omit unused classes,
  functions, and methods" (<https://dart.dev/tools/dart-compile>). A `ThemeExtension` a package
  declares is therefore the same class in the app, and its author does nothing for it. Neither page
  says why pub ships source; the effect is that one compiler sees the app and its packages together.
  It costs the author their source, always, and the app the compile of what it uses.
- **Blazor.** "Just as components are regular .NET types, components provided by an RCL are normal
  .NET assemblies", and a library's browser assets are files its SDK packs by the project's shape
  alone: "An RCL uses the `Microsoft.NET.Sdk.Razor` SDK", and "When packing an RCL, all companion
  assets in the `wwwroot` folder are automatically included in the package"
  (<https://learn.microsoft.com/aspnet/core/blazor/components/class-libraries>,
  <https://learn.microsoft.com/aspnet/core/razor-pages/ui-class>). A library's components are .NET
  types wherever they run, so nothing of a package is rewritten by a second compiler and an assembly
  is all it ships. It costs the author a project SDK of the library's own, and gives this design
  nothing for the half of a package that must become JavaScript.
- **.NET MAUI.** A library's resource dictionary is merged by naming its class, a "technique [that]
  allows resource dictionaries to be merged, regardless of the assembly in which they reside"
  (<https://learn.microsoft.com/dotnet/maui/fundamentals/resource-dictionaries>). The library is an
  assembly, and a resource in it is a string key, found or not when the page is parsed.
- **NuGet.** A package brings build logic to the project that references it:
  `build/<package_id>.targets`, and `buildTransitive` for "build logic for assets that flow
  transitively to any consuming project"
  (<https://learn.microsoft.com/nuget/concepts/msbuild-props-and-targets>). It is .NET's own way for
  a package to act in another project's build.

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
- A language's package reaches both of this SDK's compilers. Photon takes its assembly, as Blazor
  and MAUI take one. The browser takes what a page reaches of its source, compiled with the app, as
  Flutter does, by the route the formula package already takes (#2207). The author packs once.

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

**The twin is the module the app's build writes for the record**, so a read is answered wherever the
build has the record's source: in the app, in a project it references, and in a package that carries
its sources (decision 10). A record of a package that carries none has no twin. Its read is refused
(EQ2020) in the words every other use of such a type is refused in (`TwinlessTypeExtensions.PackageReason`):
the assembly it comes from, that the build has no source for it, and what makes it readable, which
is the package carrying its sources.

**A read written as a method group is the delegate its call is.** Measured on 2026-12-19 on this
branch, with no diagnostic:

| C# | eqc wrote | called later with |
|---|---|---|
| `Func<Inks> read = context.Theme.Value<Inks>;` | `AppThemeExtensions.value.bind(AppThemeExtensions, context.theme)` | no name and no twin |
| `Func<Inks?> asked = context.Theme.Values.Get<Inks>;` | `(($0) => $eq.delegates.bound($0, $0.get))(context.theme.values)` | no name and no twin |
| `Func<Theme?> scope = context.Find<Theme>;` | `$eq.delegates.bound(context, context.find)` | no twin |

The third is on `main` today, and is the same hole: the group of a method whose CALL a strategy
lowers with what its type argument names is written as the method bound to its receiver, and the type
argument is gone. `MethodGroupStrategy` already has the answer for a member no twin carries by name
(#839): the group is an arrow over the method's own parameters whose body is the call, translated by
the strategies, with the receiver read once where the delegate is made, and the call's refusal is the
group's. Its admission widens from "the declaring type is twinless" to "or a strategy lowers this
method's call by its type argument". The two strategies that do (`ThemeValueReadStrategy`,
`InheritedLookupStrategy`) say so through one interface the group strategy asks, and a coverage test
reads the strategies' sources and fails on one that writes a twin from a method's type argument
without implementing it, so a third cannot repeat the hole. Refusing the group (a second EQ2020)
was the cheaper fix and is rejected: C# allows the group, Photon runs it, and the lowering exists.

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

**The record reaches the browser because the package carries its sources** (decision 10).
`eQuantic.UI.Material` is compiled into the package, so the browser had no twin of
`MaterialColorRoles` and a page's read of it was refused (EQ2020). The package declares itself a
package of write-once C#, and an app's build writes the record's twin when a page reads it, and
nothing when none does.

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

### 10. A design language's package carries its sources, and the app's build writes what a page reaches

The first design had the read's twin come from "any in-source record" (decision 4) and Material
publish a record (decision 7), and the two do not meet: `eQuantic.UI.Material` reaches an app as an
assembly, so `context.Theme.Value<MaterialColorRoles>()` in a page was refused, EQ2020, "the browser
has no twin to revive it on". Every language of #2454 ships as a package and will carry records of its
own, and whatever else of it a page's code names: the theme class itself, built from a seed in a
component, a token class, a component of the language's own. So the question is the general one: how
a type of a design language's package that a page's code reaches gets to the browser.

How Flutter, Blazor, .NET MAUI and NuGet answer it is in the prior art above ("A language that ships
as a package").

**What the tree already has.** #2207 answered this question for the spreadsheet's formulas, and its
answer is the general one (`openspec/specs/spreadsheet-formulas`, "A package of write-once C#
reaches the browser as a referenced project does"): a package packs its C# under `tools/source` with
an `EqSourceLibrary.marker` that says what its compiler compiled; `Sdk.targets` finds the marker
beside the assembly MSBuild resolved; and eqc compiles the package as it compiles a project the app
references, so only what a page reaches becomes a module, in the package's own scope. The spec's
scenario "A package written by someone else" holds it for a package that is not this repository's.

**Chosen: a design language's package is a package of write-once C#.** `eQuantic.UI.Material`
declares itself one, as `eQuantic.UI.Sheet.Formulas` does, by the marker beside its project file,
which is the whole declaration. Nothing else moves: the theme still crosses as JSON (decision 4), the
read's lowering is the one of decision 5, and the twin it names is written by the app's build.

Measured on 2026-12-19, on this branch, through the referenced-projects harness, which runs eqc's
own build over a solution on disk (`tests/eQuantic.UI.Compiler.Tests/ReferencedProjects/Solution.cs`),
with tests written for the measure and removed after it:

| Case | Result |
|---|---|
| A vendor's package with the marker declares `record VendorRoles` (a token, a number, a computed member); a page reads it, lays `roles with { Gap = 2 }` over the theme, reads the computed member and compares two | builds with no change to eqc: `AppThemeExtensions.value(context.theme, 'Vendor.Design.VendorRoles', VendorRoles)`, a module `VendorRoles` (762 bytes, 416 gzipped) with `with`, `equals`, the computed member and `$hydration` |
| The same package with no marker | EQ2020 at each read |
| `eQuantic.UI.Material`'s own eight files as such a package; a page reads `Value<MaterialColorRoles>()` and lays `roles with { InverseSurface = roles.Primary }` over the theme | builds; ONE module of Material is written, `MaterialColorRoles` (5 779 bytes, 981 gzipped, as eqc writes it and before the bundler minifies) |
| The same, and no page names a type of Material | no module of Material; eqc's build took 41, 36 and 41 ms against 28, 29 and 27 ms with no package, on a loaded machine |
| The same, and a component builds `new Theme(MaterialTheme.FromSeed(seed), child)` | builds; nine modules of Material, the colour science included (47 418 bytes, 12 104 gzipped, before the bundler) |
| Material's sources and five cases executed on .NET and on the embedded bun: the baseline's 26 roles, two seeds' 26 roles, a seeded theme's vocabulary colours, and its shape and type | the same answers on both sides, every case |
| `eQuantic.UI.Material` as it ships today, an assembly, and the same component | **builds with no diagnostic** and writes `new Theme(MaterialTheme.fromSeed(…), …)` with no import: a `ReferenceError` at the page's first render |

The last row is a defect on `main` that this decision closes for Material:
`TwinlessTypeExtensions.IsFramework` takes every assembly named `eQuantic.UI.*` for one whose twins
the runtime ships, and the runtime ships none of Material's. With its sources at hand the type is
compiled, and the page that names it draws in the browser what it draws on the server. What the
predicate still says of the family's other assemblies is reported, not fixed here.

**What it costs.**

- The package ships its C#. For this repository's that is public already. An author who will not
  publish source cannot offer a language to web apps this way; no rejected design below lets them
  either without a cost that is worse.
- An app that references the package pays about ten milliseconds a build for its parse, and for each
  type a page reaches one module, compiled with the app. An app that reaches none ships nothing of it,
  and the served runtime is byte for byte the same with the package and without it.
- A module is named for its type, with no namespace, so a reached type of the package that shares
  its name with a reached type of the app is refused, EQ1005 (`openspec/specs/referenced-projects`).
  `MaterialColorRoles` cannot meet it by accident. A package's internal helper with a common name
  (`ColorMath`, reached only when a page builds the theme itself) can, and the app's author cannot
  rename it: listed as open in the report, for the slice that documents the shape of a
  design-language package.
- What a reached type names must cross too, and a refusal is reported at the PACKAGE's file. For
  Material the whole of it crosses, measured above. A language's package holds the same bar by its own
  tests, as Material now does (task 5.3).

**Rejected: the record revived from a self-describing payload, with no twin.** The server would
write each member's type beside its value and the runtime would build a plain object. It needs no
source and no module, and it is what the tree had before #647, whose finding is in `HydrationSpec`'s
own words: a record "arrived as the plain object JSON made of it: no method, no `equals`, no `with`".
A design language's record would then be a second kind of record. `roles with { InverseSurface = … }`,
which is how a section overrides one role (decision 6), has no `with` to call. A computed member reads
`undefined` with no diagnostic. `ThemeValues.get` finds a record a subtree laid over by its class,
and there is none. And the schema would travel in every served document, since the theme's JSON is
inline in each, where a twin is a module the browser caches. eqc would have to refuse every use of
such a record but a stored member's read, which is a rule an author learns by meeting it.

**Rejected: the package compiles its own module when it packs.** The author's build would run eqc
and ship JavaScript. It keeps the source private and costs the app's build nothing. But the module
would be bound to what eqc and the runtime were on the day it was packed: which module of the
runtime's set a name is imported from is a manifest eqc is handed at each build (#2196), and this
very change adds exports to it. The compiler is a `tool` assembly, whose surface is promised to
nobody (`CLAUDE.md`, Version Management), and what it writes is promised even less. So nothing would
stop a package packed at one preview from failing in the browser at the next, and no build would say
so. (Reasoned, not measured: no such package exists.) The C# surface is the one contract the SDK
holds (`PublicAPI.Shipped.txt`, and the promise from 1.0), and a package of sources is bound to that
alone. #2207 rejected a prebuilt module for the formulas too, for the second kind of runtime module it
would add and because only this repository's build could write one.

**Rejected: the runtime provides the language's types**, as it provides the component library's.
Every app would be served every language, which the served runtime's budget exists to refuse, and a
package this repository does not build could never be in it.

**An author outside this repository** is served by the CONSUMER's half today and not by the
author's: the target that writes the marker and packs the sources is in this repository's
`Directory.Build.targets`, and no package carries it (no project here packs a `build` or
`buildTransitive` folder). The wiki's PackageArchitecture page says of a source library that "any
package author can write another" and that `dotnet pack` "does the rest", which holds only inside this
tree. Closing it is its own slice, written in the report for #1046, whose first criterion is that "a
design-language package is a documented shape": the vocabulary's package carries the pack step to
every project that references it (`buildTransitive`), and a library says it is write-once with one
MSBuild property, named as .NET names its own. It is not in this change because nothing here needs
it, and because it adds a line to the developer surface that deserves its own proposal.

### 11. A token answers its More legs in the browser as it does in C#

`ColorToken.MoreLight` answers the standard leg when the token states no other
(`_moreLight ?? Light`). The browser's twin keeps `moreLight` and `moreDark` as optional fields, so
`token.MoreLight` in code that crosses reads `undefined` there, and the first read of a channel
throws: the conformance case of 3.4 met it. The twin declares no `differsAtMore` and no `resolve`
either (read in `value-types.ts`, not run), so `token.DiffersAtMore` is `undefined`, which reads as
false, and `token.Resolve(mode, contrast)` calls nothing. No
component of the shared libraries reads any of the four today, which is why nothing failed; an app's
code can. A token built in the browser has always answered so, and this change makes a token revived
from the wire answer so too, since `EqJson` now writes a token's More legs only when the token steps
up.

The twin answers each public instance member as C# does: `moreLight` and `moreDark` fall back to
the standard leg, `differsAtMore` says whether either was stated, and `resolve` picks by mode and
contrast. What was stated is kept apart from what is answered, the token is revived through its
constructor and never by adopting keys over the accessors, and the runtime's own readers stop
knowing how the legs are kept: the two that tested a field's presence (`css-values.ts`,
`style-atomizer.ts`) ask `differsAtMore`, and the two that fell back by hand (`lowering/styles.ts`,
`reference-tones.ts`) read the leg. Held by a conformance case that enumerates `ColorToken`'s
public instance members by reflection and reads each on both sides, for a token that steps up and
one that does not, so a member added later is asked without anyone remembering to.

## What is not in this change

- The spacing scale, which is #2448's, and the motion roles, which are #2465's (slice 4 of the plan).
- Material 3's whole scheme, its three contrast levels and its type scale (#1045).
- Reading tokens from a design tool into a record (#1047), and checking a theme's records when it
  builds (#1048). `ThemeValues.All` is what both will walk.
- Moving Cura's inks: the consumer's own change, once this ships.
- The pack step for a design language written outside this repository (decision 10): a slice of
  #1046, written in the report.
- What `IsFramework` says of the other `eQuantic.UI.*` assemblies that ship no twin, and the instance
  members of the other hand-written twins: both reported for the bug lane, with the measure that
  found them.
