## 1. The protocol

- [ ] 1.1 `SliverConstraints`, `SliverGeometry` and the abstract `Sliver` in `eQuantic.UI.Components`, transpiled, with factories where they are nodes' companions
- [ ] 1.2 `CustomScrollView(slivers)`: the protocol run in its build from the `ScrollView`'s offset and viewport, spacers for what is not built, a build only when a built range moves

## 2. The list

- [ ] 2.1 `SliverList(count, itemBuilder)` of a fixed `itemExtent` or an `itemExtentBuilder`, its first visible item found by arithmetic or by a search over the prefix sums
- [ ] 2.2 `ListView` rebuilt as a `CustomScrollView` of one `SliverList`, its pinned tests unchanged

## 3. Proof

- [ ] 3.1 A `SliverList` of an extent builder windows the right items on the web and on Photon, failing with the most plausible wrong window
- [ ] 3.2 Two lists in one `CustomScrollView`: the second builds its window once the first has scrolled past, on both targets
- [ ] 3.3 The transpiled pins and the parity fixture regenerated; the full local suites and the runtime's `TestRuntime`

## 4. Documentation

- [ ] 4.1 `docs/FLUTTER-PARITY.md`: the `RenderSliver` row to SAME with its difference, rows for `CustomScrollView` and `SliverList`, and `FlutterParityPinTests` following
- [ ] 4.2 The wiki's Components page in every language it is written in, on the wiki branch named like this one; a ledger entry citing #2065
- [ ] 4.3 Archive with `openspec archive a-sliver-protocol-runs-a-scroll-view --yes` before the merge
