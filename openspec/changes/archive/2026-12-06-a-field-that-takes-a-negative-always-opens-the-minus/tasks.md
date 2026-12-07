## 1. The keyboard follows what the field takes

- [x] 1.1 `NumberInput` and `MoneyInput` build their entry as `Number` and `Decimal` when `Min is >= 0`, and as `SignedNumber` and `SignedDecimal` otherwise; their transpiled twins carry the same rule
- [x] 1.2 Check: `AmountInputsTests.TheKeyboardFollowsWhatTheFieldTakes_OnlyAMinimumOfZeroOrMoreKeepsThePad` and `WithNoMinimum_ANegativeValueIsHandedOn_AndItsKeyboardHasTheMinus`, the amount fixture (whose no-minimum scripts now record the text keyboard in every culture, replayed in the browser) and `PhoneKeyboardTests.AMinimumBelowZero_TellsTheShellASignedKind_AndTheMinusReachesTheApp` (an outflow with only a negative maximum is now signed) each fail on 0.2.0-preview.78's rule

## 2. No value field is autocorrected on the web

- [x] 2.1 `WriteKind` and `writeKind` write `autocorrect="off"` for every kind but `Text`
- [x] 2.2 Check: `TextEntryKindRealizerTests` and `text-input.spec.ts` assert it for every kind and refuse it on a text entry, and fail without 2.1
- [x] 2.3 Check: in Safari on an iPhone 17 simulator (iOS 27.0) a `MoneyInput` with no `min` opens the text keyboard with no word suggestions over it, where 0.2.0-preview.78 showed them, and `-12,5` typed on its keys is handed on as -1250

## 3. Documentation

- [x] 3.1 The wiki's Components page in its five languages says the inputs' rule, and `docs/FLUTTER-PARITY.md`'s keyboard row with it
- [x] 3.2 A ledger entry under `docs/ledger/`, citing #2115, with the migration line for a field with no `min`
