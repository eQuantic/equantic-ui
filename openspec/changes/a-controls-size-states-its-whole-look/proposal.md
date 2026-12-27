# Proposal

Closes #2570, slice 4 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue of
feature #2452 of epic #1035. It lands before the 1.0 tag by the owner's decision of 2026-12-21: it removes members of
`ControlsTheme`, a contract record, which is free in preview and waits for a major afterwards. It lands after #712,
whose border it is written on, and after #2571 for an icon of 40dp.

## Why

A control has four sizes, and a size states six numbers. Material 3's button has five sizes, each a token file read on
2026-12-26 at version 41.1.19: 32, 40, 56, 96 and 136dp high, with a label in `LabelLarge`, `LabelLarge`,
`TitleMedium`, `HeadlineSmall` and `HeadlineLarge`, an icon of 20, 20, 24, 32 and 40dp, an outline of 1, 1, 1, 2 and
3dp, and a pressed shape of 8, 8, 12, 16 and 16dp. Apple has five control sizes, Carbon six heights, Fluent 2 three
sizes whose type changes weight. None of that can be written today:

- a size's label is a number, so `Button` builds the type itself, and a size cannot change a weight or a line box;
- a size has no shape but one radius, and no pressed shape: Material's pressed corner is 8dp at every size;
- there is no fifth size, and ten lookups by size answer their largest rung for a value they do not name;
- the size a control takes when none is stated is the constructor's, so Material's default button, its small one,
  cannot be the default.

Under `MaterialTheme` today only the medium rung is Material's: a large button is Photon's 48dp.

## What Changes

- **There is a fifth size.** `SizeVariant.XSmall`, appended. Every ladder has its rung, every component that takes a
  size draws it or refuses it by name, and no lookup by size ends in an arm that answers for a value it does not name.
- **A size states its look as a part look.** `SizeStyles` holds a `PartStyle` per size, and `All` under each, as
  `VariantStyles` does per variant. `ControlsTheme.Container` states the look of a control's container at each size:
  the label's type whole, the icon's size, the shape, and what a press changes, its corner included.
  `ControlsTheme.CompactContainer` states what a compact target lays over it.
- **`ControlsTheme.LabelSize`, `.Icon` and `.Radius` go**, each a member the size's look states. `Height`, `PaddingX`
  and `Gap` stay numbers.
- **A size states the width of its outline.** `ControlsTheme.OutlineWidth`, the width at which the outline a control's
  kind states is drawn at that size.
- **The size a control takes when none is stated is the theme's.** `ControlsTheme.DefaultSize`, and the `size` of
  `Button`, `IconButton`, `TextInput`, `NumberInput`, `MoneyInput`, `FormInput`, `FormSubmit`, `Stepper` and
  `SegmentedControl` becomes `SizeVariant?`. A call site that names a size is unchanged.
- **`Button` decides nothing by its size.** It lays one look over its box, read through its style, its theme's slot,
  the theme's ladder and `ButtonTheme.Default`, the nearest layer whole. The rule that resized a recipe's type to the
  ladder's size goes.
- **`PhotonTheme` states what it drew, and an extra small of its own** (24dp high, 20 under a pointer), which the
  handoff's tokens gain. No pinned cell moves.
- **`MaterialTheme` states Material's five button sizes** from their token files, with `Small` as its default,
  `MaterialTypeScale` (Material's fifteen type roles under Material's names) and `MaterialButtons.Square`.
- **The migration**, one line each: `LabelSize = …` is the size's `Type` in `Container`, and a button's is stated in
  `ButtonTheme.Controls`, since the SDK's own button states its look ahead of the shared sizes; `Icon = …` is its
  `IconSize`; `Radius = …` is its `CornerRadius` or its `Shape`. An app that states no ladder writes nothing.

What changes for an app on `MaterialTheme`, each towards Google's own: a button that names no size keeps its 40dp and
is padded by 16 where it was 24; a text button by 16 where it was 12; and a button that names `Medium`, `Large` or
`XLarge` is 56, 96 or 136dp high in its role's type.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `theme-slots`: what a size states, the order a sized control resolves its look in, the default size, and Material's
  five sizes.
- `design-system`: the handoff's ladder has a fifth rung.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `SizeVariant`, `SizeLadder`, `DensityLadder`, `SizeStyles`,
  `ControlsTheme`, `ButtonTheme.Default`, `PartStyle`, `ThemeBorder`, `Sizing`, `PhotonTheme`.
- **The components**: `Button`, and the eight other controls whose `size` becomes optional; `ControlMetrics`;
  `SegmentedControl`, `Stepper`, `CodeBlock`, `IconButton` and `Avatar` where they read a rung. The factories follow
  their constructors.
- **`eQuantic.UI.Material`**: `MaterialTheme`'s ladders, `MaterialButtons`, `MaterialTypeScale`.
- **The web realizer and Photon**: no change. A size's look becomes a `BoxStyle` before either realizer.
- **The runtime**: the twins of the ladder and of `SizeStyles` in `shared/theme-slots.ts`, the generated design
  system and enums, and the transpiled components. The theme's JSON gains the looks, and the served runtime's budget
  its delta.
- **eqc**: nothing new to translate. The transpiled pins and the parity fixture are regenerated and their diffs read.
- **`Web.Build`**: `DesignSystemTsGenerator` writes a case per size.
- **The handoff**: `docs/design/tokens.json` and the pages that print the ladder.
- **The SDKs and the templates**: untouched.
- **Public surface**: moves, in `eQuantic.UI.Primitives`, `eQuantic.UI.Components` and `eQuantic.UI.Material`
  (contract). **Developer surface outside C#**: does not move.
- **Principles**: 4 (written once, realized per target), 5 (`SizeStyles`, `Container` and `DefaultSize` name no
  target), 6 (Flutter first: design, "Prior art"), 7 (the handoff's ladder is pinned, its fifth rung included), 9 (a
  refusal where a discard arm answered), 13 (the old shape goes), 14 (four gaps named in the design, none worked
  around) and 15 (a component writes no look). It bends none. It departs from the plan's C5 in one shape: a rung's
  shapes and type are a part look and not three more ladders (design, D2), and it folds two more members than the
  issue names (D3).
- **Depends on**: #712 (the border), #2569 and #2602 (a state's shape, on the branch this is cut from), #343 (a type
  that says how it grows), #2571 (Material's 40dp icon).
