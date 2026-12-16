# Tasks

## 1. The owner counts

- [x] 1.1 `BuildOwner.Comparisons`, an `int`, and `BuildOwner.CanUpdate`, through which `Build`, `Take`, `Element.UpdateChild` and `NodeElement`'s matching compare. Verify: the public surface declares `BuildOwner.Comparisons.get -> int` and nothing else
- [x] 1.2 The rule written in `BuildOwner.CanUpdate` alone, `Element.CanUpdate` gone (author review). Verify: no code of the engine compares an old node with a new one but through the owner
- [x] 1.3 The twins transpiled again (`EQ_UPDATE_TRANSPILED=1`). Verify: the owner's `canUpdate` counts with `| 0`, not a BigInt, and the twins' pins pass

## 2. Both halves read the count

- [x] 2.1 `KeyedListMatchingTests` in place of `KeyedListPerfTests`, a floor and a ceiling on the count's growth. Verify: with #1505's walk put back it counts 4,000,001 and 4,002,001 and fails both cases
- [x] 2.2 The transpiled half reads `owner.comparisons`. Verify: both cases pass on the transpiled engine, and fail with #1505's walk put back
- [x] 2.3 The served runtime's growth recorded (`EQ_UPDATE_RUNTIME_BUDGET=1`). Verify: the budget's tests pass

## 3. Proof

- [x] 3.1 The ledger entry under `docs/ledger/`, citing #2072
- [x] 3.2 The full local suites
