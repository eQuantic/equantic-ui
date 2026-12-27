# Design

The family's design, D2, D4, D5, D9 and D10 of
`icon-buttons-selection-chips-and-progress-take-their-look-from-the-theme/design.md`, narrowed to the checkbox, the
radio, the switch and the slider, with what reading the sources, measuring and writing the code changed. Where this
file and that one differ, this one is what was built.

## Prior art

**Flutter** states each of the four in a theme of its own (`CheckboxThemeData`, `RadioThemeData`, `SwitchThemeData`,
`SliderThemeData`): a colour is a function of the states, the switch's handle sizes are private getters of
`switch.dart`, a slider's parts are classes that paint. Its cost is four vocabularies for a state and a handle whose
size no theme can say. **Blazor** (Fluent UI) leaves the look to the web component's stylesheet. **.NET MAUI** states
one colour per control and lets the platform draw. **Compose** is the source of the two anatomies below. This design
takes one shape for every control, a part that is a `PartStyle` and a condition that is a set of them.

## Decisions

### Parts and sets

| Record | Parts | Sets | Numbers |
|---|---|---|---|
| `CheckboxTheme` | `Box`, `Mark`, `Label`, `StateLayer` | `Rest`, `Compact`, `Selected`, `Mixed`, `Error`, `SelectedError` | `Gap` |
| `RadioTheme` | `Ring`, `Dot`, `Label`, `StateLayer`, `Title` | `Rest`, `Compact`, `Selected` | `Gap`, `RowHeight`, `OptionGap` |
| `SwitchTheme` | `Track`, `Handle`, `StateLayer` | `Rest`, `Compact`, `Selected` | none |
| `SliderTheme` | `Container`, `ActiveTrack`, `InactiveTrack`, `Handle`, `Stop` | none, the parts are the record's own | `HandleGap`, `MinWidth` |

### One order, written once

`SelectionParts.Lay` is the one order of the four: each layer's `Rest` and then, on a compact target, its `Compact`,
the layers from the SDK's `Default` to the instance's style; then each condition the control is in, in the order its
record declares them, across the layers, the combination last. A nearer layer's look at rest stands over a farther
one's compact look, as `Chip` has it, so a theme that states a box of 30 keeps it on a compact target where it states
no compact one.

`SelectedError` is laid while a checkbox is in error and checked or indeterminate.

### A part's whole look is drawn

A part that is a node of its own is that node's `BoxStyle`. The mark of a checkbox is a glyph and the label of a radio's
option a line of text, which take an ink, and a size or a type: where the look applied in the condition the control is in
states more than that, disabled included, it is drawn on a box around the node, and nowhere else, so Photon's controls
hold the nodes they held. The census found that a fill stated only for disabled was dropped while the question left the
condition out.

The radio group's heading takes its `Title`'s disabled diff, and `Default` states an empty one, so the heading of a
disabled group reads as at rest, as it did.

### The state layer

A box of its look's size, positioned at `(mark − layer) / 2` in a stack with the mark, declared after it and so
OVER it, where the family's design put it behind. A state layer covers its content: Compose draws the content and
then the layer (`Ripple.kt`, `RippleNode.draw`). And behind is not the same on both targets today: measured in
Chrome, a positioned child is painted over a sibling in flow whatever their order, while Photon paints in child
order (a gap, under "Gaps this found"). A look that states nothing adds no node, so Photon's controls build the tree
they built. On a switch the layer is about the handle and inside its `Draggable`, so it travels with it.

### The switch's handle

Placed by its centre, half the track's height from the end it rests at, its travel the track's width less its height.
`SwitchInset` is gone from the slot. Under `PhotonTheme` the handle stands where an inset of 3 put it, at both
densities.

### The slider

