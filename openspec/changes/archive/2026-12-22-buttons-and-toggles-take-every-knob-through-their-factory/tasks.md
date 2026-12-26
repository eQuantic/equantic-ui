# Tasks

## 1. The knobs are arguments

- [x] 1.1 `Pressable`'s eight knobs and `Link`'s four are constructor parameters after the ones each had, the properties
  read-only, and the factories mirror them, their tails gone
- [x] 1.2 `Button`'s three, `IconButton`'s two, `Checkbox`'s four, `Chip.Variant` and `SegmentedControl`'s three are
  constructor parameters, the properties read-only, and the factories mirror them
- [x] 1.3 The vocabulary's `Pressable` and `Link` take them positionally, in the C# order

## 2. The tree follows

- [x] 2.1 Every call site in the components, the charts, the realizers, the samples, the templates, the benchmark app
  and the tests passes these knobs by name, and none sets one through an initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  13 knobs leave `factory-knobs.baseline.txt`
- [x] 2.3 A test holds that each factory hands each knob to its node, on both targets where the node crosses
- [x] 2.4 A ledger entry citing #2143, and the wiki's Upgrading page in both languages and its guide pages in the five

## 3. Proof and archive

- [x] 3.1 `TestRuntime` and the samples build and pass, the parity fixture and the variant matrix unchanged. The full
  suites are CI's, on Linux and Windows, before the pull request leaves draft
- [x] 3.2 `./scripts/check-openspec.sh`, then `openspec archive buttons-and-toggles-take-every-knob-through-their-factory --yes`
