## Why

Closes #2449, the design of feature #2448 ("Spacing is a token the theme resolves, so a design system
brings its own grid"), a sub-issue of epic #1040 ("A theme carries the app's own slots, and its spacing
and motion scales").

`Space.S1` to `Space.S16` are `public const float` (`src/eQuantic.UI.Primitives/Theme/Tokens.cs`), and
every member that takes a spacing takes a `float`. A constant is copied into the CALLER's IL when it
compiles (measured: `float ReadOld() => Space.S4` compiles to `ldc.r4 16.0`, the bytes
`22-00-00-80-41`; a `static readonly` field compiles to `ldsfld`), so no theme can change a gap an app
wrote as `Space.S4`, and the web writes `--eq-space-*` from the same constants whatever the theme says.
Colours, type, shape and elevation already come from `IAppTheme`; spacing is the one scale a design
system on another grid (a 6 or a 10 instead of today's 4) cannot bring. It goes into 1.0 by Edgar's
decision (2026-12-16): the change moves the signature of every member that takes a spacing, which after
the tag only a major may carry. It ships in five pull requests (design.md §5, 35 points), each closing a
sub-issue of #2448.

## What Changes

For a developer, the C# they write does not change where it names a step or a number:
`Column(gap: Space.S4)`, `EdgeInsets.All(Space.S4)`, `Padding = EdgeInsets.Symmetric(Space.S3, 0)` and
`Gap(12)` all keep compiling. What changes is what they MEAN: `Space.S4` becomes the fourth step of the
theme of the subtree it is drawn in, and a theme states its steps once:

```csharp
public sealed class BrandTheme : IAppTheme
{
    public SpaceScale Spacing => SpaceScale.OnGrid(6);   // S1 = 6, S2 = 12, S4 = 24 ...
    // ...
}
```

- **New `Space` value type** (`readonly record struct Space`, in `eQuantic.UI.Primitives`): a spacing,
  either a STEP of the theme's scale (`Space.S4`) or a LITERAL number of dp (`12`, converted implicitly,
  and meaning 12 under every theme). It replaces the static class `Space`, keeps the names `S1`, `S2`,
  `S3`, `S4`, `S5`, `S6`, `S8`, `S10`, `S12`, `S16` and `Gutter`, and multiplies by a number
  (`Space.S4 * 2`, `-Space.S2`) without losing its step. Two spacings do not add: a sum is resolved
  first (`context.Theme.Spacing.Resolve(Space.S2) + 1`).
- **New `SpaceStep` enum** (append-only, the value of each member is its multiple of the 4dp grid) and
  **new `SpaceScale` record** (`S1`…`S16` in dp, `SpaceScale.Default` with today's values,
  `SpaceScale.OnGrid(unit)`, `Of(SpaceStep)`, `Resolve(Space)`).
