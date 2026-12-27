# Proposal

Closes #2464, a Task under #1040 ("A theme carries the app's own slots, and its spacing and motion
scales"), a Feature under #2450 of epic #1035. It is slice 1 of the feature's plan
(`docs/design-systems/2450-the-theme-holds-every-value-a-design-system-varies.md`). #1040's other
children are #2448, spacing as a token the theme resolves, which is the 1.0 lane's and in flight, and
#2465, the motion roles. This change builds on #2448 and merges after its first slice, #2467
(`design.md`, "Composing with #2448").

#2464 has two criteria. This change delivers the first: a slot of the app's own is declared, read and
overridden in a subtree, on the web and on Photon. The second, Cura's site in dark mode from its
theme alone, is met in Cura's repository once a release carries this change.

## Why

`IAppTheme` holds what every interface needs: 18 colour roles, the variants, 10 type roles,
elevation, shape, two faces, two palettes and 20 component slots. A design system has more, and each
one has its own. Material 3 names 48 colour roles; `eQuantic.UI.Material` derives the ones its slots
need and keeps them in an `internal` class, so no app and no component outside the package can read
`inverse-surface`. Cura keeps 51 colours and 58 type styles in static fields outside its theme,
because the theme has nowhere to put them, so a section cannot draw them in another theme and a
second brand cannot replace them. Fluent's spacing has steps at 2, 6 and 10 that the vocabulary's
scale has not.

No closed list in the vocabulary can hold every author's roles, and a value such as Material's
`surface-container-highest` belongs to a theme INSTANCE: `MaterialTheme.FromSeed(seed)` derives it
from the seed, so it has no static value. The theme needs a place for typed values that are a design
language's own or an app's.

## What Changes

For a developer using the SDK:

- **A theme carries records of its own.** A design language or an app declares a record of data
  (colours as `ColorToken`, type styles, numbers, enums, insets, lists and records of them) and
  answers it from its theme:

  ```csharp
  public sealed record CuraInks
  {
      public ColorToken Forest { get; init; } = new(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB));
      public ColorToken Paper { get; init; } = new(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0x1C, 0x17, 0x15));
  }

  public sealed class CuraTheme : IAppTheme
  {
      public ThemeValues Values { get; } = ThemeValues.Of(new CuraInks(), new CuraType());
      // … the members every theme answers
  }
  ```

- **A component reads one as it reads the theme's own members**, on the server, in the browser and
  on Photon: `context.Theme.Value<CuraInks>().Forest`. A colour read this way follows the light and
  dark modes and the contrast level on both targets, because it is a `ColorToken` like any other. A
  theme that carries no such record fails the read with a message naming the record and the theme.
- **A subtree overrides one** the way it overrides a component slot:
  `Theme(context.Theme.With(values: [inks with { Paper = … }]), child)`.
- **`eQuantic.UI.Material` publishes the roles it derives** as `MaterialColorRoles`, under Material's
  own names, so an app on Material reads `context.Theme.Value<MaterialColorRoles>().InverseSurface`.
  The record carries the roles the package derives today; Material 3's whole scheme is #1045's.
- **A design language's package reaches the browser as the app's own code does.**
  `eQuantic.UI.Material` carries its sources, as the formula package does (#2207), so the app's build
  writes the twin of what a page reaches of it: `MaterialColorRoles` when a page reads a role, and
  nothing for an app that reads none. A component may also build a Material theme itself,
  `Theme(MaterialTheme.FromSeed(seed), child)`, which built with no diagnostic and failed in the
  browser at the page's first render. A record of a package that carries no sources is a build error
  that names the package.
- **A colour token answers its raised-contrast legs in a page's code as it does on .NET.**
  `token.MoreLight` of a token that states none is its light leg; in the browser it was `undefined`,
  and `DiffersAtMore` and `Resolve` were missing there.
- **A read kept as a delegate works.** `Func<Inks> read = context.Theme.Value<Inks>` built with no
  diagnostic and lost the record's name on the way, and so did `context.Find<T>` written the same
  way (measured), and `context.DependOn<T>`, which the same strategy lowers.
- **A type style a component slot holds crosses to the browser whole.** A slot's `TypeStyle` reached
  the browser as five numbers, without its face, its slant, its mono flag and its fluid size.
- **A record that cannot cross is a build error**, on the web SDK and the native one: a member that
  is a delegate, a node or any type with no form on the wire.

What it reaches: the vocabulary (`eQuantic.UI.Primitives`), `eQuantic.UI.Material` (its record, and
the marker by which it carries its sources), the web realizer's theme bridge, the server's shell, the
runtime's theme twins and its `ColorToken`, eqc (one strategy for the read, and the method group's),
and the SDKs' analyzers. No Photon shell changes: Photon reads the theme directly.

The public surface moves: `IAppTheme.Values`, `ThemeValues`, `AppThemeExtensions.Value<T>()`,
`MaterialColorRoles`, and `AppThemeExtensions.With`, which gains a `values` parameter after the
`spacing` one #2467 adds (the signature #2467 leaves goes). The developer surface outside C# does not move.

A break only in the binary sense: every theme an app wrote and every call to `With` compiles as
written, since `Values` has a default and `values` is optional. The migration line for an app that
kept its design system's values in static fields: move them into a record, answer it from the
theme's `Values`, and read it with `context.Theme.Value<T>()`.

## Principles

- **Think as an SDK (2).** Cura's inks are evidence, never the shape: the capability is "a theme
  carries typed values of a language's or an app's own", and Material's roles are its second case.
- **The vocabulary speaks no target's language (5).** `ThemeValues`, `Value`: neither word exists
  because of the web.
- **How Flutter solves it, and then better (6).** `ThemeExtension` is the answer read; `design.md`
  opens with it.
- **The mechanism .NET already has (9).** A C# record gives the copy and the equality Flutter makes
  an author write, and the wire and its reviver are the ones a Server Action's result already uses.
- **In preview a signature widens and the old one goes (13).** `With` has one signature.
- **A gap is reported, never worked around (14).** The roles `eQuantic.UI.Material` hid behind
  `internal` become public values rather than a second private channel.

None is bent.

## Impact

- `src/eQuantic.UI.Primitives/Theme`: `ThemeValues`, `IAppTheme.Values`, `AppThemeExtensions`,
  `OverriddenTheme`
- `src/eQuantic.UI.Material`: `MaterialColorRoles`, `MaterialTheme.Values`, and `EqSourceLibrary.marker`,
  so its package carries `tools/source`
- `src/eQuantic.UI.Web/ThemeBridge.cs` and `src/eQuantic.UI.Server` (the shell's theme script)
- `src/eQuantic.UI.Runtime/src/shared`: `theme-bridge.ts`, `theme-slots.ts`, `interface-defaults.ts`,
  `value-types.ts`
- `src/eQuantic.UI.Compiler/CodeGen/Strategies/Invocation`: the read's strategy, and
  `Strategies/Expressions/MethodGroupStrategy`
- `src/Shared`: the analyzer both SDKs carry
- `openspec/specs/theme-values` (new), `openspec/specs/transpiler-expressions` (the method group), and
  `docs/DIAGNOSTICS.md` for the two diagnostics
- The wiki's DesignSystem and PackageArchitecture pages in every language, its Upgrading page, and an
  entry under `docs/ledger/`

Not in it, and written as a slice of #1046 in the design pass's report: the step that packs a
package of write-once C# reaching an author outside this repository (`design.md` decision 10).
