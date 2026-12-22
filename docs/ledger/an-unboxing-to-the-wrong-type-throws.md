- **2026-12-17 · An unboxing to the wrong type throws in the browser, as in .NET**: a Bug under #2069
  ([#2488](https://github.com/eQuantic/equantic-ui/issues/2488)), found by the session proving #2470. The twin's
  `$eq.unbox` asked only a box, so a value outside one passed as it was: `(int)o` over a string carried the string
  on, and `Calls.Pair(b: (int)o, a: Seq.Int(1))` ran `Seq.Int(1)` where .NET threw first. A value outside a box is
  now checked by what it shows: an integer by its kind, its fraction and its range, a real as a number, a decimal,
  a char as one code unit, a bool, an enum over its underlying type, and a struct or a record struct of the app's
  through `$eq.unboxTo`, by its twin's class. A nullable target lets null through. What the browser holds alike
  still passes, as the wiki states: an int and a double of one value are one number. Proposed and archived through
  OpenSpec (`openspec/specs/transpiler-expressions`).
