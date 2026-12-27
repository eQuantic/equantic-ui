# Tasks

## 1. The runtime refuses

- [ ] 1.1 `$eq.castTo`: a value of the type, null and an object of no class pass, and anything else throws. Verify: `box.spec.ts` refuses another class, a string, a number, a list and a box
- [ ] 1.2 `$eq.unbox` knows a string. Verify: `box.spec.ts` refuses a number, a decimal and a box where a string was asked for

## 2. The compiler writes it

- [ ] 2.1 `ReferenceCast`, asked by `ValueFlow.Apply`. Verify: the conformance cases over a cast and a `foreach`
- [ ] 2.2 `Cast<T>()` hands its elements to it. Verify: the conformance cases over a sequence
- [ ] 2.3 A class the cast names is imported as a value, and a base that casts to its heir loads from either page. Verify: the bundle runs from both

## 3. Proof

- [ ] 3.1 `ReferenceCastConformanceTests`, both sides, typed and untyped. Verify: what fails without the change is counted
- [ ] 3.2 The core with and without a check in the runtime's twins, measured
- [ ] 3.3 The served runtime's growth recorded, the pins regenerated and read
- [ ] 3.4 The ledger entry citing #3050, and the wiki's SupportedFeatures in its five languages and Upgrading in its two
