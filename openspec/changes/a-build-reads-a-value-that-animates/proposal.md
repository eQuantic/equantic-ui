## Why

Closes #1559, a sub-issue of #193 (motion: Hero, simulations beyond the spring, and what `AnimatedBuilder` means in a
declarative model), in the 1.0.0 milestone's block catalog: Edgar decided on 2026-11-15 that 1.0 waits for every block a
complex component needs, so a developer builds any component in C# with the base blocks alone.

Motion here is declarative: a component states what it looks like, and the host interpolates the style between states
(`TransitionSpec`, `LoopMotion`, `Presence`). That covers a colour, a size or an opacity that changes. It does not cover
a value the component's own drawing reads: a progress ring's sweep, a counter that rolls to its total, a chart's bars
growing on arrival. Nothing in the vocabulary hands a build a value that moves over time. `IFrameTicker` exists on both
targets, but no component subscribes to it, and a subscriber that calls `SetState` every frame rebuilds its whole
component, a frame late on the web. `docs/FLUTTER-PARITY.md` lists `AnimatedBuilder` as a GAP, and
`FlutterParityPinTests` pins its absence.

#1560 (friction and gravity) and #1561 (Hero) build on this slice, so it also lays their base: a simulation over time
that both targets evaluate the same way.

## What Changes

- **A node that animates a value and builds from it.** `AnimatedBuilder(value, builder, …)` holds a target value and
  hands the builder the value on its way there, on every frame, on the web and on Photon. When a later build hands it
  another target, it moves from where it is, at the speed it has. The builder's subtree is rebuilt alone, never the
  component around it. Its options:
  - `motion:`, a `MotionSpec` (a duration and a curve, `Motion.State` by default), or `spring:`, a `SpringSpec`, which
    carries its velocity across a change of target;
  - `from:`, the value it starts at when it first appears (by default the target, so nothing moves on arrival);
  - `repeat:`, `None`, `Restart` or `Reverse`, for a value that loops from `from` to the target (a spinner);
  - `onEnd:`, told when the value comes to rest.
- **Simulations, public and written once.** `Simulation` answers a position, a velocity and whether it is done at a
  time, as Flutter's does. `CurveSimulation` (a duration on a `Curve`, with its repeat) and `SpringSimulation` (a
  `SpringSpec` from a start and a velocity to an end) are its first two. They are C# that the transpiler writes into
  the runtime, so the browser and Photon compute the same value at the same time. #1560 adds friction and gravity as
  more of them, and #1561 drives a Hero's rect with one.
- **A curve is evaluated on the web too.** `CurveEvaluator`, server-only today because CSS evaluated every curve on the
  web, crosses to the runtime, since a builder needs the eased number itself.
- **Reduce Motion is honoured.** With it on, the value goes to its target at once, a repeating value holds at rest,
  and `onEnd` is told on that frame.
- **The parity table moves.** The `AnimatedBuilder` row reads DIFFERENT, with its reason. The simulation row names the
  spring as a simulation and leaves friction and gravity to #1560. The stale claim that gesture release uses the spring
  goes, and so does the pin of the absence.

What a developer writes:

```csharp
AnimatedBuilder(Progress, sweep => new Canvas(painter => DrawRing(painter, sweep)), motion: Motion.Enter, from: 0)
AnimatedBuilder(Total, shown => Text(shown.ToString("N0")), spring: SpringSpec.Default)
AnimatedBuilder(1, phase => new Canvas(painter => DrawArc(painter, phase)), motion: new MotionSpec(900, Curve.Standard), from: 0, repeat: AnimationRepeat.Restart)
```

Parts reached:
- the vocabulary (`eQuantic.UI.Primitives`): the node, its factory, the simulations and the curve evaluator;
- the web: the server's lowering draws the starting value, and the runtime runs the simulation on its frame ticker and
  reconciles the builder's subtree in place;
- Photon: a clock keeps each node's simulation and calls the builder at layout, as it calls a `LayoutBuilder`;
- eqc: no change of its own, beyond transpiling the new types.

The public surface grows: the node, the simulations, `AnimationRepeat` and `CurveEvaluator`'s crossing. Nothing is
removed, so there is no break. The developer surface (csproj, appsettings, templates) does not move.

Principles followed (`docs/PRINCIPLES.md`): 4, written once and realized per target (the simulations are one C# source on
both); 6, ask Flutter and then do better (no controller to hold or dispose); 7, the design handoff is the authority (see
the design's note on the spring); and 15, a ready-made component is composed from blocks an app can use as it does.
None is bent.
