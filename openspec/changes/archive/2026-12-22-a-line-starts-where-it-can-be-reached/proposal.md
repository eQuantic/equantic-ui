# Proposal

Closes #2596, a Bug under #2498.

## Why

`MainAlign` places what a line has left over. Where the children overflow the line nothing is left, and its contract said
nothing about it, so each target answered by itself. Photon starts them at the line's start. The web wrote CSS's `center` and
`flex-end`, which move the children by half of the overflow, or all of it, before the line's start, where no scroller goes.
Measured in Chrome 159 and Firefox 146, a child 500 wide in a line 300 wide, padded by 10, started at -100 where it was
centred and at -210 where it stood at the end, and Photon starts it at 10. A wide drawing in a centred row of a scroller
loses its left side for good.

## Prior art

- **Flutter**: `RenderFlex` distributes `max(0, free space)`, so under every `MainAxisAlignment` children that overflow
  start at the start and run past the end.
- **.NET MAUI**: `FlexLayout` asks its `JustifyContent` only where the space left is positive, with the same result.
- **Blazor** writes the CSS the app gives it, so the app meets CSS's rule and writes `safe` by itself.

CSS has the same answer in a word: `safe center` and `safe flex-end` stand at the start where the items overflow. Chrome has
it since 115, Firefox since 63 and Safari since 17.6. The theme's colours are `light-dark()`, which needs Chrome 123, Firefox
120 and Safari 17.5, so nothing is written for an engine that has neither.

## What Changes

- **A line's children start at its start where they overflow it, whichever `MainAlign` it has, on both targets.** On the web
  a centred line and one that stands at the end write `safe center` and `safe flex-end`. What fits stands where it stood.
- `MainAlign` documents each member, the overflow included.
- `JustifyContent`, the escape hatch's own, gains `SafeCenter` and `SafeFlexEnd`, the words CSS has for them.

The cross axis and a `Stack`'s alignment do not change: both targets centre what overflows there, as Flutter does.

## Capabilities

### Modified Capabilities

- `flex-layout`: where a line's children stand when they overflow it.
