- **2026-12-22 · A member and a float held as an interface or as `Enum` keep their type**: a Bug under #2498
  ([#2499](https://github.com/eQuantic/equantic-ui/issues/2499)). #552 boxed both with their .NET type on their way
  into `object` and `ValueType`, and left them as the plain value the browser holds on their way into `Enum` and an
  interface. Of 28 cases measured on both sides, 18 answered otherwise than .NET: `IFormattable f = Tone.Cool` printed
  `cool`, an `Enum` was every other enum, and an unboxing from either threw, since it asked for a box and there was
  none. Both conversions box now, and `Equals`, `HasFlag` and `CompareTo` on a member held as `Enum`, which the build
  refused, ask the box which enum it is. What meets a box beside a typed value reads it too: a pattern that goes on after
  the type (`c is Tone { } t`, `c is Tone and Tone.Cool`), `CompareTo` handed one, `Convert.ToDecimal` and a sort by a key
  held as `IComparable`. A spread converts each element, which boxed no member and left ints numbers in a list of longs. `IComparable.CompareTo` stays refused: a char and a string of one character
  are one text in the browser, and .NET orders `'a'` after `'B'` and `"a"` before `"B"`. A value boxed through a type
  parameter needs the type argument at run time, which is #755's, and is the plain value until then, so it does not equal
  the same member boxed outside generic code. Proposed and archived through OpenSpec
  (`openspec/specs/transpiler-expressions`).
