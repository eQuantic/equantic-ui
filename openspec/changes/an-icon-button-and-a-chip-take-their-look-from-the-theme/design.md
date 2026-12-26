# Design

The family's design, D1, D3, D6, D8, D9 and D10 of
`icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme/design.md`, narrowed to the icon button and
the chip, with what reading the sources and writing the code changed. Where this file and that one differ, this one is
what was built.

## Decisions

### A kind is a member of a table

`IconButtonStyles` and `ChipStyles`, in the shape `VariantStyles` has: `All`, one `PartStyle?` per kind, `Of`,
`Merge`, `Every`. The rule that lays one table over another is `PartStyle.Layered`, called by these two, `VariantStyles`
and `SizeStyles`. The two enums move to the vocabulary, their values unchanged.

### The icon button's order

The SDK's own `IconButtonTheme.Default` (the floor, where the theme's slot is not it), then the theme's control ladder,
then the theme's slot, then the instance's style: at each, the size's look and then the kind's. After every one of the
looks at rest, where the button toggles, each layer's selected looks (the size's `ControlsTheme.Selected`, then the
kind's `Selected`) or its `Unselected`: a condition is laid over the look at rest, whole, whatever layer states each.
A theme's global ladder reaches an icon button's side, default size and outline width. A shape or an icon size it
states reaches it only where the theme states no icon button slot: the slot's ladder is nearer, and `PhotonTheme`
answers `IconButtonTheme.Default`, which states both at every size, as `Button` has it with its own. A label's type never
does: an icon button holds one glyph, so it has no label to type, to pad or to space.

### The chip's order

The same layers with the chip's tables: `Container`, on a compact target `CompactContainer`, then `Selected` while the
chip is selected, `WithLeading` while something leads its label and `WithRemove` while a remove glyph follows it; `Icon`,
then `SelectedIcon`, for what leads the label. The last two conditions are each about one side, so of a padding they state
the chip takes that side alone: a padding is one value, and a chip with both would otherwise keep only the later one's. A chip's height is its container look's
(`Height`), and where no layer states one, the theme's ladder at the small size, as a number of the ladder is resolved
everywhere (`Controls`, then `Sizing`). A chip that cannot be pressed drops its look's states, and what leads its label drops its own. `Chip` still decides by its
kind what it IS (which one is pressed, which one carries the check, which one the remove glyph), and nothing of how it
looks.

### The colour between two

`ThemeColor.MidpointWith(ThemeColor)` is a node of its own that resolves both and takes `ColorToken.MidpointWith`, so
each leg at each contrast level is the midpoint; it crosses the theme's JSON as `mid`, and `ColorRole.MidpointWith` is
the same for a role. A midpoint with no colour is the other colour, as `Over` is.

## What differs from the family's design

- **`InputChipTokens.UnselectedLeadingIconColor` is `OnSurfaceVariant`**, where the design's "an input chip the same"
  read `Primary`. The selected one is `Primary`.
- **Chips' paddings** (`Chip.kt`, read on 2026-12-26): filter, suggestion and assist chips pad 8 and space 8 (16 to the
  label with nothing leading it); a selected filter chip, which leads with the check, 8 before it and 16 after the
  label; an input chip 12 before the label (4 and the 8 of spacing) and 8 after its remove glyph. A look states one
  padding, so a leading node the developer adds to an unselected filter chip keeps 16 before it where Compose has 8.
  An input chip's two sides are stated by what they hold (`inputChipPadding`, `InputChipDefaults.contentPadding`):
  12 before its label and 4 before an avatar, 12 after its label and 8 after a remove glyph.
- **`Chip.Disabled`**: the design states Material's disabled chip and its proof asks for one, and `Chip` had no disabled
  state. It takes `Disabled`, a constructor argument the factory mirrors.
- **A disabled chip nobody can press is a disabled pressable**: a tag, an input chip and a filter chip with no press are
  plain boxes while enabled, and the vocabulary says "disabled" of a control alone. The whole chip is one, or, where it
  holds a remove glyph, its words are, so no control holds another. A reader hears a disabled button.
- **A disabled outline icon button dims its outline** under Photon, as every part with no disabled look of its own does
  (spec §01); the component dimmed its fill and ink alone. Material's takes its outline at 0.38, as
  `outlinedIconButtonVibrantBorder` draws it.
- **A group of numbers a source does not state is not stated**: an avatar's 24 is the developer's node to size.

## Sources, read on 2026-12-26

Compose Material 3's `androidx-main`, the token files at 41.1.19 (their header): `IconButtonTokens.kt`,
`IconButtonXSmallTokens.kt` to `IconButtonXLargeTokens.kt`, `StandardIconButtonTokens.kt`, `FilledIconButtonTokens.kt`,
`FilledTonalIconButtonTokens.kt`, `OutlinedIconButtonTokens.kt`, `FilterChipTokens.kt`, `InputChipTokens.kt`,
`SuggestionChipTokens.kt`, `AssistChipTokens.kt`, `StateLayerTokens.kt`, and `Chip.kt`, `IconButton.kt`,
`IconButtonDefaults.kt`, under
<https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>.
