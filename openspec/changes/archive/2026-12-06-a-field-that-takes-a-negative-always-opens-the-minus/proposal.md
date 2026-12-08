## Why

Closes #2115, a sub-issue of #190 (Flutter parity: the gaps that are work).

The review of #2077, shipped in 0.2.0-preview.78, left three gaps. `NumberInput` and `MoneyInput` took the signed kind only when `Min` was below zero, but with no `Min` they hand on a negative value that is typed or pasted, so the keyboard and the validation disagreed: on an iPhone the field could not type the value it accepts. A field whose `Max` is below zero and that has no `Min` takes only negative values and still opened a pad with no minus. And on the web a value field was autocorrected: `WriteKind` wrote `spellcheck="false"` and `autocapitalize="none"` for every kind but `Text`, never `autocorrect="off"`, so Safari kept autocorrecting and offered words in its bar over a signed field's text keyboard, while the wiki already says every kind but `Text` turns autocorrection off, as Photon does.

## What Changes

- **The keyboard follows what the field takes.** `NumberInput` and `MoneyInput` keep the digits or decimal pad only when their `min` is zero or more; with a `min` below zero, or none, they take `SignedNumber` and `SignedDecimal`. A field that is never negative says so with `min: 0`. This changes the keyboard of a field that declares no `min`: on a phone it now opens one with the minus, on the web the text keyboard.
- **No value field is autocorrected on the web.** Every single-line entry of a kind but `Text` writes `autocorrect="off"` beside `spellcheck="false"` and `autocapitalize="none"`, on the server and in the browser.

Parts reached: the components (`NumberInput`, `MoneyInput`, and their transpiled twins) and the web realizer and its runtime twin (`WriteKind`, `writeKind`). The public surface and the developer surface do not move. The break an upgrading app meets is the keyboard of a `NumberInput` or `MoneyInput` with no `min`; its migration line is "a field that is never negative says `min: 0`".

## Principles

- 2, think as an SDK: the field already knows what it accepts, so its keyboard is derived from that instead of from a second rule the app has to learn.
- 7, a guard that fails: the realizer's tests now assert `autocorrect` for every kind, derived from the enum, and the inputs' test tells the correct rule from the three readings a hurried fix would take.
- 13, in preview, break freely and leave nothing behind: the keyboard of a field with no `min` changes, and the ledger says so.
