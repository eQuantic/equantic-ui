## 1. The vocabulary

- [x] 1.1 Merge main once #2358 is on it, which brings `CurveSimulation` and `AnimationRepeat`
- [x] 1.2 `LoopEffect` appends `Scale = 1` and `Fade = 2`, with the enum-values baseline and `EnumValueAbiTests`
- [x] 1.3 `LoopMotion(child, effect, from, to, durationMs, curve, repeat, phase, hideAtRest)`: `From`/`To` replace `FromX`/`ToX`, `repeat: None` and a phase outside 0 up to 1 are refused, and the factory mirrors it
- [x] 1.4 `ProgressBar` and `EmptyState` call the new shape, and the PublicAPI files declare it

## 2. Photon

- [x] 2.1 `EmitLoopMotion` reads the loop's value from a `CurveSimulation` at the frame's time plus the phase, and applies it: a translate for `SlideX`, a scale about the centre for `Scale`, a group-opacity layer for `Fade`
- [x] 2.2 Reduce Motion draws the child still, or nothing where `hideAtRest`, and keeps no frame active
- [x] 2.3 Prove it through a `PhotonHost` stepped in time: every scenario of the spec, each failing with the most plausible wrong change (a scale about the corner, a phase in milliseconds, `Reverse` ignored, a fade on each child instead of the group, Reduce Motion ignored)
- [x] 2.4 A loop's scale is a transform of the paint (`DisplayListBuilder.PushPaintTransform`): a fill and a clip land on their device pixels before it and not after it, so a dot that pulses stays round and centred in every frame, and a still one is painted as it was

## 3. The web

- [x] 3.1 The generated stylesheet carries `eq-scale` and `eq-fade` beside `eq-slide-x`, under the same Reduce Motion rule
- [x] 3.2 The C# lowering and the runtime's twin write the effect's keyframe, the curve as `cubic-bezier()`, the phase as a negative delay and `Reverse` as `alternate`, pinned identical by the parity fixture
- [x] 3.3 A loop takes its child's bounds on both targets, by one helper on each side of the web that `OpacityMask` uses too, read off what the child lowered to, and wrapping a child in either moves nothing
- [x] 3.4 A pin on `Curve`'s shape (a struct of exactly four `float` control points) fails naming this design if it widens, and a parity test enumerates every `Curve` the vocabulary exposes by reflection (the presets and every `MotionSpec` preset's curve), parses the `cubic-bezier()` a loop on it lowers to, evaluates it with an independent CSS timing reference and compares it with `CurveSimulation` at sampled times within a tolerance, against a baseline of curves that may differ that may only shrink and starts empty
- [x] 3.5 Prove it in a browser: a sample's live dot pulses and its typing dots fade in turn, and `prefers-reduced-motion` stills them

## 4. Parity, samples and documentation

- [x] 4.1 `docs/FLUTTER-PARITY.md` gains the row of Flutter's repeating `ScaleTransition`, `FadeTransition` and `Interval`, pinned by `FlutterParityPinTests`
- [x] 4.2 A sample's live dot and typing line, in `DefaultUIDashboard` and in `PhotonDesktop`, watched in a browser and drawn by the desktop's own host, with the Mac's text, at five moments of the period and under Reduce Motion
- [x] 4.3 The wiki's `WriteOnceComponents` documents the effects, the phase and the composition, in every language it is written in, under the version mark of the next release, and Upgrading carries the break
- [x] 4.4 A ledger entry citing #713

## 5. Proof and archive

- [x] 5.1 The full local suites, `TestRuntime` and the samples (`DefaultUIDashboard`, `PhotonDesktop`, `WalletMobile`) build and pass
- [x] 5.2 `./scripts/check-openspec.sh`, then `openspec archive a-loop-pulses-and-fades-in-turn --yes`
