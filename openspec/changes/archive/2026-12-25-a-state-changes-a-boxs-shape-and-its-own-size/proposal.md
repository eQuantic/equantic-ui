# Proposal

Closes #2569, slice 3 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue
of feature #2452 of epic #1035. It builds on #2568 (the part's look) and #2527 (the style coverage suite), it is
on the 1.0 path, and #2572 and #2574 wait for it. It was designed together with #2602
(`a-part-takes-its-look-for-its-controls-state`) and lands before it.

## Why

A state's diff changes ten things of a box and neither its corners nor its size. Material 3's button morphs to
another shape while pressed (`ButtonSmallTokens.PressedContainerShape` is `CornerSmall`, 8, from a full corner),
and its switch's handle is 16 unselected, 24 selected and 28 while pressed (`SwitchTokens`, version 41.1.19,
read on 2026-12-22). Neither can be stated. Read in Compose's source: the shape glides corner by corner as it is
drawn, and the handle grows about its centre, its content measured again at each size, with the track around it
never laid out again. Flutter draws the same handle with a painter, so there too nothing around it moves.

## What Changes

- **A state states the box's corners.** `StyleDiff.CornerRadius` replaces the box's corners while the state is
  active.
- **A state states the box's own size.** `StyleDiff.Width` and `.Height` give the box's rectangle that size
  about its centre, lay out what it holds in it, and move nothing around it. The box states both of its sides:
  the web and Photon refuse a state's size on a box whose own width and height are not both numbers.
- **Both glide with the box's transition**, on the geometry channel (`StyleChannels.Size`, which now covers a
  box's corners). A corner glides as it is drawn, held to half the box's shorter side first. A person who asked
  for less motion sees the change at once: Photon's clock snaps, and the web's one rule for it is #2673's.
- **A part's look states them.** `PartDiff.CornerRadius`, `.Shape`, `.Width` and `.Height`, and `PartStyle.Width`
  and `.Height`, so a theme states a handle's size at rest, when selected and when pressed.
- **`MaterialTheme`'s buttons morph when pressed**, to the shape their tokens state.
- **What a developer writes**:

  ```csharp
  // A handle that grows while its switch is pressed, and a button that squares its corners.
  Box(new BoxStyle
  {
      Width = 16, Height = 16, CornerRadius = new(8),
      Transition = TransitionSpec.Of(StyleChannels.Size, Motion.Press),
      Pressed = new StyleDiff { Width = 28, Height = 28, CornerRadius = new(14) },
  })

  theme.With(button: new ButtonTheme
  {
      Container = new() { All = new() { Pressed = new() { Shape = ShapeScale.Small } } },
  })
  ```

One public signature is removed, on the experimental track: `PhotonRealizer.Realize` gains a parameter
(`heldControlAt`, which #2602 of the same pull request needs). A box whose transition names `StyleChannels.Size` or `All` now glides a corner a rebuild
changed, where it snapped.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `interaction-states`: a state's corners, a state's size, how both glide, and what less motion draws.
- `theme-slots`: a part's look states its size, and what a state changes of its shape and size.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `StyleDiff`, `PartDiff`, `PartStyle`, `StyleChannels`' doc,
  `BoxStyle.Collapsed`'s refusal. **`eQuantic.UI.Material`**: its buttons' pressed shape.
- **The web realizer and the runtime's twin**: a state's `border-radius`, the drawn radii, the slot of a box a
  state sizes, the geometry channel's transition properties.
- **Photon** (`eQuantic.UI.Native.Framework`, `.Native.Components`): the control's states reach layout through
  one type both walks ask; a state's rectangle; the corners' glide. No shader and no shell changes.
- **The email realizer**: nothing drawn; one line of its baseline per member.
- **eqc**: nothing new to translate; the transpiled pins are regenerated and their diffs read.
- **The components**: none changes. The catalog's `Switch` takes the handle's sizes in #2572.
- **The SDKs and the templates**: untouched.
- **Public surface**: grows, in `eQuantic.UI.Primitives` (contract) and `eQuantic.UI.Native.Framework`
  (experimental: `ControlStates`, `ControlScope`, `ActiveStates`, `LayoutContext.States`,
  `GlideChannel.StateWidth`, `.StateHeight`, `.Corner`). `PhotonRealizer.Realize` (experimental,
  `eQuantic.UI.Native.Components`) gains `heldControlAt`, so its old signature goes. **Developer surface outside C#**: does not move.
- **Principles**: 4 (written once, realized per target), 5 (the names are the box's own, no target's), 6
  (Flutter first: `design.md`, "Prior art"), 9 (the structural fix: the control's states reach layout, where a
  painter per component is what the frameworks have), 15 (the part's look mirrors the box's). It bends none.
- **Depends on**: #2568 (the part's look) and #2527 (on `main`). Nothing else.
