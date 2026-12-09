## Why

Closes #2077, a sub-issue of #190 (Flutter parity: the gaps that are work).

A number or decimal field cannot say it takes a sign, so an iPhone offers no minus and a negative value cannot be
typed there. `TextEntryKind` has `Number` and `Decimal`, and each target opens a keyboard with no minus for both: the
web writes `inputmode="numeric"` and `inputmode="decimal"`, which open the iPhone's number pad and decimal pad; iOS
opens `UIKeyboardType.NumberPad` and `DecimalPad`; Android describes `ClassNumber` without `NumberFlagSigned`.
`NumberInput` takes a negative `min` and `MoneyInput` a negative `min`, and neither field can be typed below zero on
an iPhone. Found in francinebolos-web: a variable-rate loan's review takes the month's Euribor, below zero between
2015 and 2022, and an adjustment in the finance and stock screens is an amount below zero.

## What Changes

- **Two kinds, `TextEntryKind.SignedNumber` and `SignedDecimal`**, appended to the enum (6 and 7), named for what the
  field takes: a whole number, or one with a fraction, that may be below zero. Flutter's
  `TextInputType.numberWithOptions(signed: true)`, without its invalid combinations (a signed e-mail). A developer
  writes `TextInput(rate, …, kind: TextEntryKind.SignedDecimal)`.
- **`NumberInput` and `MoneyInput` take the signed kind by themselves** when their `min` is below zero. A `min` of
  zero and no `min` keep the pads they open today.
- **Each target gives the minus.** iOS opens `UIKeyboardType.NumbersAndPunctuation`, as Flutter's iOS embedder does,
  since neither number pad has one. Android adds `NumberFlagSigned` (and `NumberFlagDecimal` for the decimal), and a
  hidden number keeps its flags. The web has no `inputmode` whose iPhone pad holds a minus, so a signed field asks
  for the text keyboard, `inputmode="text"`, whose numbers page has the minus and both separators on iOS and Android;
  it stays `type="text"` and says `spellcheck="false"` and `autocapitalize="none"`, as every kind but prose does.
- **An unsigned `Number` or `Decimal` field opens exactly the keyboard it opens today.**

Parts reached: the vocabulary (`TextEntryKind`), the components (`NumberInput`, `MoneyInput`, and their transpiled
twins in the runtime), the web realizer and its runtime twin (`WriteKind`, `ENTRY_KINDS`), and the iOS and Android
shells (`PhotonKeyboard`, `PhotonInputConnection`). The contract surface gains the two enum members; nothing is
removed and nothing breaks. The developer surface does not move.

## Principles

- 5, the vocabulary speaks no target's language: the kinds say what the field takes, a number with a sign, and each
  target derives its keyboard; no member names a pad or a keyboard.
- 6, ask how Flutter solves it: the signed option and iOS's numbers and punctuation keyboard are Flutter's, and the
  enum keeps out the combinations Flutter's options allow and no field means.
- 2, think as an SDK: `NumberInput` and `MoneyInput` already know their minimum, so they ask for the sign themselves
  rather than making the app repeat it.
- 13, enums are append-only: the two members take the next values, and `EnumValueAbiTests` records them.
