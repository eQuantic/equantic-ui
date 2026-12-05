## 1. A row, a section and an action take nodes

- [ ] 1.1 `ListItem`'s `title` and `subtitle` are nodes, drawn in boxes that state the row's title and subtitle look; the row's `Pressable` states no `Label`
- [ ] 1.2 `AccordionItem`'s `Title` is a node, drawn in a box that states the header's look
- [ ] 1.3 `SwipeableRow`'s `actionLabel` is `actionTitle`, a node, drawn in a box that states the action's look; the action's `Pressable` states no `Label`
- [ ] 1.4 Prove both ways, on Photon and on the web: a string draws the pinned output unchanged (the variant matrix's Photon boxes and semantics, the parity fixture), a node of the developer's own is drawn, and a component's words name the row, the header and the action; each fails with the component's old `Text` or `Label` put back

## 2. ListDetail, after #1611

- [ ] 2.1 Once #1611 is on `main` and merged here, `ListDetail`'s `Title` and `ListTitle` are nodes handed to each pane's `AppBar`
- [ ] 2.2 Prove a pane's title that is a node is drawn as the bar's title, on both targets

## 3. The tree follows

- [ ] 3.1 Every call site in the components, the samples, the templates, the tests, the runtime's specs and the wiki's snippets
- [ ] 3.2 The content entries leave `lists-and-tables.baseline.txt`, which keeps only the entries kept with a reason
- [ ] 3.3 The change's PublicAPI file (the positional `AccordionItem` with its constructor and `Deconstruct`), the transpiled twins, the parity fixture and the variant matrix regenerated, and the served runtime's budget
- [ ] 3.4 A ledger entry citing #1615, and the wiki's pages in every language they are written in, with the Upgrading page's migration lines
- [ ] 3.5 The full local suites, `TestRuntime` and the samples, then validate and archive
