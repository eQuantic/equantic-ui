# Tasks

## 1. One number being typed

- [x] 1.1 `NumberEntry` holds what is typed and the rules that judge it, and `MoneyInput` and `NumberInput` use it. Verify: `AmountInputsTests`, `AmountInputsFixtureTests`, `InputStyleAdoptConfigTests` and `amount-inputs.spec.ts` pass unchanged
- [x] 1.2 The twins of both components and the new one are regenerated. Verify: `EQ_UPDATE_TRANSPILED=1` moves only the three twins, their maps and the barrel, and `component-parity.spec.ts` passes with its fixture unregenerated
- [x] 1.3 The repetition baseline records the pair at 17 windows and the picker pair with its reason. Verify: `NoRepeatedCodeTests` passes, and no other pair moves
- [x] 1.4 The served runtime's delta is recorded. Verify: `EQ_UPDATE_RUNTIME_BUDGET=1` writes it and `ServedRuntimeBudgetTests` passes

## 2. The proof against the real thing

- [x] 2.1 Both fields behave as before on both sides. Verify: the conformance suite with `EQ_REQUIRE_JS=1`, the Web, Compiler and native suites, and `TestRuntime` pass

## 3. Documentation

- [x] 3.1 One ledger entry under `docs/ledger/` citing #2198
