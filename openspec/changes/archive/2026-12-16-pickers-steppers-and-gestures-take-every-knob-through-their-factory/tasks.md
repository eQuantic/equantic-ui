# Tasks

## 1. The knobs are arguments

- [x] 1.1 `Draggable`'s seven knobs and `Adjustable`'s five are constructor parameters after the ones each had, the
  properties read-only, and the factories mirror them, the `Adjustable` factory's tail gone
- [x] 1.2 `Stepper`'s seven, `Calendar.Label` and the `Disabled` of `DatePicker`, `DateTimePicker`, `TimePicker` and
  `Select` are constructor parameters, the properties read-only, and the factories mirror them
- [x] 1.3 The vocabulary's `Draggable` and `Adjustable` take them positionally, in the C# order

## 2. The tree follows

- [x] 2.1 Every call site in the components, the samples and the tests passes these knobs by name, and none sets one
  through an initializer
- [x] 2.2 The public API files declare the new signatures and retire the old ones, the twins are regenerated, and the
  20 knobs leave `factory-knobs.baseline.txt`
- [x] 2.3 A test holds that each factory hands each knob to its node, on both targets where the node crosses
- [x] 2.4 A ledger entry citing #2144 and #2149, and the wiki's Upgrading page in both languages

## 3. Proof and archive

- [x] 3.1 The full local suites, `TestRuntime` and the samples build and pass, the parity fixture and the variant
  matrix unchanged
- [x] 3.2 `./scripts/check-openspec.sh`, then `openspec archive pickers-steppers-and-gestures-take-every-knob-through-their-factory --yes`
