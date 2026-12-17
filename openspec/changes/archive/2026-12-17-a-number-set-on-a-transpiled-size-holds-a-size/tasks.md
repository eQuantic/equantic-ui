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

- [x] 3.1 `ASizeFromANumberConformanceTests` both ways: 17 pass with the fix, 14 fail with main's eqc, and the two
  that hand a number to `Card` fail with every runtime type passing it through
- [x] 3.2 The transpiled pins change only where a number lands in code eqc writes. Verify: the Compiler suite's pins
  and the runtime's twins hold unchanged
- [x] 3.3 The full local suites: Compiler, Web, Server, Conformance and the runtime
- [x] 3.4 The runtime's delta, recorded: 2 bytes gzipped for the two statics
- [x] 3.5 `ASizeGivenToATranspiledComponentTests` derives the sixteen sizes of the transpiled libraries. Verify: it fails
  with main's eqc and with every runtime type passing a number through

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2425
- [x] 4.2 The wiki's Compiler page, in every language, on the branch named like this one's
