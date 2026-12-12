- **2026-12-12 · A component's build reads a value that animates, on the web and on Photon**: a block of the 1.0
  catalog under #193 ([#1559](https://github.com/eQuantic/equantic-ui/issues/1559)). `AnimatedBuilder(value, builder)`
  hands its builder a value on its way to `value`, on every frame, on the curve and duration of a `MotionSpec`, from
  `from:` when the node appears, with a `repeat:` and an `onEnd:`. A build that hands another value starts a run from
  where the value is, and a frame rebuilds only the builder's child. `Simulation` (position, velocity and rest, in
  seconds, as Flutter's) and `CurveSimulation` are written once in a new `Motion` folder of the vocabulary, which the
  runtime transpiles, together with `ValueAnimation`, the run each target keeps per node, and `CurveEvaluator`, no
  longer server-only, so the browser and Photon compute the same value. The parity table's `AnimatedBuilder` row reads
  DIFFERENT. The spring stays out until the design handoff specs it, an open question #1560 owns. Proposed and archived
  through OpenSpec, with the `motion` capability's first requirements.
