- **2026-12-12 · A text field takes every knob as an argument.** `TextEntry` took ten of its knobs only through an
  object initializer and four through a factory tail, and `TextInput`, `NumberInput` and `MoneyInput` six more through
  the initializer alone, sixteen in the knob baseline (#2074). Edgar's decision for #2122 is that a knob is a
  constructor argument, never a tail, so `TextEntry`'s constructor takes all fourteen, its factory mirrors it with no
  tail, the three components take theirs the same way, and every property loses its init accessor. A Roslyn rewrite
  moved the 112 initializer sites of the tree to named arguments, comments kept, and the runtime's `TextEntry` takes
  the knobs before its config. The baseline lost the slice's sixteen lines
  ([#2142](https://github.com/eQuantic/equantic-ui/issues/2142)).
