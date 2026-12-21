# Tasks

## 1. Measured

- [x] 1.1 A class with a nested type `Net` and a method `net`. Verify: the build writes `Prices$Net` and `Prices$net`
- [x] 1.2 `x.GetType() == typeof(Prices)` over a class that crosses as functions. Verify: it names the class's twin

## 2. Fixed

- [x] 2.1 `StaticFunctions` keeps a class whole where two of its modules differ only in case
- [x] 2.2 `RuntimeTypeEqualityStrategy` refuses a comparison with such a class, EQ2004

## 3. Proof

- [x] 3.1 `AClassThatCrossesAsFunctionsEdgesTests` both ways: each case fails with main's rule for it
- [x] 3.2 The full suites: Compiler 3243, Web 2576 (+1 skipped), Server 811, Conformance 9004 (+1 skipped)

## 4. Documentation

- [x] 4.1 The wiki's SupportedFeatures page, in every language, marked Since 0.3.0-preview.2
- [x] 4.2 One ledger entry under `docs/ledger/` citing #2243
