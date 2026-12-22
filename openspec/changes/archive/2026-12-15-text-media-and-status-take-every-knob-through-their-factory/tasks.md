# Tasks

## 1. The knobs are arguments

- [x] 1.1 `Text`'s five knobs and `Image`'s four are constructor parameters after the ones each had, the properties
  read-only, and the `Text` and `Image` factories mirror them; an image checks its focal point and zoom where it is
  built, naming the argument it refuses
- [x] 1.2 `Avatar`'s two, `Badge`'s three, `EmptyState`'s two, `Markdown.Style` and `PageIndicator.Variant` are
  constructor parameters, the properties read-only, and the factories mirror them
- [x] 1.3 The vocabulary's `Text` and `Image` take them positionally, in the C# order

## 2. The tree follows

- [x] 2.1 Every call site in the components, the samples, the tests, the transpiler's fixtures and the runtime's specs
  passes these knobs by name, and none sets one through an initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  18 knobs leave `factory-knobs.baseline.txt`
- [x] 2.3 A test holds that each factory hands each knob to its node, on both targets where the node crosses
- [x] 2.4 A ledger entry citing #2147, the wiki's Image and Components pages in every language and its Upgrading page
  in both

## 3. Proof and archive

- [x] 3.1 The full local suites, `TestRuntime` and the samples build and pass, the parity fixture and the variant
  matrix unchanged
- [x] 3.2 `./scripts/check-openspec.sh`, then `openspec archive text-media-and-status-take-every-knob-through-their-factory --yes`
