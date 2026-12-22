# Tasks

## 1. One reading of a composite value

- [x] 1.1 `ThemeVarMap.Rewrite` reads a composite value once, start to end, the stepped colours first at each position
- [x] 1.2 The runtime's `rewrite` reads it the same way
- [x] 1.3 A value that holds no token passes through before it is read

## 2. Proof

- [x] 2.1 `ContrastLevelStylesheetTests.ARoleWhosePairAnotherRoleShares_ReadsItsOwnVariable` asserts whole composite values, where it asserted only the start of one; it fails with the old reading
- [x] 2.2 The twin's `style-atomizer-shared-pair.spec.ts` asserts the same values; it fails with the old reading
- [x] 2.3 The atomizer's shared fixture carries the shared-pair theme's composites, and both suites replay them

## 3. Documentation

- [x] 3.1 One entry under `docs/ledger/`
