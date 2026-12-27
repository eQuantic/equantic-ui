# Tasks

## 1. The knobs are arguments

- [x] 1.1 `NavigationRail`'s one, `CultureSwitcher`'s three and `StatusBar`'s one are constructor parameters after the
  ones each had, the properties read-only, and the factories mirror them
- [x] 1.2 `WebFrame`'s six are constructor parameters, the properties read-only, and the factory mirrors them, its tail
  gone
- [x] 1.3 The vocabulary's `WebFrame` takes them positionally, in the C# order

## 2. The tree follows

- [x] 2.1 Every call site in the samples and the tests passes these knobs by name, and none sets one through an
  initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  seven knobs leave `factory-knobs.baseline.txt`
- [x] 2.3 A test holds that each factory hands each knob to its node, in .NET and through the transpiled factories
- [x] 2.4 A ledger entry citing #2148, and the wiki's Upgrading page in both languages

## 3. Proof and archive

- [x] 3.1 `TestRuntime` and the samples build and pass, the parity fixture and the variant matrix unchanged. The full
  suites are CI's, on Linux and Windows
- [x] 3.2 `./scripts/check-openspec.sh`, then `openspec archive app-chrome-takes-every-knob-through-its-factory --yes`
