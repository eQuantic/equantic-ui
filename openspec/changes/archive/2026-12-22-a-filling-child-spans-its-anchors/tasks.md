# Tasks

## 1. Photon

- [x] 1.1 `PositionedRoom` gives a child anchored at both edges of an axis the room between them, without asking whether it fills. Verify: eight kinds of child, anchored on every side, stand where a box does
- [x] 1.2 A child that hugs is not stretched. Verify: a badge keeps its height and a box of 900 its own, and a hugging scroller is capped at the room
- [x] 1.3 What the child is comes from the element tree (`BuiltAt`, `SizedAs`), so it is measured once, in its own room. Verify: a `LayoutBuilder` in a component, a theme, a moving value or an adaptive node there runs once over four frames, told 400 by 580, and a text six stacks deep is measured as often as in one

## 2. Proof

- [x] 2.1 `AFillingChildSpansItsAnchorsTests` on Photon, and `StackRealizerTests.AFillingChildAnchoredOnEverySide_IsAllOfItsAnchor` on the web. Verify: with main's layout the Photon tests of a component, a scroller, a canvas, a theme, an animated builder and an adaptive node fail
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2595
