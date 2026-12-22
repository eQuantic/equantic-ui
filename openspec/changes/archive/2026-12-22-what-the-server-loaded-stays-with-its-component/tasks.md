# Tasks

## 1. The runtime

- [x] 1.1 `shared/lowering/server-data.ts`: the element that took an entry keeps it, a component handed what another was loaded with takes that one's, and a changed argument is the parent's. Verify: `server-data.spec.ts` passes, and its cases of a list that changes fail with the place alone deciding
- [x] 1.2 `core/component.ts` answers what the document carries and lands it, and `walk.ts` asks the module for a tree the page keeps. Verify: `server-state.spec.ts` and `element-tree.spec.ts` pass unchanged
- [x] 1.3 `HandedMembers.cs` and `ConstructionReads.cs`: eqc writes which members a parent hands a component that loads (`$handed`). Verify: `HydrationMapManifestTests` passes
- [x] 1.4 A navigation hands an entry to the component it was loaded for: the one its name last answered for, what it was handed then where its parent changed an argument since, and the place where the server drew it. Verify: `server-data.spec.ts` fails with any one of the rules taken out
- [x] 1.5 `ServerWrites.cs`: eqc names which of the handed members the server's code writes (`$loads`), and `server-data.ts` matches an entry by the others first. Verify: `HydrationMapManifestTests` passes, and the navigation cases of `server-data.spec.ts` over a price the page could set fail without it

## 2. Proof

- [x] 2.1 `tests/e2e/tests/server-data.spec.ts`, the dashboard's page in a browser: a list whose rows load on the server, with a key and without one, its first row removed, reversed, extended and marked, served and reached by a link. Verify: it fails on main
- [x] 2.2 The ledger entry under `docs/ledger/`, citing #2677
- [x] 2.3 The wiki's Server Integration page, in its five languages, on the branch of the same name