`HandleGap` is the row's gap. A track's corners are its look's, else full on its outer end alone. The stop is a child
of the inactive track's box, at its end, so the track's padding is its space from the end: no member of its own. A
disabled slider is dimmed as one group at `Container.Disabled.Opacity`, else the theme's `DisabledOpacity`; each part
states what it does about it. The handle stands in no `Pressable`, so where it states a hover, focus or pressed look
the slider is wrapped in a `Control` (#2602), and in no node where it states none.

### Disabled

A part that states no `Disabled` diff is dimmed, and one that states an empty one is drawn as at rest. `Default`
states empty diffs where the four drew a part as at rest: a checkbox's box and mark, a radio's ring and dot, a
switch's handle, a slider's inactive track and handle. A language states a diff of its own for each, since an empty
one of the floor's is merged under it.

### Material

`MaterialSelectionControls` states the token files' numbers. Three things they do not state come from the source that
does, and the package says so:

- **The colour of each state layer**, from Material Web's `_md-comp-checkbox`, `_md-comp-radio-button` and
  `_md-comp-switch` tokens. It is not "the mark's own colour" under every state: on a checkbox and a radio button a
  press swaps it (`OnSurface` while selected, `Primary` while not). A checkbox in error is `Error` under all three.
- **The radio's dot is 10 across**, not the 12 the family's design states: `RadioButton.kt` draws a circle of radius
  `RadioButtonDotSize / 2 − RadioStrokeWidth / 2`, which is 5.
- **The slider's inner corner is 2** (`Slider.kt`, `TrackInsideCornerSize`).

The stop stands 4 from the track's end (`StopIndicatorTrailingSpace`), where Compose draws it 6 from it: the token is
stated. A checkbox's box is the token's 18, where Compose draws 20 under a `TODO`. Material does not shrink the four
on a dense layout, so no `Compact` is stated, and the SDK's own compact numbers give way to the theme's at rest.

## Gaps this found

- **A `Stack` does not paint in child order on the web.** A `Positioned` child is painted over a sibling in flow that
  was declared after it, because the lowering leaves the sibling in flow and CSS paints positioned boxes later.
  Photon paints in order. Nothing in the vocabulary says "behind" on both.

## Measured, and not

- **1.2, a state layer takes no room.** Measured on both targets before the components changed, a box of 40 at −11 about a mark of
  18 (`AStateLayerMovesNothingTests` and its browser half): the row, the stack, the mark and the label stand where
  they stood.
- **1.3, a box inside a `Draggable`, while dragged.** On Photon the pressed look ends once the drag arms (`ADragTakesThePressTests`,
  `PhotonHost.TakePress`). On the web the press stays through the drag: in Chromium a handle pressed to 30 is still
  30 wide after the drag carried it past the slop of 12 (`control-states.spec.ts`). So Material's slider handle
  narrows under a press and a focus on both targets and through a drag on the web alone, which is #2481's on Photon.
- **1.5, the theme's JSON before the change.** `PhotonTheme` 11915 bytes (3508 gzip), `MaterialTheme` 25313 (3646
  gzip), from `ThemeBridge.SerializeJson` with each record a theme carries written as `{}`. After it: `PhotonTheme`
  11483 (3390), smaller because the slot crosses as `default`, and `MaterialTheme` 36663 (4190), 11350 bytes more
  for the four controls' parts (544 gzip).
- Not measured: the frame of a gallery of the controls in `PerfHarnessTests`.

## Sources, read on 2026-12-26

- Compose Material 3 `androidx-main`, the token files at 41.1.19 (their header): `CheckboxTokens.kt`,
  `RadioButtonTokens.kt`, `SwitchTokens.kt`, `SliderTokens.kt`, `StateLayerTokens.kt`, `MeasurementTokens.kt`, and
  `Checkbox.kt`, `RadioButton.kt`, `Switch.kt`, `Slider.kt`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>.
- Material Web's tokens at v0.192, `_md-comp-checkbox.scss`, `_md-comp-radio-button.scss`, `_md-comp-switch.scss`,
  `_md-comp-slider.scss`, under
  <https://raw.githubusercontent.com/material-components/material-web/main/tokens/versions/v0_192/>.
- <https://m3.material.io/components/checkbox/specs> and its radio button, switch and sliders pages answered only
  "This website requires JavaScript": no number is taken from them.
