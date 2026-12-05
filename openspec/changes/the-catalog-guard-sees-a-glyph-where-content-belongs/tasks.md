## 1. The guard

- [x] 1.1 The census measures a `glyph` kind beside `text`, by one walk over the shapes a member can take (nullable, sequence, map's values, delegate's answer), each kind with its leaf; an item type that carries only a glyph is owned
- [x] 1.2 The census's own test names a glyph in each shape, in an item that carries text and in one that carries none, and names no node, no node builder and no get-only glyph; the regenerator's test keeps a glyph entry still measured and drops one that is gone
- [x] 1.3 The failure messages name the glyph, and the README beside the baselines documents the kind

## 2. The baselines

- [x] 2.1 Fourteen `glyph` entries in six families' files, each with its reason: #2091 for seven, created for them under #1545, #1611 for three, #1613 for one, and `kept:` for three
- [ ] 2.2 Prove the guard on the real catalog: it fails naming each of the fourteen with no entry, and fails on a glyph member added to a component and on one added to an item, then passes

## 3. The docs

- [ ] 3.1 A ledger entry citing #2001, as a file of its own under `docs/ledger/`
- [ ] 3.2 The full local suites, then validate with `openspec validate --all --strict` and archive the change into `openspec/specs/catalog-customization`
