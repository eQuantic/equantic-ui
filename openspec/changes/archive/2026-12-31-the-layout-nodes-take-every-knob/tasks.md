# Tasks

## 1. The knobs are arguments

- [x] 1.1 The 15 types' knobs are constructor parameters in the factory's order, the properties read-only, and the
  factories set nothing but the key after `new`
- [x] 1.2 `Flexible`, `Spacer`, `Pinned` and `InView` refuse a number they cannot hold in the constructor, naming the
  parameter
- [x] 1.3 The twelve hand-written twins take them positionally, in the C# order, and `Row` and `Column` take one shape

## 2. The tree follows

- [x] 2.1 Every call site in the components, the charts, the spreadsheet, the design systems, the samples, the templates
  and the tests passes these knobs as arguments, and none sets one through an initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the knobs' baseline loses its 24 lines,
  and the twins are regenerated
- [x] 2.3 The transpiled factories hand each knob of the 15 types on
- [x] 2.4 A ledger entry citing #2146, the wiki's Upgrading page in both of its languages, and in all five a subsection
  with the new form on the three pages whose examples set one of these knobs through an initializer

## 3. Proof and archive

- [x] 3.1 The browser specs pass over the dashboard and `HydrationSite`
- [x] 3.2 The regenerated files and the served runtime's delta are applied, and the suites pass
- [x] 3.3 The README's pictures of the samples this change touches are taken with the change and without it on one machine
- [x] 3.4 `./scripts/check-openspec.sh`, then `openspec archive the-layout-nodes-take-every-knob --yes`
