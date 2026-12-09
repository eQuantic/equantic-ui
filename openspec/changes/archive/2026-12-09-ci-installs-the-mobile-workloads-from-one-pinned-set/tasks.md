# Tasks

## 1. Measured

- [x] 1.1 Read the samples job of main 008f05e4c green on 2026-12-07 and red on 2026-12-09. Verify: the installed set moved from 10.0.404 to 10.0.405.1 and the SDK from 10.0.404 to 10.0.405, and the red one fails the simulator codesign
- [x] 1.2 Build a plain console project under a global.json that names `workloadVersion` 10.0.404 on a machine without that set. Verify: MSB4242, the workload resolver saying the version was not found

## 2. The pin

- [x] 2.1 `EQ_WORKLOAD_SET` at the top of `ci.yml`, and the three installs take `--version "$EQ_WORKLOAD_SET"`. Verify: the workflow parses, and a run dispatched on the branch installs set 10.0.404 and its samples job passes

## 3. Documentation

- [x] 3.1 One ledger entry under `docs/ledger/` citing #2151
- [x] 3.2 A Bug under #2069 for the newer set's simulator codesign (#2152)
