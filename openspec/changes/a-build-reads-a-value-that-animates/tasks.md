## 1. Simulations and the curve, written once

- [ ] 1.1 `Simulation` (`X`, `Dx`, `IsDone`, in seconds), `CurveSimulation` with `AnimationRepeat`, and `SpringSimulation` with Flutter's closed forms and tolerance, in `eQuantic.UI.Primitives` as client code
- [ ] 1.2 `CurveEvaluator` loses `[ServerOnly]` and transpiles as it is
- [ ] 1.3 Prove on both sides with the conformance suite: each simulation's `X`, `Dx` and `IsDone` and `Curve.Ease` answer the same in .NET and in the browser, over the critically, under- and over-damped springs, each repeat, and a curve's ends; a spring with a wrong sign in its damping term fails it

## 2. The node

- [ ] 2.1 `AnimatedBuilder` and its factory in the vocabulary, with `value`, `builder`, `motion`, `spring`, `from`, `repeat` and `onEnd`; a spring with a repeat refused when built
- [ ] 2.2 Photon: a `ValueClock` in `NodeState` keeps each node's run, starts a new one from `X` and `Dx` on a new target, calls the builder at layout memoized on the value, keeps the frames coming while a run is live, honours Reduce Motion and tells `onEnd` after the resting frame
- [ ] 2.3 The web: the server lowers the builder at the arrival value; the runtime's `animated-builders` module runs each node's simulation on the frame ticker, calls the builder's twin, lowers and reconciles its subtree in place without a component build, adopts the server's subtree at hydration, and honours `prefers-reduced-motion`
- [ ] 2.4 Prove both ways, stepping time on each target (`RenderFrame(builder, timeMs)` on Photon, a stubbed frame clock in the runtime's specs, the server's lowering at time zero): every scenario of the `motion` spec, each failing with the most plausible wrong change (a retarget that restarts from `from`, a spring that drops its velocity, a frame that builds the component, `onEnd` told on every frame, Reduce Motion ignored)

## 3. Parity, handoff and the tree

- [ ] 3.1 `docs/FLUTTER-PARITY.md`: the `AnimatedBuilder` row reads DIFFERENT with its reason, the simulation row names the spring as a simulation and leaves friction and gravity to #1560, and the stale claim that gesture release uses the spring goes; `FlutterParityPinTests` stops pinning `AnimatedBuilder`'s absence and pins the row
- [ ] 3.2 `docs/design/status.json`: the spring's probe allows the node's and the simulation's read of `SpringSpec`, and its claims say the roles stay a request
- [ ] 3.3 The PublicAPI files, the transpiled twins and the runtime's mirror of the vocabulary, and the served runtime's budget
- [ ] 3.4 A sample's own progress ring, drawn in C#, animates its sweep with `AnimatedBuilder` in `DefaultUIDashboard` and in `PhotonDesktop`, watched in a browser and in the desktop shell
- [ ] 3.5 A ledger entry citing #1559, and the wiki's `WriteOnceComponents` page, where `LoopMotion` and `Presence` are, in every language it is written in

## 4. Proof and archive

- [ ] 4.1 The full local suites, `TestRuntime` and the samples (`DefaultUIDashboard`, `PhotonDesktop`, `WalletMobile`) build and pass
- [ ] 4.2 `./scripts/check-openspec.sh`, then `openspec archive a-build-reads-a-value-that-animates --yes`
