# Tasks

## 1. The runtime refuses

- [x] 1.1 `utils/unboxing.ts`: whether a value outside a box can be a boxed value of a primitive type, and the type it reads as. Verify: `box.spec.ts` refuses a string, a fraction, a BigInt and a number past the range where an int was asked for, and passes an int to a double
- [x] 1.2 `$eq.unbox` and the enum's unboxing ask it. Verify: `enums.spec.ts` refuses a fraction and a number past an unsigned byte's range
- [x] 1.3 `$eq.unboxTo`, the unboxing to a struct of the app's. Verify: it takes an instance of the twin, refuses another struct and a string, and null only for a nullable target

## 2. The compiler writes it

- [x] 2.1 `Boxing.Unbox` writes `$eq.unboxTo` for a struct or a record struct whose twin is a class (`PatternConverter.IsAJsClass`). Verify: the conformance cases over a struct pass on both sides

## 3. Proof

- [x] 3.1 `UnboxingConformanceTests`: every kind of target, both sides, typed and untyped. Verify: 30 cases diverge before the fix, none after
- [x] 3.2 The A/B: a wrong variant that checks only `typeof value === "number"` for the integers fails the cases that separate an int from a double and from a range
- [x] 3.3 The served runtime's growth recorded
- [x] 3.4 The ledger entry under `docs/ledger/`, citing #2488, and the wiki's SupportedFeatures in its five languages
- [x] 3.5 The full local suites
