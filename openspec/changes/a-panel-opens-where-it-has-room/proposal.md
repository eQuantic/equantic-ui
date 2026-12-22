# Proposal

## Why

An `Anchored` panel opened on the side its placement names, whatever the window left it (#2696, under #2498). A select's
list under a field near the foot of the window ran out of it, and nothing reached its last options: the page does not
scroll for a panel, and the panel did not scroll either. A menu opened by a request near the bottom edge, and a hint over
a control at the top, left the window the same way. #1933 had already brought a panel back from the start and the end
edges, and named the vertical flip as what it left out.

## What Changes

- An open panel opens on the side its placement names when it fits there, and on the other side of its anchor when it
  fits only there, on the web and on Photon. Every menu, select, popover, picker, completion list and hint takes it, and
  an app writes nothing for it.
- One that fits on neither side takes the side with more room and is as tall as that room. Its own box keeps its border,
  its corners and its shadow and scrolls what it holds. On Photon a panel nothing inside of which takes the keyboard
  scrolls with the keys, as any scroll view does (#2433).
- An open list shows the option the keyboard is on: when it opens, and as the arrows move.
- An open panel follows its anchor when what holds it scrolls, and is placed again when the window changes size.

## Capabilities

### New Capabilities

### Modified Capabilities

- `anchored-panels`: which side a panel opens on, what one with no room does, and what an open list shows.

## Impact

- `src/eQuantic.UI.Primitives`: `PanelPlacement`, the rule, written once: Photon runs it and the browser runs its
  transpiled twin. It is public API, as every other rule the realizers share.
- `src/eQuantic.UI.Runtime`: `dom/anchor-panels.ts`, in place of `dom/anchor-inset.ts`.
- `src/eQuantic.UI.Native.Components` (`AnchoredPanel`, `PanelRow`, `PhotonRealizer`, `PhotonHost`) and
  `src/eQuantic.UI.Native.Framework` (`LayoutNode.ShowThrough`).
- `src/eQuantic.UI.Compiler`: the folder of the shared rule joins the ones the runtime transpiles. eqc's output for an app
  does not change.

No member an app uses changes, and the developer surface does not move. It follows the rules of `docs/PRINCIPLES.md`
on one rule for every target and on a behaviour the SDK settles itself, and it bends none.
