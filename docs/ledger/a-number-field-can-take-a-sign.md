- **2026-12-05 · A number or decimal field can say it takes a sign, so every phone's keyboard offers the minus**: a
  Task under #190 ([#2077](https://github.com/eQuantic/equantic-ui/issues/2077)). `TextEntryKind` had `Number` and
  `Decimal`, and every target opened a keyboard with no minus for both, so an iPhone could not type a negative value
  in a `NumberInput` or a `MoneyInput` whose `min` allowed one: francinebolos-web's loan reviews take a Euribor that
  stayed below zero from 2015 to 2022. Two kinds join the enum, `SignedNumber` and `SignedDecimal`, Flutter's
  `numberWithOptions(signed: true)`, and both inputs take them by themselves when their `min` is below zero. iOS opens
  `NumbersAndPunctuation`, as Flutter's embedder does, Android adds `NumberFlagSigned`, and the web asks for the text
  keyboard, `inputmode="text"`, since no `inputmode` opens an iPhone pad with a minus. An unsigned field keeps its pad.
