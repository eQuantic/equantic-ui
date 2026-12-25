# Proposal

## Why

An `Anchored` panel opened on the side its placement names, whatever the window left it (#2696). A select's list under a
field near the foot of the window ran out of it, and nothing reached its last options: the page does not scroll for a
panel, and the panel did not scroll either.

On the web it was also a box of the page, so what cut its anchor cut it (#2806). A list opened in a row that scrolls
sideways showed 2 of its 85 points, and in Photon, where a panel is a layer of the window, all of them. A box that clips
around one with a transform cut it too, and a raised box after its anchor was drawn over it. And its own element, which
scrolls, cut the shadow it was given (#2738).

## What Changes

- An open panel opens on the side its placement names when it fits there, and on the other side of its anchor when it
  fits only there, on the web and on Photon. Every menu, select, popover, picker, completion list and hint takes it, and
  an app writes nothing for it.
- One that fits on neither side takes the side with more room and is as tall as that room. Its own box keeps its border,
  its corners and its shadow and scrolls what it holds.
- An open list shows the option the keyboard is on: when it opens, and as the arrows move.
- On the web an open panel stands over the whole page, in the browser's top layer: no scroller, no box that clips and no
  transform around its anchor cuts it, and no raised box covers it. It follows its anchor in every frame, and leaves with
  it while a scroller shows no part of the anchor.
- A panel's shadow shows on all of its sides.
- A closed panel that stays in the page, a hint at rest or one that glides, takes no room in what a scroller around it
  scrolls.

## Capabilities

### New Capabilities

### Modified Capabilities

- `anchored-panels`: which side a panel opens on, what one with no room does, what an open list shows, and what cuts a
  panel on the web, which is nothing.

## Impact

- `src/eQuantic.UI.Primitives`: `PanelPlacement`, the rule, written once: Photon runs it and the browser runs its
  transpiled twin. It is public API, as every other rule the realizers share.
- `src/eQuantic.UI.Runtime`: `dom/anchor-panels.ts` in place of `dom/anchor-inset.ts`, and `dom/top-layer.ts`.
- `src/eQuantic.UI.Web`: `ThemeStylesheet`, what a raised element takes back from the browser's own sheet, and what a hint
  takes at rest.
- `src/eQuantic.UI.Native.Components` (`AnchoredPanel`, `PanelRow`, `PhotonRealizer`, `PhotonHost`) and
  `src/eQuantic.UI.Native.Framework` (`LayoutNode.ShowThrough`).
- `src/eQuantic.UI.Compiler`: the folder of the shared rule joins the ones the runtime transpiles. eqc's output for an app
  does not change.

No member an app uses changes, and the developer surface does not move. It follows the rules of `docs/PRINCIPLES.md`
on one rule for every target and on a behaviour the SDK settles itself, and it bends none.
