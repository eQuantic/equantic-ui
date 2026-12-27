## 1. A delta holds its own change's bytes

- [x] 1.1 The recorder measures the commit the change starts from. Verify: `DocumentBudgetRuleTests.WhatMainMovedWithNoDelta_IsInNoChangesOwn`, a recording over the commit itself, which writes nothing, and one over a shell grown by 2,000 bytes

## 2. An added page stands across a release

- [x] 2.1 Its record is its whole size and names the deltas it holds. Verify: `DocumentBudgetRuleTests.APageAddedOrRemoved_FailsWithoutItsRecord` and `APageOfAnOpenChange_StandsAcrossARelease`, and `APageRecordedBefore_IsWrittenAgain` for a record the recorder of before wrote
- [x] 2.2 The fold leaves those out and drops their names. Verify: `scripts/check-release-folds.sh`

## 3. Proof and documentation

- [x] 3.1 A wrong recorder, record and fold each fail a test or the check on a runner
- [x] 3.2 One ledger entry citing #2878
