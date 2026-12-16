# Tasks

## 1. Measured

- [x] 1.1 A size from a number in code eqc writes. Verify: `SizeValue s = 300; return s.Kind;` answers `Fixed` in .NET
  and nothing in the browser on main

## 2. Fixed

- [x] 2.1 `UserDefinedOperators.ConversionCrosses` decides by where the value lands, `LandsInAHandWrittenTwin`, which
  `ValueFlow` and the cast strategy hand it from the bound tree. Verify: the conformance cases pass, and fail with main's
  eqc
- [x] 2.2 `SizeValue.fromFloat` and `TileLength.fromFloat` in the runtime. Verify: `VocabularyConversionTests` holds
  both conversions to them

## 3. Proof

- [ ] 3.1 `ASizeFromANumberConformanceTests` both ways, and with an assignment's target read alone
- [ ] 3.2 The transpiled pins change only where a number lands in code eqc writes
- [ ] 3.3 The full local suites: Compiler, Web, Server, Conformance and the runtime

## 4. Documentation

- [ ] 4.1 One ledger entry under `docs/ledger/` citing #2425
