# Tasks

## 1. The surfaces register themselves

- [x] 1.1 `shared/surfaces.ts`: the registry, its order, and what settles and releases them
- [x] 1.2 The six surfaces register from their own modules, and `settle-after-write.ts` and `dom/renderer.ts` name none
- [x] 1.3 `CanvasPointer` and the two layout delegate bases are exported by the module of their node
- [x] 1.4 The spec: each owner brings its surface, the core brings none, the order, the release, the refusal

## 2. The core is held to it

- [x] 2.1 `ServedRuntimeCoreTests.TheCoreHoldsNoSurface`, over the set's metafile
- [ ] 2.2 It fails when `dom/renderer.ts` imports the table's viewport again
- [ ] 2.3 The served runtime's delta, measured and recorded
- [ ] 2.4 In a browser: a page with a table scrolls it, a page with none requests no table module, and `tests/e2e`'s
  `table-cells.spec.ts` passes

## 3. What it says outside the code

- [ ] 3.1 `docs/SERVED-RUNTIME-GROWTH.md`, the ledger, and the wiki where it says what a page downloads
- [ ] 3.2 equantic.tech searched for what the change alters
