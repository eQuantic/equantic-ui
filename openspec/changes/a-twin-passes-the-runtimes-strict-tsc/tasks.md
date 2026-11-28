## 1. A function that reaches itself (#1991)

- [x] 1.1 `Recursion`, the calls of each function read once a compilation, with the files read noted (#1281)
- [x] 1.2 `MethodLowering.Returns`, one rule for every method's return, and the local function's declared return

## 2. A parameter nobody reads (#1992)

- [x] 2.1 `UnreadParameters`, one rule for a method, a component's method, a local function, a lambda and an anonymous
  method, and an anonymous method's parameters typed

## 3. Proof, documentation and the suites

- [x] 3.1 `ATwinPassesTheStrictTscTests` and `AFunctionTheStrictTscReadsConformanceTests`, failing on main
- [x] 3.2 The `EmittedWalk` shape, read clean by the runtime's `tsc`, and the transpiled components regenerated and read
- [x] 3.3 A ledger entry under `docs/ledger/`
- [ ] 3.4 Every test project of the solution with the Conformance suite in full, each read by its exit code
