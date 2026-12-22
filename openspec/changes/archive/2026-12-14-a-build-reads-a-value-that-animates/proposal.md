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

#1560 (friction, gravity and the spring) and #1561 (Hero) build on this slice, so it also lays their base: a simulation
over time that both targets evaluate the same way.

## What Changes

- **A node that animates a value and builds from it.** `AnimatedBuilder(value, builder, …)` holds a target value and
  hands the builder the value on its way there, on every frame, on the web and on Photon. When a later build hands it
  another target, it moves there from where it is. The builder's subtree is rebuilt alone, never the component around
  it. Its options:
  - `motion:`, a `MotionSpec`, the duration and the curve the motion tokens name (`Motion.State` by default);
  - `from:`, the value it starts at when it first appears (by default the target, so nothing moves on arrival);
  - `repeat:`, `None`, `Restart` or `Reverse`, for a value that loops from `from` to the target (a spinner);
  - `onEnd:`, told when the value comes to rest.
- **Simulations, public and written once.** `Simulation` answers a position, a velocity and whether it is done at a
  time, as Flutter's does. `CurveSimulation` (a duration on a `Curve`, with its repeat) is the first. It is C# that the
  transpiler writes into the runtime, so the browser and Photon compute the same value at the same time. The node runs
  any `Simulation` and starts a new target from the running one's position and velocity, so #1560's friction, gravity
  and spring join without changing the node or the shape. #1561 drives a Hero's rect with a `CurveSimulation`.
- **A curve is evaluated on the web too.** `CurveEvaluator`, server-only today because CSS evaluated every curve on the
  web, crosses to the runtime, since a builder needs the eased number itself.
- **Reduce Motion is honoured.** With it on, the value goes to its target at once, a repeating value holds at rest,
  and `onEnd` is told on that frame.
- **The parity table moves.** The `AnimatedBuilder` row reads DIFFERENT, with its reason, and the pin of its absence
  goes. The simulation row names `CurveSimulation` and leaves the spring, friction and gravity to #1560, and its stale
  claim that gesture release uses the spring is corrected. The design handoff's spring probe is not touched: nothing
  here reads `SpringSpec`.

What a developer writes:

```csharp
AnimatedBuilder(Progress, sweep => new Canvas(painter => DrawRing(painter, sweep)), motion: Motion.Enter, from: 0)
AnimatedBuilder(Total, shown => Text(shown.ToString("N0")), motion: Motion.State)
AnimatedBuilder(1, phase => new Canvas(painter => DrawArc(painter, phase)), motion: new MotionSpec(900, Curve.Standard), from: 0, repeat: AnimationRepeat.Restart)
```

Parts reached:
- the vocabulary (`eQuantic.UI.Primitives`): the node, its factory, the simulations and the curve evaluator;
- the web: the server's lowering draws the starting value, and the runtime runs the simulation on its frame ticker and
  reconciles the builder's subtree in place;
- Photon: a clock keeps each node's simulation and calls the builder at layout, as it calls a `LayoutBuilder`;
- eqc: no change of its own, beyond transpiling the new types.

The public surface grows: the node, `Simulation`, `CurveSimulation`, `AnimationRepeat` and `CurveEvaluator`'s crossing.
Nothing is removed, so there is no break. The developer surface (csproj, appsettings, templates) does not move.

## Open question, owned by #1560

May a spring be a value the developer passes (`spring: SpringSpec`) before the design handoff specs a spring role?
`docs/design/status.json` records the spring as a request, and its probe fails when `SpringSpec` is read outside
`Tokens.cs`. This slice leaves the probe as it is and adds no spring. The question is with Edgar, and #1560 brings
`SpringSimulation` and the node's `spring:` option with friction and gravity once he answers.

Principles followed (`docs/PRINCIPLES.md`): 4, written once and realized per target (the simulations are one C# source on
both); 6, ask Flutter and then do better (no controller to hold or dispose); 7, the design handoff is the authority (the
spring waits for it); and 15, a ready-made component is composed from blocks an app can use as it does. None is bent.
