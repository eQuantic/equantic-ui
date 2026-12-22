## Why

Closes #713, a sub-issue of #193 (motion), in the 1.0.0 milestone's block catalog.

`LoopMotion` is the vocabulary's continuous motion, and `LoopEffect` has one member, `SlideX`: a horizontal translate in
fractions of the node's own width, which the skeleton's shimmer and the indeterminate bar need. Nothing else loops. A
status dot cannot pulse, and a typing indicator cannot fade its dots in turn. falei.pt met both on 0.2.0-preview.60:
its `LiveDot` draws at rest the ring the handoff pulses out of it, and its `TypingLine` draws at fixed opacities the
three dots the handoff fades one after another.

## What Changes

- **Two more effects.** `LoopEffect` gains `Scale`, a uniform scale about the node's centre, and `Fade`, the subtree's
  opacity as one group. Both are transform and opacity only, as spec §06 asks. The enum is append-only: `SlideX` stays
  0, `Scale` is 1 and `Fade` is 2.
- **A loop takes a phase, a curve and a direction.** `LoopMotion(child, effect, from, to, durationMs, curve:, repeat:,
  phase:, hideAtRest:)`:
  - `from` and `to` are the effect's own unit: a fraction of the node's width for `SlideX`, a factor for `Scale`, an
    opacity for `Fade`;
  - `curve:` is the `Curve` each period moves on, linear by default, which is the shimmer's motion today;
  - `repeat:` is #1559's `AnimationRepeat`: `Restart` (the default) starts each period again, and `Reverse` goes back
    and forth. `None` is refused, since a loop with no repeat is not a loop;
  - `phase:` is a fraction of the period the loop starts at, so siblings with phases 0, ⅓ and ⅔ run in turn;
  - `hideAtRest:` moves from an initializer into the constructor, so the factory mirrors it.
- **Composition, not a combined effect.** A ring that grows and fades is a `Scale` loop inside a `Fade` loop with the
  same period. Three dots that fade in turn are three `Fade` loops with three phases.
- **One simulation on Photon.** Photon evaluates every loop with #1559's `CurveSimulation`, at the frame's time
  shifted by the phase, the same arithmetic an `AnimatedBuilder` runs. The web keeps the browser's own clock: each
  effect lowers to a generated keyframe, the curve to a `cubic-bezier()` timing, the phase to a negative delay and
  `Reverse` to `alternate`.
- **Reduce Motion stills them**, as it stills the shimmer: the media query on the web, and the frame's flag on Photon,
  read on every frame. A still loop draws its child unmoved, unscaled and opaque, or nothing where `hideAtRest:` asks.
- **A round box is a disc on Photon.** A box as wide as it is tall with fully round corners is painted and clipped where
  it is, and not moved to whole device pixels, so a dot that pulses stays round and about one centre in every frame.
- **The samples** draw a live dot that pulses and a typing line whose dots fade in turn, on the web and on Photon.

## Break

`LoopMotion`'s constructor and factory take `from`/`to` where they took `fromX`/`toX`, and `hideAtRest:` where the node
took a `HideAtRest` initializer. `FromX` and `ToX` become `From` and `To`. Migration: rename the arguments, and move the
initializer into the call, `LoopMotion(child, LoopEffect.SlideX, from: -1, to: 1, 1400, hideAtRest: true)`.

## Parts reached

- The vocabulary (`LoopEffect`, `LoopMotion`) and its factory, with the two components that call it (`ProgressBar`,
  `EmptyState`). The public surface moves, in `PublicAPI.Unshipped.txt` of Primitives and Components.
- The web realizer, in C# (`WebLoweringVisitor`) and in the runtime's twin (`lowering/interaction.ts`), and the
  generated stylesheet's keyframes (`ThemeStylesheet`).
- Photon's emit (`EmitVisitor`), and the email walk, which draws a loop's child at rest.
- `docs/FLUTTER-PARITY.md` gains the row of Flutter's repeating transitions, and the wiki's `WriteOnceComponents`
  documents the effects in every language it is written in.
- No developer surface outside C# moves.

## Depends on

#2358 (#1559), which brings `CurveSimulation` and `AnimationRepeat`. The code is written on this branch once #2358 is
on main, and main is merged into it then.

## Principles

- **Composite pattern**: a combined motion is two nodes, each with one effect, as any capability wraps any child.
- **The vocabulary speaks no target's language**: `Fade` and `Scale`, not `opacity` or a CSS animation name.
- **No member kept for an old shape**: `fromX`/`toX` and the `HideAtRest` initializer go, with every call site.
- **Enums are append-only** (`EnumValueAbiTests`): the two members are appended.
