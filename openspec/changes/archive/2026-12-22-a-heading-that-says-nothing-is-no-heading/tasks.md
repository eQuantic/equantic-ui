## 1. The host is a heading only when a part says something (#2060)

- [x] 1.1 `MergedReading.Merge` answers the ids that name the host, and `LowerMergeSemantics` writes the tag, the role and
  the level from them
- [x] 1.2 `mergeReading` and `lowerMergeSemantics`, the browser's twins, the same way
- [x] 1.3 The two shapes read alike on Photon and the web, in `MergeAsHeadingSemanticsTests`, `SemanticsParityTests` and
  `navigation-content.spec.ts`, and written alike by the two producers in the parity fixture

## 2. Proof, documentation and the suites

- [x] 2.1 The new tests fail with the fix taken out, on the server's side and on the browser's
- [x] 2.2 A ledger entry under `docs/ledger/`
- [x] 2.3 The solution builds and the runtime's tests pass, read by their exit codes. The full suites are CI's
