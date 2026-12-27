# Proposal

Closes #2418, a Task under #2069, which #2407 left behind.

## Why

`SizeValue`'s conversion from a number and `TileLength`'s are `[ConversionPassesThrough]`: eqc does not call them in the
browser, it hands the twin the number, and the attribute's reason says the twin normalizes it. Nothing held the twins to
that. The `Canvas` twin held its number, and a canvas of 96 was built in the browser as one that fills (#2407), which
only a page using such a canvas, run in a browser, showed.

Deriving every member a number reaches this way found a second twin that keeps it: `BoxStyle` held `MaxWidth` and
`MaxHeight` as the number, and read a zero as no cap at all. C# makes `MaxWidth = 0` a box zero wide (unbounded is Hug,
and its own documentation says a zero is not), and the server's realizer writes `max-width: 0` for it, so the browser
dropped a cap the server wrote.

## What Changes

- `SizeSeamsTests` derives, by reflection over the vocabulary, every member a number crosses into as itself: each
  public constructor parameter and each settable property whose type is the target of a pass-through conversion from a
  number, 25 today. Each must name a case in `size-seams.spec.ts`, and each case there names a member that exists.
- `size-seams.spec.ts` builds each twin as eqc emits it, the number as the argument or in the initializer's config,
  and holds what the twin keeps to the `SizeValue` or `TileLength` C# made.
- The `BoxStyle` twin's `MaxWidth` and `MaxHeight` are Hug unless set, and a number set there is the fixed size C#
  made, a zero included.

For a developer: nothing to write. A box capped at zero is zero wide in the browser as it is on the server and on
Photon, and a member the vocabulary gains tomorrow that takes a size fails the guard until its twin is proven.

## Parts reached

- The runtime: `vocabulary.ts` (`BoxStyle`), which the Server bundles into the served runtime, and the new
  `size-seams.spec.ts`. No public or developer surface moves.
- The tests: `SizeSeamsTests` in eQuantic.UI.Web.Tests, beside `FloatSeamsTests`, which it is modelled on.

## Principles

- The guard is derived, never listed, and fails naming every seam without its case.
- PROVING: the guard fails with the `Canvas` twin as it was before #2407, and a twin that drops its normalization fails
  its case.
