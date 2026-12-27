# A checkbox, a radio, a switch and a slider take every part's look from the theme, by state

Closes #2998, the second of the three slices of #2572 (slice 6 of
`docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`), a sub-issue of feature #2452 of epic
#1035. The whole family's design is `icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme`; this
change delivers its task group 4, with what groups 1 and 2 left to these four (1.2, 1.3, the state layer, 2.5), and
takes over their requirements. #2997 delivered the icon button and the chip, #2999 delivers progress, refresh and the
skeleton.

## Why

`Checkbox`, `RadioGroup`, `Switch` and `Slider` read 22 slot members that are each a number or a colour, and write the
rest themselves: what a selected box is painted with, what an error draws, what an off track is, how a disabled slider
is dimmed. None states a hover or a pressed look, and a design language cannot say Material 3's switch (a handle of 16,
24 and 28 in three colours), its checkbox that is selected and in error, its state layer of 40 about a box of 18 or its
slider's handle, a bar that narrows under a press. `MaterialTheme` draws the four from an older Material.

## What Changes

- `SelectionControlsTheme` holds one record per control (`CheckboxTheme`, `RadioTheme`, `SwitchTheme`, `SliderTheme`),
  each control's parts as `PartStyle`s: one set at rest and one per condition, the slider's parts as its record's own
  members. `SelectionControlsTheme.Default` states what the four drew, in roles, and `PhotonTheme` answers it.
- The 22 loose members of the slot, `DensityPair` and `ControlMetrics.AtDensity` go.
- A checkbox, a radio and a switch draw a `StateLayer` part where a theme states one.
- A switch's handle is placed by its centre; a slider's handle stands `HandleGap` from its tracks, and its inactive
  track ends in a `Stop` where one is stated.
- `MaterialTheme` states the four from Material's token files.

## For an app

A theme or a `style:` that states the slot writes the parts:
`new SelectionControlsTheme { Checkbox = new() { Rest = new() { Box = new() { Width = 30, Height = 30 } } } }` where it
wrote `new SelectionControlsTheme { Box = new DensityPair { Comfortable = 30 } }`. Under `PhotonTheme` nothing is drawn
differently. Under `MaterialTheme` the four are Material 3's.

## Prior art

**Flutter.** `CheckboxThemeData`, `RadioThemeData`, `SwitchThemeData` and `SliderThemeData`, one theme each. A colour
is a function of the states (`fillColor`, `overlayColor`), the switch's three handle sizes are getters of a private
class of `switch.dart` a theme cannot move, and a slider's parts are painter classes (`SliderComponentShape`,
`SliderTrackShape`) beside `thumbSize` and `trackGap`.

**Jetpack Compose.** `CheckboxDefaults`, `SwitchDefaults` and their siblings over internal token files. Two anatomies
this design takes: a switch's handle placed by its centre, travelling the width less the height, and a state layer
that is a ripple of a stated radius about the mark.

**.NET MAUI.** One colour per control (`CheckBox.Color`, `Switch.OnColor` and `ThumbColor`, a `Slider`'s two track
colours) and the platform's drawing. **Blazor** (Fluent UI): the web component's stylesheet states the look.

What we do better: one shape for every control (a part is a `PartStyle`, a condition a set of them laid over), sizes a
theme can state, the same data on both targets, and a census that fails when a component writes a look.

## Capabilities

### Modified Capabilities

- `theme-slots`: the selection controls' parts and sets, the state layer, the handle by its centre, the slider's gap
  and stop, the slot's default, Material's recipes of the four.
- `catalog-look`: the four write no look.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `SelectionControlsTheme` and the four controls' records; `DensityPair`
  goes; `PhotonTheme`.
- **Components**: `Checkbox`, `RadioGroup`, `Switch`, `Slider`; `ControlMetrics.AtDensity` goes.
- **Material**: the slot, `MaterialSelectionControls`.
- **Realizers**: no change. **Runtime**: the twins in `shared/theme-slots.ts`, the generated design system, the
  transpiled components.
- **Public surface**: moves in `eQuantic.UI.Primitives` alone. **Developer surface outside C#**: does not move.
