- **2026-12-15 · Every twin is held to the size C# makes of a number**: eqc hands a twin the number a `SizeValue` or a
  `TileLength` converts from, and nothing held the twins to normalizing it until a canvas of 96 was built in the browser
  as one that fills ([#2407](https://github.com/eQuantic/equantic-ui/issues/2407)). `SizeSeamsTests` now derives, by
  reflection over the vocabulary, every constructor parameter and settable property a number crosses into this way, 25
  of them, and requires a case for each in `size-seams.spec.ts`, which builds the twin as eqc emits it and holds what it
  keeps to what C# made ([#2418](https://github.com/eQuantic/equantic-ui/issues/2418)). The derivation found a second
  twin: `BoxStyle` kept `MaxWidth` and `MaxHeight` as the number and read a zero as no cap, where C# makes a box zero
  wide and the server writes `max-width: 0`. Both are now Hug unless set, and a number is the fixed size C# made.
  Proposed and archived through OpenSpec (`openspec/specs/transpiler-vocabulary-values`).
