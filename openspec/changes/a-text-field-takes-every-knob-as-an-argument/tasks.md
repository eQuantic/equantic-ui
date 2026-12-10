# Tasks

## 1. The types

- [ ] 1.1 Every knob of `TextEntry` is a constructor parameter, its properties read-only, and the factory mirrors the
  constructor with no tail
- [ ] 1.2 `TextInput` takes `disabled`, `autofocus`, `obscure` and `onFocusChanged`, and `NumberInput` and
  `MoneyInput` take `disabled`, as constructor parameters their factories mirror
- [ ] 1.3 The vocabulary's `TextEntry` twin takes the knobs as parameters before its config

## 2. The call sites

- [ ] 2.1 Every C# site that set one of these knobs through an initializer passes it as an argument: components,
  samples and tests
- [ ] 2.2 The runtime's own call sites and specs follow, and the twins are regenerated

## 3. Proof

- [ ] 3.1 On the branch's base, the knob rule lists the sixteen knobs; on this change, the regenerator removes them
- [ ] 3.2 A test per type holds that the factory hands the node every knob it is given, on both sides
- [ ] 3.3 The suites pass, and the served runtime records its delta

## 4. Documentation

- [ ] 4.1 The wiki's pages that show a text field, in every language, and Upgrading
- [ ] 4.2 One entry under `docs/ledger/`
