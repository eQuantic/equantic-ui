# Proposal

Closes #2568, slice 2 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue
of feature #2452 of epic #1035. It builds on #2567 (the census, pull request #2600), #2464 (a theme's own values)
and #2527 (the style coverage suite), and it is on the 1.0 path: slices 6 to 12 of the plan fill the types it
defines.

## Why

A slot states a part's look as loose members: one colour each, a text's type as a weight and a tracking, and a
state as a member of its own where it exists at all. What a `Button` draws for each `Variant` (a fill or none, a
border or none, what a hover paints) is a switch in its `Build`, and disabled is one opacity over three colours.
So a theme can change how thick an outline is and cannot say that a kind has none, and a design language cannot
state its own buttons: Material's filled button hovers one elevation level up under a layer of its label's colour
at 0.08, its disabled container is `OnSurface` at 0.1 and its label at 0.38, and its tonal, outlined and text
buttons are other recipes altogether (Compose's token files, version 41.1.19, read on 2026-12-21). Fluent names a
token per appearance and per state, and three for disabled.

Read in the tree and in the three apps that use the SDK: none of their themes answers a Button slot. Each states
its own palette and is drawn by the component's fallback, from that palette. So the recipe a button falls back to
cannot hold colours. It has to name roles, which is also how every author writes one: Compose's tokens are keys
resolved against the scheme in effect, Fluent's are names, SwiftUI's colours are resolved "just before using"
them, and .NET's own word for it is a `DynamicResource`.

## What Changes

- **A part of a component states its whole look in one value.** `PartStyle` holds a part's padding, fill, ink,
  outline, shape, elevation, opacity, the type and icon size of what it holds, its transition, and what hover,
  focus, pressed and disabled change (each a `PartDiff`). Every member is optional, `Merge` lays one over
  another, and one function, `ApplyTo`, lays a look over the box a component built. A test holds both records to
  `BoxStyle`, `ContentStyle` and `StyleDiff` by name and type.
- **A slot's colour names a role of the theme, or states a token.** `ThemeColor` is a `ColorToken` of its own, a
  role (`ColorRole.BorderStrong`, `ColorRole.Base` for the variant being drawn), or none, taken at an opacity
  (`WithOpacity`) and laid over another (`Over`). It is resolved when the component builds, from the theme in
  hand, so a recipe is the same value under every theme and no realizer learns of it.
- **A button's kinds are recipes.** `ButtonTheme.Container` is a `VariantStyles`: a part look per variant, and
  one laid under all of them. `ButtonTheme.Default` is the SDK's own ten, stated in roles, which a theme that
  states none is drawn by, from its own palette. `Button` decides nothing by `Variant`.
- **Disabled is a look per kind.** A recipe states what disabled changes; one that states nothing is dimmed by
  the theme's `DisabledOpacity`, as every button is today.
- **`MaterialTheme` states Material's buttons** from Compose's token files at 41.1.19: filled, filled tonal,
  outlined and text for the variants, and `MaterialButtons.Elevated` as a style an app hands a button.
- **What a developer writes**: nothing, for an app that set none of the six members, which is every app
  measured. A theme restyles one kind with
  `theme.With(button: new ButtonTheme { Container = new() { Outline = new() { BorderWidth = 2 } } })`, and one
  button takes another kind with `Button("Save", style: MaterialButtons.Elevated)`.

**BREAKING**: `ButtonTheme.LabelWeight`, `.LabelTracking`, `.OutlineWidth`, `.OutlineColor`, `.QuietFill` and
`.LinkPaddingX` go, with no forwarder. Each is a member of a part look now: `OutlineWidth = 2` is
`Container = new() { Outline = new() { BorderWidth = 2 } }`; `OutlineColor` is that look's `BorderColor`;
`QuietFill` is the `Background` of the outline's and the ghost's `Hover` and `Pressed`; `LinkPaddingX` is the
link's `Padding`; and the label's weight and tracking are `Container = new() { All = new() { Type = … } }`.

Three things an app on `MaterialTheme` sees change, each towards Google's own values: a `Secondary` button is
the filled tonal one, a hover is a state layer where it was a midpoint, and an outline button's label and
outline are `OnSurfaceVariant` and `OutlineVariant`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `theme-slots`: a slot states a part as one look, a slot's colour names a role, a button's kinds are recipes of
  its slot, and a shipped theme names a role where it left its colour to the component.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `ThemeColor`, `ColorRole`, `PartStyle`, `PartDiff`,
  `VariantStyles`, `ButtonTheme.Container` and `.Default`, `Color.Over`, `ColorToken.Over`. Six removals.
  `IAppTheme` and `With` do not move.
- **The components**: `Button` alone. Its constructor and its factory are as they are.
- **`eQuantic.UI.Material`**: its button recipes and `MaterialButtons`.
- **The web realizer**: `ThemeBridge` gains a form for a `ThemeColor`, a `CornerRadii` and a `TransitionSpec`.
  The lowering is untouched: a part look is a `BoxStyle` before it reaches it.
- **The runtime**: the twins in `shared/theme-slots.ts`, the generated design system (`ButtonTheme.Default`'s
  twin, written by `DesignSystemTsGenerator`), and the transpiled `Button`.
- **eqc**: no rule of its own; the conformance suite gains the two conversions into a `ThemeColor`.
- **Photon's shells, the SDKs, the templates**: untouched.
- **Public surface**: moves, as above. **Developer surface** outside C#: does not move.
- **Pins**: the variant matrix's pin of `Button` and the component parity fixture do not move under
  `PhotonTheme`, and a pin that moves is a defect of this change. The transpiled pin of `Button` is regenerated,
  and the census's baseline loses its 38 `Button` lines.
- **Principles** (`docs/PRINCIPLES.md`): 2 (the measure is the three apps and three languages, never one), 4
  (written once: the look is resolved before any realizer), 5 (`ThemeColor`, `ColorRole` and `PartStyle` would
  exist if the web did not), 6 (Flutter's `ButtonStyle` read first, and one shape where it has two), 9 (a mirror
  held by reflection and a baseline with reasons, a projection instead of a copy per component), 10 (the roles
  and the variants are derived from the theme and the enum), 12 (the default's twin is generated), 13 (six
  members go and nothing forwards them), 15 (customized all the way: a part's whole look is the theme's to state). It bends none. It corrects one line of
  the plan: a state is a `PartDiff`, not a `StyleDiff`, because a state's colours name roles too.
- **Documentation**: the wiki's `DesignSystem`, `Styling` and `Upgrading` pages in the five languages, the
  plan's and the frame's state lines, one ledger entry, and the company site searched for what it says of a
  button's theme.
