# Tasks

## 1. The knobs are arguments

- [x] 1.1 `ListItem`'s six knobs, `ListView`'s size and overscan, `ListDetail`'s three and `TreeView`'s seventeen are
  constructor parameters after the ones each had, the properties read-only, and the factories mirror them, their tails
  gone
- [x] 1.2 `TableViewCell`'s six and `Navigable`'s five are constructor parameters, the properties read-only, and the
  factories mirror them
- [x] 1.3 The vocabulary's `Navigable` and `TableViewCell` take them positionally, in the C# order

## 2. The tree follows

- [x] 2.1 Every call site in the components, the samples, the templates and the tests passes these knobs by name, and
  none sets one through an initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  13 knobs leave `factory-knobs.baseline.txt`
- [x] 2.3 A test holds that each factory hands each knob to its node, on both targets, and that a kept tree takes the
  knobs of its next config
- [x] 2.4 A ledger entry citing #2145, the wiki's Upgrading page in both languages, and the pages whose examples wrote
  an initializer in all five

## 3. Proof and archive

- [ ] 3.1 The solution and its samples build, `TestRuntime` passes, the slice's tests pass and fail over the library
  with knobs dropped or crossed, and the parity fixture and the variant matrix are unchanged. The full suites are CI's
- [x] 3.2 `./scripts/check-openspec.sh`, then `openspec archive lists-and-trees-take-every-knob-through-their-factory --yes`
