# Tasks

## 1. The names

- [x] 1.1 `StyleAtomizer.AtomicClass` and its twin `atomicClass` mint every atomic class, `StyleSink` and the
  runtime's three atomizers through them, a hash that starts `vc`, `vm` or `vx` after an underscore
- [x] 1.2 `gateCondition` reads a gate's name only as the writers spell one, so `isAdaptiveGate`,
  `adaptiveGateRules` and `adaptiveGateOpen` answer nothing for any other class
- [x] 1.3 `height:38px` joins the shared atomizer fixture, and `ADeclaration_IsNeverNamedAsAnAdaptiveGateIs`,
  `names no declaration as an adaptive gate is named`, `a class that only starts as a gate does is no gate` and
  `Pressable lifts nothing under a child that draws a box` fail against `main`'s atomizers and pass with the fix
- [x] 1.4 The web tests (2304) and the runtime's suite (4001) pass; the back office of francine-bolos/francinebolos-web,
  whose every page failed `HydrationAssert` on a 38 dp chevron, is the case it came from

## 2. Documentation

- [x] 2.1 The wiki's DesignSystem page in five languages says the escaped name
- [x] 2.2 The ledger entry, under `docs/ledger/`
