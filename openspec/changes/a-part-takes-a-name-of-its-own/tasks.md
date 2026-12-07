## 1. The node

- [x] 1.1 `Semantics` in the vocabulary, with its `Label`, its visitor method and its child slot, and `UI.Semantics(child, label)`
- [x] 1.2 The web realizer and the browser's twin lower it to a semantics host with `role="img"` and its label, and to a host with no role when it has none
- [x] 1.3 Photon announces an image stop at the part's bounds and walks no further; the paint, the layout and the email walks pass through it
- [x] 1.4 A part named by its author over hidden content is one part of a merge on the web, in the realizer and in the twin

## 2. The proof

- [x] 2.1 Tests on both targets: the named part, what it draws not heard, an empty label, and the part inside a merge
- [x] 2.2 The parity fixture holds both producers to the same markup for the named part, the unnamed one and the merged one
- [x] 2.3 Prove the tests fail with the label dropped on the web, with it dropped on Photon, and with the merge's rule turned back
- [x] 2.4 The vocabulary's enumerating tests, the twins, the `NodeKind` union, the types fixture and the served runtime's budget

## 3. The docs

- [x] 3.1 The Flutter parity row, and the bug the out-of-scope gap is filed as (#2096)
- [x] 3.2 A ledger entry citing #1935, and the wiki's Components page in every language, its snippet compiled by `WikiClaimsCompile`
- [ ] 3.3 The full local suites, then validate with `openspec validate --all --strict` and archive the change into `openspec/specs/screen-reader-parity`
