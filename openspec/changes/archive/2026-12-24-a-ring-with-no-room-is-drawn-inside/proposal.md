# Proposal

Closes #2807 and #2830, two Bugs.

## Why

The focus ring is drawn outside a control, two lines that reach 4dp past its edges. Two places lost it.

- **A box that clips cuts it.** A control that fills such a box, the photo a page opens from its header, a table in a card
  or a row from one side of a rounded card to the other, showed nothing when Tab reached it, or two lines above and below
  a row with no ends. The ring of a `Pressable` and the browser's outline of everything else are cut the same way, on the
  web and on Photon.
- **On Photon a control that holds no box gave its ring away.** The first box drawn after the focus took the ring,
  whatever it belonged to, so Tab on a `Pressable` around a text or an image ringed the card below it. What is one stop
  around many boxes gave it to the first of them: a row of tabs with the third one chosen rang the first, a group of
  options its first circle, a table a cell.

#2807 was filed from a header whose picture is a control (#2804), and #2830 while the first was being measured.

## What Changes

- **A control with no room for a ring outside it has it inside**, over what it holds, with the focus colour on its edge.
  It has no room when what clips it, the window included, cuts it on two opposite sides.
- **On Photon the ring is the focused control's**: around a pressable's first box, or around what it holds when it holds
  none, and around the whole of anything else, a row of tabs, a table, a scroll view.
- **A code editor draws no ring on Photon**, as on the web and as a sheet does: its caret and its active cell say where
  the focus is.

An app writes nothing. A control with room keeps the ring it has.

## Impact

- `EmitVisitor`, `PressScope` and two new types of the native components, `ClipRoom` and `PendingRing`.
- `ThemeStylesheet.cs`, and a new module of the runtime, `focus-ring.ts`, which measures the room when the focus arrives.
- `openspec/specs/interaction-states`
- #2531, which makes the ring the theme's, takes its width and its distance to the same two places.
