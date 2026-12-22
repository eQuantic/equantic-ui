# Tasks

## 1. The time carries the setting

- [x] 1.1 `TokenCss.MotionTime` and its twin `motionTime`, read by every place that writes a transition's time
- [x] 1.2 The token sheet declares `--eq-motion` and brings it to 0 under `prefers-reduced-motion`
- [x] 1.3 A sheet let go before it is dismissed glides by the same function

## 2. Proof

- [ ] 2.1 The parity and style fixtures are written again, and the runtime's suite passes on them
- [ ] 2.2 `reduce-motion-transitions.spec.ts` passes in a browser on this build and fails on `main`'s
- [ ] 2.3 Wrong changes are refused: a delay left bare, a named duration left bare, a rule that takes every transition away
- [ ] 2.4 The document budget and the served runtime's delta are measured

## 3. Documentation

- [x] 3.1 The wiki's Design System page already says that the SDK's transitions rest under less motion, in five languages, which this change makes true in a browser
- [x] 3.2 The ledger
