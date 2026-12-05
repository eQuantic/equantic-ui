## 1. The vocabulary says a number takes a sign

- [x] 1.1 `TextEntryKind.SignedNumber = 6` and `SignedDecimal = 7`, documented for what the field takes and what each target opens; declared in `PublicAPI.Unshipped.txt`, recorded in the enum ABI baseline, and written into the runtime's generated unions
- [x] 1.2 Check: `FlutterParityPinTests` holds the parity row's claim that both members exist

## 2. The web asks for a keyboard with the minus

- [x] 2.1 `WriteKind` and its twin `ENTRY_KINDS` lower both signed kinds to `type="text"` with `inputmode="text"`, `spellcheck="false"` and `autocapitalize="none"`; an obscured one keeps `inputmode="text"`
- [x] 2.2 Check: `TextEntryKindRealizerTests` and `text-input.spec.ts` lower both kinds on the server and in the browser, and `EveryKindButText_SaysItsKeyboard` derives the kinds from the enum; with the server's arm removed five cases fail, and with the twin's entries set to none the browser's two fail

## 3. The inputs ask for it below zero

- [x] 3.1 `NumberInput` and `MoneyInput` build their entry as `SignedNumber` and `SignedDecimal` when `Min is < 0`, and their transpiled twins carry the same rule
- [x] 3.2 Check: `AmountInputsTests.AMinimumBelowZero_TakesASign_AndZeroOrNoneKeepsThePad` and the amount fixture, which records the keyboard of every step and replays two signed scripts in every culture in the browser (`-0,5` handed on as -50, `-5` as -5); each fails on main's rule and on `Min <= 0`, and 22 browser cases fail with main's twins

## 4. The phone shells open it

- [x] 4.1 iOS opens `NumbersAndPunctuation` for both signed kinds; Android describes `ClassNumber | NumberFlagSigned`, with `NumberFlagDecimal` for the decimal, and a hidden number keeps its flags
- [x] 4.2 Check: `PhoneKeyboardTests.AMinimumBelowZero_TellsTheShellASignedKind_AndTheMinusReachesTheApp` walks a price, an adjustment, a temperature and a count of days, sees the session start the keyboard over between each, and types `-0,5` and `-5` through the editing value; it fails on main's rule and on `Min <= 0`
- [ ] 4.3 Check: on an iPhone 17 simulator with iOS 27.0, the Wallet's PIX screen with a `MoneyInput` whose `min` is -100000 and a `NumberInput` whose `min` is -10 opens the numbers and punctuation keyboard, and `-0,5` and `-5` typed on its keys are handed on as -50 and -5; On the Android 16 emulator the Wallet built with the change stayed on its first frames under the host's load (the Reference backend, no Vulkan) and never took the tap, so the Photon half on Android is not yet seen on a device: the Wallet of 0.2.0-preview.42 stalls the same way there, with no Vulkan, and `-gpu host` never reached adb. The change is archived with this check open, by the maintainer's decision, and it is proved on the next emulator with a working GPU. For the web, the dashboard's form with the same two fields: Safari on the iOS simulator opens the text keyboard, whose numbers page has the minus, and Chrome on the Android emulator opens Gboard's, and both take `-0,5` and `-5` typed on the keys, while the unsigned budget field beside them keeps the decimal pad with no minus

## 5. Documentation

- [x] 5.1 The wiki's Components page, in its five languages, documents the two kinds, their keyboards and the inputs' rule; `docs/FLUTTER-PARITY.md`'s keyboard row says how `numberWithOptions(signed: true)` maps
- [x] 5.2 A ledger entry under `docs/ledger/`, citing #2077
