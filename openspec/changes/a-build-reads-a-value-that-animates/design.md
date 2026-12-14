## Context

The vocabulary's motion is declarative. A style carries a `TransitionSpec`, and the host interpolates between the
style a component built before and the one it builds now. On the web that is a CSS transition, and on Photon
`TransitionClock` evaluates it as a pure function of time, starting a new target from the current value. `LoopMotion`
and `Presence` are the same kind of thing: a node that names a motion, and each target plays it.

None of them hands a value to the component's own code. A progress ring that draws its sweep with a `Canvas`, a counter
that rolls to its total, or a bar that grows from zero needs the number itself, frame by frame. What exists today:
- `IFrameTicker` runs a frame loop on both targets (`PhotonFrameTicker`, the web's one `requestAnimationFrame` loop).
  No component subscribes to it, and one that did would call `SetState` on every frame, rebuilding the whole component,
  and on the web it would paint a frame late, since a `setState` waits for the next frame.
- `LayoutBuilder` is the one node that calls a function of the developer's while the host lays out. Photon calls it at
  layout, memoized per room. The runtime calls it when a `ResizeObserver` reports a new room, and marks the component
  above it for a build.
- `SpringSpec` (stiffness, damping, mass) is declared and unused. There is no simulation abstraction. `DragClock`
  glides a release over a fixed duration with no velocity, and `ScrollClock` decays a fling per frame.
- `CurveEvaluator` (Newton, then bisection) is `[ServerOnly]`, because CSS evaluated every curve on the web.
- `PhotonTester` and `ComponentTester` draw at time zero. Native tests step time with `RenderFrame(builder, timeMs)`,
  and the runtime's specs stub `requestAnimationFrame`.

## How Flutter solves it

Flutter answers with two layers:
- **The imperative layer.** An `AnimationController` is a value from 0 to 1 that a `Ticker` advances. The developer
  creates it, drives it (`forward`, `animateTo`, `repeat`, `fling`, `animateWith(Simulation)`) and disposes it.
  `AnimatedBuilder(animation:, builder:, child:)` listens to it and rebuilds its builder on every tick. Its `child` is
  built once and handed back, so only the builder's own nodes are rebuilt.
- **The declarative layer.** `TweenAnimationBuilder<T>(tween:, duration:, curve:, builder:, onEnd:)` owns its controller.
  On the first build it moves from the tween's `begin` to its `end`. When a later build hands it a new `end`, it moves
  there from the value it has.

Under both sits `Simulation`: `x(t)`, `dx(t)` and `isDone(t)`, in seconds. `SpringSimulation`, `FrictionSimulation`
and `GravitySimulation` are its kinds, and a controller drives any of them. `docs/FLUTTER-PARITY.md` already decided
that we keep only the declarative layer: there is no controller to leak and no `dispose` to forget. This change takes
`TweenAnimationBuilder`'s behaviour, `AnimatedBuilder`'s name and Flutter's `Simulation`. It drops the controller, the
`Tween` and the `child`, for the reasons below.

## Decisions

### 1. A node that holds a target, named `AnimatedBuilder`

`AnimatedBuilder(double value, Func<double, VisualNode> builder, MotionSpec? motion = null, double? from = null,
AnimationRepeat repeat = AnimationRepeat.None, Action? onEnd = null)` is a node and a factory
of the same shape. Its behaviour is `TweenAnimationBuilder`'s. Its name is the one a Flutter developer reaches for when
a build must read a moving value, and the one the parity table's row carries. `TweenAnimationBuilder` would promise a
`Tween` that does not exist here.

- **The target is `value`.** A build that hands a different `value` starts a new run from the current position. A build that hands the same one changes nothing, so a component can rebuild freely while its value moves.
- **The motion.** `motion:` is a `MotionSpec`, the duration and the curve the motion tokens already name, with
  `Motion.State` by default. A run lasts its duration whatever the distance. A spring is not an option yet (decision 8).
- **`from:` is the arrival value.** It is used once, when the node first appears. Left null, the node starts at
  `value`, so nothing moves on arrival unless the developer asks.
- **`repeat:`** is `None`, `Restart` (from `from` to `value`, again) or `Reverse` (there and back).
- **`onEnd:`** is told once when a run comes to rest, after the frame that drew the resting value, so a `SetState` in it
  builds normally. A repeating run never ends.
- **No `child:`.** Flutter's `child` spares a subtree that the component's build re-creates. Here the builder closes
  over nodes the component built once, in its `Build`, and only the nodes the builder creates are made again.

### 2. The value is a number, and a type that animates lerps from it

The builder receives a `double`. Anything that is not a number moves by a progress from 0 to 1, which the builder
turns into what it draws: an angle, a width, an opacity. No vocabulary type carries a lerp today, and this change adds
none. A slice that needs one adds it to its type, as #1561 will for a Hero's rect. A generic `AnimatedBuilder<T>` with a
`Tween<T>` would need one interpolation per type on both targets, and a generic twin, for what one number and the
builder already say. The parity table's "nothing holds a tween" stays true.

### 3. `Simulation` is public, in seconds, and written once

```csharp
public abstract class Simulation
{
    public abstract double X(double time);     // the position at `time` seconds
    public abstract double Dx(double time);    // the velocity, per second
    public abstract bool IsDone(double time);
}
```

- **The names and the unit are Flutter's.** Physics is written per second (a spring's stiffness and damping, a
  friction's drag, gravity), so seconds keep the simulations #1560 adds as their formulas read. A `MotionSpec`'s
  milliseconds convert at the edge.
- **`CurveSimulation(from, to, durationMs, curve, repeat)`** eases `from` to `to` on the curve. Its velocity is the
  curve's slope, scaled. With a repeat it is never done.
- **Written once, run on both targets.** They live in `eQuantic.UI.Primitives` as client code, so eqc writes them into
  the runtime the way it writes the code editor's and the sheet's engines. The browser and Photon then compute the same
  number at the same time, and the conformance suite executes both sides.
- **The base for #1560 and #1561.** The shape holds a velocity-carrying simulation as it is: `Dx` is what a spring
  needs to continue a run, and `IsDone` is what a spring, a friction or a fall answers instead of a duration. #1560 adds
  `SpringSimulation`, `FrictionSimulation` and `GravitySimulation` as kinds of it, and widens the node with a `spring:`
  once the open question is answered. #1561 runs a `CurveSimulation` from 0 to 1 over a route change and lerps a Hero's
  rect from it.

### 4. A change of target starts from where the value is

At the moment a new `value` arrives, the clock reads the running simulation's `X` and `Dx`, and hands both to the
motion that makes the next run. A curve starts a new `CurveSimulation` from that position to the new target over the
full duration, which is `TransitionClock`'s rule for a style, and has no use for the velocity. A spring will start from
that position with that velocity, so it bends instead of stopping, and the clock already hands it what it needs.

### 5. Each target keeps a clock per node, and rebuilds only the builder's subtree

**Photon.** A `ValueAnimation` sits in the node element's state, where a layout builder keeps its own, and keeps per
position the simulation, its start time and its target. It is the vocabulary's, transpiled for the browser too. The realizer calls the builder at layout, as it calls a `LayoutBuilder`,
with the value at the frame's time. It memoizes the result on the value, so a frame that does not move the value builds
nothing. While a simulation is not done, the node marks motion active, and the host keeps asking for frames, as it does
for a transition.

**The web.**
- *The server* lowers the builder at the arrival value (`from`, or `value`), so the page arrives drawn.
- *The runtime* keeps the same per-node state in an `animated-builders` module. While a run is live it subscribes to
  the frame ticker. On each frame it evaluates the transpiled simulation, calls the builder's twin, lowers the result
  and reconciles it under the node's own element, a wrapper that draws no box (`display: contents`, as `InView`'s), so
  a parent reads the fill and the cap of the child built for the arrival value. That is the path a layout builder's
  child takes, without marking the component above for a build.
