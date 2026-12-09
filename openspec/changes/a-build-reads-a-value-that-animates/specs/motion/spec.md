## ADDED Requirements

### Requirement: A build reads a value that animates

`AnimatedBuilder` SHALL hand its builder a value that moves toward its `value` on every frame, on the web and on Photon,
on the curve and duration of its `motion` (`Motion.State` by default) or on its `spring` when one is given. It SHALL
start at `from` when it first appears, and at `value` when `from` is null. Each frame SHALL rebuild the builder's
subtree alone, and SHALL build no component around it.

#### Scenario: A value moves on its curve

- **WHEN** an `AnimatedBuilder` appears with `from: 0`, `value: 1` and `motion: new MotionSpec(200, Curve.Standard)`,
  and its frames are drawn at 0, 100 and 200 ms
- **THEN** its builder is handed 0, the standard curve's eased value at one half, and 1, on Photon and in the browser

#### Scenario: Nothing moves on arrival without `from`

- **WHEN** an `AnimatedBuilder` appears with `value: 0.4` and no `from`
- **THEN** its first frame hands the builder 0.4, and no frame after it asks to be drawn for the node

#### Scenario: The server draws the arrival value

- **WHEN** a page whose `AnimatedBuilder` has `from: 0` and `value: 1` is rendered on the server
- **THEN** the HTML holds the builder's subtree for 0, and the browser adopts it and moves on from 0

### Requirement: A new target starts from where the value is

When a build hands an `AnimatedBuilder` a different `value`, it SHALL start a new run from the current position, and, on
a spring, with the current velocity. A build that hands the same `value` SHALL leave the run as it is.

#### Scenario: A curve retargets mid-run

- **WHEN** a run from 0 to 1 over 200 ms is at 0.5 and a build hands it `value: 0`
- **THEN** the next frames move from 0.5 to 0 over 200 ms, and never jump to 1 or to 0

#### Scenario: A spring keeps its velocity

- **WHEN** a spring run toward 1 is moving at a positive velocity and a build hands it `value: 0`
- **THEN** the value keeps rising for a moment before it turns toward 0, as `SpringSimulation` from that position and
  velocity answers

### Requirement: A run repeats and ends as asked

With `repeat: Restart` or `Reverse`, an `AnimatedBuilder` SHALL move from `from` to `value` again without end, from the
start or back and forth. A spring with a repeat SHALL be refused when the node is built. A run that comes to rest SHALL
tell `onEnd` once, after the frame that drew the resting value.

#### Scenario: A restarting run loops

- **WHEN** an `AnimatedBuilder` with `from: 0`, `value: 1`, `motion: new MotionSpec(100, Curve.Standard)` and
  `repeat: Restart` is drawn at 50 and 150 ms
- **THEN** the builder is handed the same value at both times

#### Scenario: `onEnd` is told once

- **WHEN** a run from 0 to 1 over 200 ms is drawn at 100, 200 and 300 ms
- **THEN** `onEnd` is told once, after the frame at 200 ms

### Requirement: Reduce Motion draws the target at once

With Reduce Motion on, an `AnimatedBuilder` SHALL hand its builder its `value` on the first frame of every run, ignore
`from`, hold a repeating run at `value`, and tell `onEnd` on that frame.

#### Scenario: A run under Reduce Motion

- **WHEN** Reduce Motion is on, and an `AnimatedBuilder` appears with `from: 0` and `value: 1`
- **THEN** its builder is handed 1 on its first frame, on Photon and in the browser, and `onEnd` is told after it

### Requirement: Simulations answer the same on both targets

`Simulation` SHALL answer a position (`X`), a velocity (`Dx`) and whether it is done (`IsDone`) at a time in seconds.
`CurveSimulation` and `SpringSimulation` SHALL be written once in C#, and the browser's transpiled twins SHALL answer the
same numbers as .NET for the same arguments. `CurveEvaluator` SHALL answer in the browser as it does in .NET.

#### Scenario: A spring's position, both sides

- **WHEN** `new SpringSimulation(SpringSpec.Default, 0, 1, 0)` is asked `X(0.05)`, `Dx(0.05)` and `IsDone(1)` in .NET
  and in the browser
- **THEN** both sides answer the same three values

#### Scenario: A curve's eased value, both sides

- **WHEN** `Curve.Standard.Ease(0.3)` is evaluated in .NET and in the browser
- **THEN** both sides answer the same number
