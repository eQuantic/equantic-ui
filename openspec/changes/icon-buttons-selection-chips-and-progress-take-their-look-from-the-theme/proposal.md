# Proposal

Closes #2572, slice 6 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue of
feature #2452 of epic #1035. It lands before the 1.0 tag by the owner's decision of 2026-12-21: it folds the loose
members of four slot records, contract records. It lands after #2570 (`a-controls-size-states-its-whole-look`), whose
ladder it reads, and after #712 and #2571.

The icon button and the chip are delivered by `an-icon-button-and-a-chip-take-their-look-from-the-theme` (#2997), the
checkbox, the radio, the switch and the slider by `a-selection-control-takes-its-look-from-the-theme` (#2998).

## Why

`IconButton`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`, `Chip`, `ProgressBar`, `PullToRefresh` and `Skeleton`
read 54 slot members that are each a number, a colour or a step, and write the rest themselves: which kind is
filled, what a selected box is painted with, what an error draws, how a disabled slider is dimmed. The census lists
83 looks of this family that no slot moves, and no selection control states a hover or a pressed look at all.

Material 3 states each of these as parts, per condition and per state, in token files read on 2026-12-26 at
version 41.1.19: a switch's handle is 16dp off, 24dp on and 28dp pressed, in three colours; a checkbox that is
selected and in error is filled with the error colour; a filled icon button that toggles has a third look while it
is off; a state layer is a circle of 40dp about a box of 18; a slider's handle is a bar that narrows under a press;
a progress bar's track stops 4dp short of its indicator. Fluent 2's indeterminate checkbox is a stroke where its
checked one is a fill. None of that can be written today, and `MaterialTheme` draws this family from an older
Material.

## What Changes

- **A control's parts are part looks, and a condition lays a set of them over the set at rest.** A record per
  control names its parts (`SwitchParts`: `Track`, `Handle`, `StateLayer`), and its theme one set at rest and one
  per condition (`Selected`, `Mixed`, `Error`, `SelectedError`) and per density (`Compact`).
  `SelectionControlsTheme` holds `Checkbox`, `Radio`, `Switch` and `Slider`.
- **An icon button's and a chip's kinds are recipes.** `IconButtonStyles` and `ChipStyles`, a part look per kind,
  as `VariantStyles` is per variant. `IconButtonKind` and `ChipKind` move to the vocabulary.
- **An icon button that toggles has a look while it is off and one while it is on**, and its size's selected look
  (`ControlsTheme.Selected`).
- **A state layer is a part** of a checkbox, a radio and a switch: a box of its own size, centred on the mark,
  that takes no room and shows the control's hover, focus and press.
- **A switch's handle is placed by its centre**, so it may be a size per condition and per state.
- **A progress bar's track is drawn whole or only past its indicator** (`ProgressTrack`), with a stop at its end
  where the theme states one; a slider has its stop too, and a gap beside its handle.
- **A slot states a motion**: how long a bar's sweep and a skeleton's glint take.
- **A colour between two.** `ThemeColor.MidpointWith`, which Photon's hover on a tinted surface is.
- **Every loose member of `IconButtonTheme`, `SelectionControlsTheme`, `ChipTheme` and `ProgressTheme` goes** into
  a part's look, `DensityPair` and `ChipTheme.Controls` with them. Each record gains a `Default` that states what
  the components draw today, in roles.
- **`PhotonTheme` draws what it drew.** No pinned cell moves.
- **`MaterialTheme` states Material's** for the whole family from its token files, with `MaterialIconButtons`
  (narrow, wide) and `MaterialChips` (assist, suggestion).
- **The migration**, one line per kind of member: `Box = new DensityPair { Comfortable = 30 }` is
  `Checkbox = new() { Rest = new() { Box = new() { Width = 30, Height = 30 } } }`; `new ChipTheme { PaddingX = 20 }`
  is `Container = new() { All = new() { Padding = EdgeInsets.Symmetric(20, 0) } }`. An app that states none of the
  four slots writes nothing, which is every consumer measured.

What changes for an app on `MaterialTheme`, each towards Google's own: a switch's handle is 16dp while off and
grows under a press; a slider is two 16dp tracks around a bar; a progress bar has its gap and its stop; a checkbox, a
radio and a switch show a state layer; and an icon button that names no size keeps its 40dp while one that names a
size takes Material's.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `theme-slots`: the family's slots as parts, sets and tables, their defaults, the state layer, the progress
  track, a slot's motion, a colour between two, and Material's recipes.
- `catalog-look`: the family's baseline holds kept entries alone.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `IconButtonTheme`, `SelectionControlsTheme`, `ChipTheme`,
  `ProgressTheme`, the new records of the design, `ControlsTheme.Selected`, `ThemeColor`, `IconButtonKind`,
  `ChipKind`, `PhotonTheme`; `DensityPair` goes.
- **The components**: the nine of the family, `ControlMetrics` (`AtDensity` goes), and `EmptyState.cs`, where
  `Skeleton` is declared.
- **`eQuantic.UI.Material`**: the family's slots, built per theme, `MaterialIconButtons`, `MaterialChips`.
- **The web realizer and Photon**: no change. Every part becomes a `BoxStyle` before either realizer, and a state
  layer is a positioned box.
- **The runtime**: the twins of the new records and of `ThemeColor.midpointWith` in `shared/theme-slots.ts`, the
  generated design system and enums, the transpiled components; the theme's JSON and the served runtime's budget.
- **eqc**: nothing new to translate; two enums change assembly. The transpiled pins and the parity fixture are
  regenerated and their diffs read.
- **The SDKs and the templates**: untouched.
- **Public surface**: moves, in `eQuantic.UI.Primitives`, `eQuantic.UI.Components` and `eQuantic.UI.Material`
  (contract). **Developer surface outside C#**: does not move.
- **Principles**: 4, 5 (the parts' names are a component's, never a target's), 6 (Flutter first: design, "Prior
  art"), 9 (one shape for a condition, where each family would have grown its own), 13 (the old members go), 14
  (nine gaps named in the design, none worked around) and 15 (a component writes no look). It bends none.
- **Depends on**: #2570, #712, #2569 and #2602, #2571 for Material's 18dp icons.
