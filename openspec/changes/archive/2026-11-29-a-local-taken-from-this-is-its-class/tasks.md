## 1. A local inferred from this (#1995)

- [x] 1.1 Reproduce on the runtime's `tsc`, with the `EmittedSelfWalk` shape
- [x] 1.2 `LocalDeclarationStrategy` types the local as the class, with null where an assigned value may be one

## 2. Proof, documentation and the suites

- [x] 2.1 `ALocalTakenFromThisTests`, failing on main, and the shape read clean by the runtime's `tsc`
- [x] 2.2 A ledger entry under `docs/ledger/`
- [x] 2.3 Every test project of the solution with the Conformance suite in full, each read by its exit code
