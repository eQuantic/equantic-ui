# Tasks

## 1. The runtime

- [x] 1.1 `refusedValue` and `refusedInt32` in `guards.ts`, and every hand-written throw takes one. Verify: the runtime's suite passes and `actual-value.spec.ts` fails for a new hand-written one

## 2. Proof

- [x] 2.1 Twenty-four calls of .NET's and five of the vocabulary answered as .NET answers them, value, parameter and message (`ExceptionMessageConformanceTests`). Verify: they fail on main for each call .NET states a value for
- [x] 2.2 The value written in the current culture (`actual-value.spec.ts`)
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2676
- [x] 2.4 An int zero computed as `-0` taken in eight calls, as .NET takes it. Verify: seven fail where the count's guard reads the sign, and the list's `CopyTo` where its own does (`requireAtLeastZero` in `list.ts`)
