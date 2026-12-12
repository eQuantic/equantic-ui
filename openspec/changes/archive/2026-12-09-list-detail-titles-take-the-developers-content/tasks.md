## 1. The component

- [x] 1.1 `ListDetail.Title` and `ListDetail.ListTitle` become `Func<VisualNode>?`; `Pane` takes the builder and calls
      it once per shape, handing the tree to `AppBar` as its title
- [x] 1.2 The doc comments say why they are builders (#366's reason); the constructor takes `listTitle` and
      `title` after `detail`, and the factory in `UI` mirrors it
- [x] 1.3 `PublicAPI.Unshipped` of Components declares the change (`*REMOVED*` the string properties)
- [x] 1.4 The `equantic-native` template's list-detail shell writes its titles as builders

## 2. Proof

- [x] 2.1 `ListDetailTests` on the web and on Photon move to builders, and `NoNodeIsReachableByTwoPaths` stays unchanged
- [x] 2.2 A title of the app's own (a glyph and a text) is drawn as the bar's title on both targets
- [x] 2.3 A stateful title probe is built once per shape on the web and once on Photon, and the test fails on a
      version that builds the title once and hands the instance to both shapes
- [x] 2.4 `() => "Inbox"` crosses to `VisualNode.fromString` in the transpiled module of a page that sets it

## 3. Pins and documentation

- [x] 3.1 The twins are regenerated (`EQ_UPDATE_TRANSPILED=1`), never hand-edited
- [x] 3.2 The lists-and-tables catalog baseline is regenerated, and only `ListDetail.ListTitle` and `ListDetail.Title`
      leave it
- [x] 3.3 The ledger entry, as a file under `docs/ledger/`
- [x] 3.4 The wiki's Components page in five languages, and the Upgrading migration under "To 0.2.0-preview.81" in
      English and Portuguese
- [x] 3.5 `openspec archive` before the merge
