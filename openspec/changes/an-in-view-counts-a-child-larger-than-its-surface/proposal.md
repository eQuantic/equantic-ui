# Proposal

Closes #3351, a Bug under #3142.

## Why

`InView.Threshold` is a part of the child alone: at 0.5 an `InView` reports when half of its child shows. A child taller
than two windows never shows half of itself, so it is never reported, however long the reader stays on it. The same
happens in a scroll view, whose own height is what the child would have to fit twice, and at a threshold of 1 to any
child taller than one window. A feed that counts a view when half of a post has been on screen for a second counts
nothing for its longest posts, on the web and on a phone.

## What Changes

- **A child larger than what it scrolls in counts when it fills that part of the room it can take there.** The room is
  the window, and no more than any scroll view around the child. At 0.5, a post three windows tall counts once it fills
  half the height of the window. A child that fits its room is asked for that part of itself, as it was, so nothing changes
  for it. An app writes nothing new.
- **It is asked of each axis.** A child wider than its room is measured by the width it can take, and a column narrower
  than the window by its height alone.
- **The answer follows the sizes.** A picture that loads, a window that is resized, a phone that turns and a list given
  another height are each heard on the web, as Photon already hears them by comparing in every frame.
- **On the web, a `Threshold` that a render changes is honoured.** The observer kept the one it was made with, where
  Photon reads the node's at every frame.

## Impact

- `eQuantic.UI.Primitives`: `InViewThreshold`, the rule, a static class the browser runs as its transpiled twin. It is
  the one addition to the public surface, and nothing leaves it.
- `eQuantic.UI.Native.Components`: what an `InView` is measured against carries the room beside the part in sight.
- `eQuantic.UI.Runtime`: `shared/in-view.ts`, and `dom/scrollers.ts`, the walk of an element's scrollers that the
  anchored panels already had.
- `openspec/specs/scrolling`, the wiki's page on layout, links and overlays, and Upgrading.
- What an upgrading app may meet: an `InView` with a threshold, around a child larger than its window or its scroll view,
  reports where it reported nothing or later. No line of the app changes.
- Follows `docs/PRINCIPLES.md`: one rule written once for every target, and the browser's own observer kept for what it
  does.