- *Hydration* adopts the server's subtree and starts any run from the arrival value.

### 6. `CurveEvaluator` crosses to the runtime

A builder needs the eased number, which CSS never hands back. `CurveEvaluator` loses `[ServerOnly]`, and its Newton and
bisection steps transpile as they are. One evaluator on both targets replaces the browser's own for this path, and the
conformance suite holds the two sides equal. CSS transitions keep evaluating the curves of styles, as they do today.

### 7. Reduce Motion

With Reduce Motion on (the platform's setting on Photon, `prefers-reduced-motion` on the web), a new target is drawn at
once. `from:` is ignored, a repeating run holds at `value`, and `onEnd:` is told on that frame. This is the rule styles
follow on Photon (a transition snaps), and it keeps a reader of the number from waiting on motion they asked to remove.

### 8. The spring waits for the handoff (open question, owned by #1560)

`docs/design/status.json` records the spring as a request: the handoff says not to spec springs yet, and its probe
fails when `SpringSpec` is read outside `Tokens.cs`. A guard is not relaxed so a slice can pass, so this slice reads no
`SpringSpec` and leaves the probe as it is. Whether a spring may be a value the developer passes before the handoff
specs a spring role is with Edgar (principle 7). #1560 owns the answer and brings `SpringSimulation` and the node's
`spring:` with friction and gravity.

## Rejected

- **A controller.** An object the developer creates, drives and disposes is the imperative model the parity table
  turned down: it leaks when not disposed, and it puts time in the component's state.
- **`SetState` from `IFrameTicker`.** It works today and rebuilds the whole component on every frame, a frame late on
  the web. The node rebuilds only its subtree, on the frame that computed the value.
- **CSS for the web.** A transition or a keyframe animation moves a style, and hands no number to a builder.
- **A generic `AnimatedBuilder<T>` with tweens.** See decision 2.

## Risks / Trade-offs

- **The web rebuilds a subtree every frame.** A builder that makes a large subtree costs its lowering and its
  reconciliation on every frame of the run. The node is meant for the drawing that reads the value (a `Canvas`, a
  `Text`, a bar), and the documentation says so. A builder's cost on the web is measured in the proof.
- **The two targets sample time differently.** Each draws the value at its own frame's time, so two frames of the same
  run may differ between targets. The value at a given time is the same, and that is what the conformance suite holds.
- **The served runtime grows** by the lowering's entry for the node and the walk that lowers its child again, and the
  budget records it. The simulations, the curve evaluator and the builder module are entries of the module set, which a
  page loads when it shows the node.
- **The web lays the parent out per build, not per frame.** A parent reads the fill and the cap of the child built for
  the value the node appears at, where Photon, which lays out every frame, reads the child it shows. The two agree
  while a builder answers a child of the same fill and cap for every value, which the node's documentation asks.
- **A frame lowers the child as a component's re-lowering does**, with the same two gaps: a lifecycle hook of a
  component mounted inside the child runs at the next pass rather than on the frame, and an enclosing disabled control
  is not read again on a frame.
