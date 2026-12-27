## 1. The budget

- [x] 1.1 A route is held to its record and every change's delta, and a change writes its own delta and no record that exists. Verify: `DocumentBudgetRuleTests`, and `DocumentBudgetTests` over the dashboard sample
- [x] 1.2 Two branches that each grow every document merge in either order. Verify: `DocumentBudgetRuleTests.TwoChangesThatGrowEveryDocument_MergeInEitherOrder`, with real merges
- [x] 1.3 The served runtime's budget reads and writes its deltas through the same type. Verify: `ServedRuntimeBudgetTests`

## 2. The release's fold

- [x] 2.1 `fold-document-budget.sh` folds the deltas whole or not at all, through the module the runtime's fold uses. Verify: `scripts/check-release-folds.sh`

## 3. Proof and documentation

- [x] 3.1 A wrong recorder, reader and fold each fail a test on a runner
- [x] 3.2 One ledger entry citing #2878