- **New `IAppTheme.Spacing`** (`SpaceScale Spacing => SpaceScale.Default`), a default member, so every
  theme an app wrote keeps compiling and draws as it did. `PhotonTheme` and `MaterialTheme` state theirs
  (both today's values), `OverriddenTheme` forwards it, and `theme.With(spacing: SpaceScale.OnGrid(6))` lays a
  scale over any theme, so a section draws in another grid with `new Theme(context.Theme.With(spacing: …), child)`.
- **The web's `--eq-space-*` come from the theme**: the page's `:root` from the app theme's scale, and a
  `Theme` whose scale differs from the one in effect writes the ten variables on its child's element,
  as a `Theme` already writes its faces (#2300). A step lowers to `var(--eq-space-s4)`, a literal to its
  px, on both producers (the C# lowering and its TypeScript twin), so hydration is byte-identical.
- **Photon resolves a step against the scale of the subtree** in its measure pass, the scale a `Theme`
  above it states, as its measure already tracks a `Theme`'s faces (#2300). Emit reads only resolved
  geometry. The email realizer resolves against the theme it renders with, to px.
- **BREAKING** — every member that takes a spacing takes `Space` (or `Space?`) instead of `float`
  (`float?`): the gaps, run gaps and row gaps of `Row`, `Column`, `Grid`, `FlexNode` and their factories,
  the four sides of `EdgeInsets` and its `All`/`Symmetric`, `Spacer.FixedLength`, `Spacer.Fixed` and the
  `Gap` factory, `Positioned`'s four offsets, `Pinned.Offset`, `Anchored.Gap`, `Sortable.Indent`, every
  spacing member of the component theme slots (`ChipTheme.PaddingX`, `TableTheme.CellPaddingX`, …,
  enumerated in design.md §4), the control ladder's `PaddingX` and `Gap`, and `Sizing.PaddingX`/`Gap`.
- **BREAKING** — `EdgeInsets.Horizontal` and `EdgeInsets.Vertical` go: a sum of two sides needs the theme
  (`insets.Resolve(scale)` answers four floats). `BoxConstraints.Deflate(EdgeInsets)` takes the scale.
- **BREAKING** — `Space.S4` is no longer a `float`: `float x = Space.S4` (CS0029), `const float k =
  Space.S1 * 3` (CS0029 too) and `width - Space.S2` (CS0019) stop compiling, which is the instrument: the
  compiler names every place that meant a number. Each is written against the theme it is drawn in.

## Capabilities

### New Capabilities

- `spacing-scale`: the `Space` value, its steps and literals, the theme's `SpaceScale`, and how each
  producer resolves a step against the scale of its subtree (the web's variables and scopes, Photon's
  measure, the email's px), held by a test per target.

### Modified Capabilities

- `design-system`: the theme states its spacing scale beside its colours, type, shape and elevation, and
  the web's spacing variables are written from it.
- `theme-slots`: every spacing member of a component slot is a `Space`, resolved against the theme of
  the component's subtree.
- `layout`: gaps, paddings, insets and offsets of the layout nodes take a `Space`.
- `transpiler-vocabulary-values`: a struct of the vocabulary built with an initializer alone holds what the
  initializer names, and an operator a vocabulary type declares is called in the browser.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `Space`, `SpaceStep`, `SpaceScale`, `IAppTheme.Spacing`,
  `PhotonTheme`, `OverriddenTheme`, `AppThemeExtensions`, `EdgeInsets`, `BoxStyle`, `FlexNode`, `Row`,
  `Column`, `Grid`, `Spacer`, `Positioned`, `Pinned`, `Anchored`, `SafeArea`, `Sortable`,
  `BoxConstraints`, `Sizing`, `ControlsTheme` and every slot record under `Theme/`.
- **Components** (`eQuantic.UI.Components`, `.Charts`, `.Spreadsheets`, `.Sheet`, `.Material`): the
  factories in `UI.cs`, `ControlMetrics`, and every component that does arithmetic on a step.
- **Web realizer** (`eQuantic.UI.Web`): `TokenCss`, `ThemeStylesheet`, `WebLoweringVisitor` (the space
  scope beside the face scope), `StyleAtomizer`.
- **Runtime** (`eQuantic.UI.Runtime`): the `Space` twin in `value-types.ts`, the generated design system,
  `theme-bridge.ts` (the theme's wire shape gains `spacing`), the shared lowering (`lowerInherited`).
- **Photon** (`eQuantic.UI.Native.Framework`, `.Native.Components`): the measure pass and the few emit
  sites that read a padding.
- **Email realizer** (`eQuantic.UI.Email`): resolves to px.
- **eqc**: no new strategy. `Space.S4` stops being a constant the transpiler folds and becomes a static
  read of the runtime's twin; the implicit conversion from a number is `[ConversionPassesThrough]`, the
  precedent `SizeValue` set.
- **Public surface moves** in Primitives, Components, Web, Spreadsheets, Sheet, Charts, Material and the
  native assemblies (experimental). The `*REMOVED*` lines of their `PublicAPI.Unshipped.txt` are the break
  list. **The developer surface** (`developer-surface.baseline.txt`) does not move: no MSBuild property,
  configuration section or template parameter changes.
- **Templates and samples**: compile unchanged except where they do arithmetic on a step; the
  `equantic-app` template is checked.
- **Migration line** (wiki Upgrading): "`Space.S4` is now a step your theme resolves, not the number 16.
  Where you need the number, write `context.Theme.Spacing.Resolve(Space.S4)`; a member that took a
  `float` spacing now takes a `Space`, and a literal number converts to it unchanged."

## Principles

Follows 1 (a design system's grid is C# in its theme, never CSS), 2 (the gap is the SDK's: any design
system on another grid, not one app), 4 (one tree, resolved per target: the web through its variables,
Photon in its measure), 5 (`Space`, `SpaceScale`, `SpaceStep` exist without the web), 6 (prior art read
in Flutter's, MAUI's and Blazor's code first), 9 (the compiler is the instrument that fails on every site
that meant a number; the scope rides the mechanism the faces already use) and 13 (in preview, the float
members go with no forwarder and every break is in the notes). Bends none.
