# Tasks

## 1. The runtime

- [x] 1.1 `shared/lowering/server-data.ts`: the element that took an entry keeps it, a changed argument is the parent's, and a returning component takes its own back. Verify: `server-data.spec.ts` passes, and every case but the section that closes and opens again fails with the place alone deciding
- [x] 1.2 `core/component.ts` answers what the document carries and lands it, and `walk.ts` asks the module for a tree the page keeps. Verify: `server-state.spec.ts` and `element-tree.spec.ts` pass unchanged

## 2. Proof

- [ ] 2.1 A page served and hydrated in a browser, its keyed list reversed, shortened and extended. Verify: it fails on main
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2677
- [x] 2.3 The wiki's Server Integration page, in its five languages, on the branch of the same name
