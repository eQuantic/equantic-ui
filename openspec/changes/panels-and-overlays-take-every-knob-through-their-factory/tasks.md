# Tasks

## 1. The knobs are arguments

- [ ] 1.1 `Anchored`'s twelve knobs and `Overlay`'s five are constructor parameters after the ones each had, the
  properties read-only, and the `Anchored` and `Overlay` factories mirror them
- [ ] 1.2 `Popover.Placement`, `Tooltip.Placement`, `Banner`'s `PrimaryAction`, `SecondaryAction` and `OnDismiss`, and
  `Drawer`'s `Edge` and `Width` are constructor parameters, the properties read-only, and the factories mirror them
- [ ] 1.3 The vocabulary's `Anchored` and `Overlay` take them positionally, in the C# order

## 2. The tree follows

- [ ] 2.1 Every call site in the components, the samples, the templates, the tests and the runtime's specs passes these
  knobs by name, and none sets one through an initializer
- [ ] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  24 knobs leave `factory-knobs.baseline.txt`
- [ ] 2.3 A test holds that each factory hands each knob to its node, on both targets where the node crosses
- [ ] 2.4 A ledger entry citing #2140 and #2141, and the wiki's Upgrading page in both languages

## 3. Proof and archive

- [ ] 3.1 The full local suites, `TestRuntime` and the samples build and pass, the parity fixture and the variant
  matrix unchanged
- [ ] 3.2 `./scripts/check-openspec.sh`, then `openspec archive panels-and-overlays-take-every-knob-through-their-factory --yes`
