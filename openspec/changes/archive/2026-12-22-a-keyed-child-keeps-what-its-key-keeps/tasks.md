# Tasks

## 1. The reconciler (#2565)

- [x] 1.1 The keyed diff maps a matched key to the element at its index after the patch. Verify: four cases of `reconciler.spec.ts` fail on the reconciler of before #2994, which reached `main` first with the same fix, and with a move pass that only skips a detached element
- [x] 1.2 Siblings that repeat a key are matched one to one, in order where the head and the tail left them. Verify: five cases of `reconciler.spec.ts` fail on a map of each key to its last new child, and three of them on one that matches a repeated key once

## 2. The children a container wraps (#2566)

- [x] 2.1 A grid's row, a stack's cell and a custom layout's wrapper carry their child's key on both producers. Verify: four cases of `keyed-wrapped-children.spec.ts` fail on main's lowerings, and the parity cases `navigable-keyed-rows`, `stack-keyed-layers` and `custom-layout-keyed-children` fail with either producer alone changed
- [x] 2.2 That key is the child's own, never one read from what it lowered to. Verify: the row that keyed its own root anew loses its elements with the key read from the lowered child, and the first two parity cases fail with either producer reading it there

- [x] 2.3 A row that is a component keeps what its composite wrote below its root (#2691). Verify: four cases of `keyed-wrapped-children.spec.ts` fail on main's walk, one of them with the header's cells left out and one with the row's root alone marked, and two cases of `subtree-relowering.spec.ts` fail with every node marked
- [x] 2.4 The walk stops at a composite inside a cell, on both producers (#2706). Verify: a case of `grid-semantics.spec.ts` and one of `GridSemanticsTests` fail with the walk going through, and both cases of `TheMenuKey_AsksTheGridsActiveCell_PastTheCellsOfAGridInsideOne` with Photon's
- [x] 2.5 A component that was a cell and draws none is lowered with its composite (#2707). Verify: a case of `subtree-relowering.spec.ts` fails without the rule, and the one of a component that stays a cell fails with every id refused

## 3. Proof

- [x] 3.1 The served runtime's delta, measured against the commit the branch leaves main at
- [x] 3.2 The runtime's whole suite and the .NET suites
- [x] 3.3 A page in a browser whose keyed grid rows rotate, on the bundle the build wrote. Verify: the focused cell is the same element after the rotation
- [x] 3.4 The ledger entry under `docs/ledger/`, citing #2565, #2566, #2691, #2706 and #2707
