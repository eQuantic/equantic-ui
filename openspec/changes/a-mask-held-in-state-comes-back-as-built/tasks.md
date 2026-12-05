## 1. Measure (#2073)

- [x] 1.1 The kept-mask e2e on main, in Chromium: "Changed on the way"
- [x] 1.2 The payload and the hydration spec: the stops are in the payload and not in the spec
- [x] 1.3 The reference assembly eqc reads has no `OpacityGradient` constructor but the record's copy constructor

## 2. Match a member to the built type's public constructor

- [x] 2.1 `HoldsWhatItWasBuiltWith` takes the type being built, and counts only the constructors every build sees
- [x] 2.2 `AValueCrossesAsItsReferenceAssemblyDescribesItTests`, failing on main

## 3. Proof, documentation and the suites

- [x] 3.1 The kept-mask e2e in Chromium, passing
- [x] 3.2 A ledger entry under `docs/ledger/`
- [ ] 3.3 Every test project of the solution with the Conformance suite in full, each read by its exit code
