# Tasks

## 1. The web

- [x] 1.1 Both lowerings write `safe center` and `safe flex-end`. Verify: `ALinesMainAxis_NeverPushesItsStartOutOfReach` and its twin in `lowering.spec.ts` name the four values, for a row and a column
- [x] 1.2 The pins the declaration moves are rewritten and read. Verify: no other declaration of a cell moved

## 2. The contract

- [x] 2.1 `MainAlign` says where the children stand, and where they start when they overflow. Verify: read
- [x] 2.2 Photon is held to it. Verify: `AnOverflowingLineStartsAtItsStartTests`, on both axes, wrapping or not, and in a scroller

## 3. Proof

- [x] 3.1 `overflowing-line.spec.ts` measures a line of the dashboard in a browser, served and hydrated. Verify: it fails with main's lowering
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2596, and the wiki's Upgrading entry
