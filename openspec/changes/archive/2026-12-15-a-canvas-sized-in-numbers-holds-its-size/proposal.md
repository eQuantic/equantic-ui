# Proposal

Closes #2407, a Bug under #2069, which found it on `/layout`.

## Why

`every-route.spec.ts` failed in Chromium on `/layout`: "4 differences from the server's markup, 0 expected". The screen
gained `SweepRing` in #2358, a ring drawn on a `Canvas` inside an `AnimatedBuilder`, so the issue asked which of the four
differences the value that animates causes, and what the server should write for it.

None of them. All four are the ring's `<svg>`: its size classes, its `viewBox` and the two paths the server drew, which
the client's first build did not have. The percentage beside it, built from the same value, matched. The server writes
the value the node appears at, as Flutter's `TweenAnimationBuilder` builds its first frame at its `begin`, and the
client's first build reads that same value (the `motion` spec's "The server draws the arrival value").

The cause is the canvas. C#'s `Canvas(draw, width: 96, height: 96)` crosses with its float to `SizeValue` conversion
passed through, as `[ConversionPassesThrough]` says every node twin normalizes it with `SizeValue.from`. The runtime's
`Canvas` twin did not: it held the number, whose `kind` is nothing, so the browser built a canvas of 96 as one that fills,
with no `viewBox` and nothing drawn until it was measured, where the server had drawn the finished picture. `SweepRing` is
the dashboard's only canvas sized in numbers, so `/layout` was the first page to show it.

## What Changes

- The runtime's `Canvas` twin normalizes a number through `SizeValue.from`, as every other node twin does, before it
  turns a hug into a fill.
- And a size its initializer names (`new Canvas(draw) { Width = 96 }`, which eqc writes into the config the twin
  assigns) is normalized the same way after the config is assigned, a hug staying a hug as C# keeps it.

For a developer: nothing to write. A canvas given its size in dp draws in the browser as the server drew it, and its page
hydrates with no difference.

## Parts reached

- The runtime: `canvas-node.ts`, which the Server bundles into the served runtime. No public or developer surface moves.

## Principles

- PROVING: the unit case fails with main's twin and with the plausible wrong fix (reading the number in the lowering and
  leaving the node holding it), and `every-route.spec.ts` fails on main and passes here.
