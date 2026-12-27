# An icon button and a chip take every part's look from the theme, by kind

Closes #2997, the first of the three slices of #2572 (slice 6 of
`docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`). The whole family's design is
`icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme`; this change delivers its task groups 1 to 3
and takes over the requirements of the icon button and the chip. #2998 (checkbox, radio, switch, slider) and #2999
(progress, refresh, skeleton) deliver the rest there.

## Why

`IconButton` and `Chip` read slot members that are each a number, a colour or a step, and decide the rest by their kind:
which kind is filled, what a selected chip is outlined in, what a toggle that is off looks like. A design language
cannot say Material 3's filled toggle button (three looks), its selected shape per size, a filter chip's leading icon
in `Primary`, or a remove glyph in the label's colour, and `MaterialTheme` draws both components from an older
Material.

## What Changes

- `IconButtonTheme` states `Container`, `Unselected` and `Selected` as tables of part looks by kind
  (`IconButtonStyles`); `ControlsTheme.Selected` states what a toggle that is on looks like at each size.
- `ChipTheme` states `Container`, `CompactContainer`, `Selected`, `Icon`, `SelectedIcon` (by kind, `ChipStyles`),
  `WithLeading`, `WithRemove`, `Remove` and `Gap`; `ChipTheme.Controls` and every loose member go.
- `IconButtonKind` and `ChipKind` move to `eQuantic.UI.Primitives`.
- `IconButtonTheme.Default` and `ChipTheme.Default` state what the two components drew, in roles; `PhotonTheme`
  answers them.
- `ThemeColor.MidpointWith` names Photon's hover on a tinted surface.
- `Chip` takes `Disabled`, as `Button` and `IconButton` do.
- `MaterialTheme` states Material's icon buttons and chips from its token files, with `MaterialIconButtons`
  (narrow, wide) and `MaterialChips` (assist, suggestion); `MaterialColorRoles` gains `SurfaceContainer`.

What changes for an app that states none of it: a disabled outline icon button dims its outline as well as its icon.
Under `MaterialTheme` both components are drawn as Google draws them today: an icon button that names a size takes
Material's, and a selected filter chip is filled with the secondary container. Upgrading lists each.

## Prior art

**Flutter.** `IconButtonThemeData` is one `ButtonStyle`, and `IconButton` has `isSelected` and `selectedIcon`: a
toggle's look is a function of the states in the style. `ChipThemeData` is one flat record (`color`, `side`, `shape`,
`labelStyle`, `deleteIconColor`, `selectedColor`...), shared by every chip widget, so a filter chip and an input chip
differ by the widget's own defaults, which a theme overrides for all at once. We state one look per kind.

**Jetpack Compose.** A `…Defaults` object of functions per component and variant (`IconButtonDefaults`,
`FilterChipDefaults`), each a set of colours by enabled and selected, read from token files. The token files are the
source of every number here; the ripple draws the content colour at the state layer's opacity, which a recipe states as
a layer of the ink.

**.NET MAUI.** `ImageButton` and no chip: one colour per state through `VisualStateManager`, no shape or parts.
**Blazor** (Fluent UI): the web component's stylesheet states the look, and the .NET side hands it `Appearance`.

What we do better: a look per kind and per condition as data a theme states, that crosses to the browser and that a
census reads, with no component deciding a look by its kind.

## Capabilities

### Modified Capabilities

- `theme-slots`: the icon button's and the chip's tables, their defaults, the colour between two, Material's recipes.
- `catalog-look`: the icon button and the chip write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `IconButtonTheme`, `ChipTheme`, `IconButtonStyles`, `ChipStyles`,
  `ControlsTheme.Selected`, `ThemeColor` (a `Midpoint`), `IconButtonKind`, `ChipKind`, `PhotonTheme`.
- **Components**: `IconButton`, `Chip`.
- **Material**: the two slots, `MaterialIconButtons`, `MaterialChips`, `MaterialColorRoles.SurfaceContainer`.
- **Realizers**: no change. **Runtime**: the twins in `shared/theme-slots.ts`, the generated design system and enums,
  the transpiled components.
- **Public surface**: moves in those three assemblies. **Developer surface outside C#**: does not move.
