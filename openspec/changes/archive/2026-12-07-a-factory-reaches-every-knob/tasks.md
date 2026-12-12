# Tasks

## 1. The shortcut

- [x] 1.1 `focusScoped` and `enabled` are `Shortcut` constructor parameters, the properties read-only
- [x] 1.2 The `Shortcut` factory mirrors them
- [x] 1.3 The components and tests that set either pass them as arguments; the vocabulary twin and the transpiled
  twins follow

## 2. The rule

- [x] 2.1 `EveryInitOnlyKnob_IsReachedByItsFactory` fails on an init knob of a factory's type no factory parameter
  carries
- [x] 2.2 The knobs measured when it arrived are a baseline with a reason a line, which only the regenerator's removals
  change; the drain is #2122

## 3. Proof

- [x] 3.1 On main, the rule fails naming `Shortcut.FocusScoped` and `Shortcut.Enabled`
- [x] 3.2 A new init knob no factory reaches fails, and the regenerator does not add it
- [x] 3.3 A baseline knob a factory reaches is stale until the regenerator removes its line

## 4. Documentation

- [x] 4.1 The wiki's Components page in every language, and Upgrading
- [x] 4.2 One entry under `docs/ledger/`
