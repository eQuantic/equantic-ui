# Tasks

## 1. The reconciler (#2565)

- [ ] 1.1 The keyed diff maps a matched key to the element at its index after the patch. Verify: four cases of `reconciler.spec.ts` fail on main's reconciler, and with a move pass that only skips a detached element

## 2. The children a container wraps (#2566)

- [ ] 2.1 A grid's row, a stack's cell and a custom layout's wrapper carry their child's key on both producers. Verify: four cases of `keyed-wrapped-children.spec.ts` fail on main's lowerings, and the parity cases `navigable-keyed-rows`, `stack-keyed-layers` and `custom-layout-keyed-children` fail with either producer alone changed

## 3. Proof

- [ ] 3.1 The runtime's whole suite and the .NET suites
- [ ] 3.2 A page in a browser whose keyed grid rows rotate, on the bundle the build wrote. Verify: the focused cell is the same element after the rotation
- [ ] 3.3 The ledger entry under `docs/ledger/`, citing #2565 and #2566
