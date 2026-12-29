# Tasks

## 1. The compiler

- [x] 1.1 A format is written by `string.Format`'s lowering, a null array of values as nothing
- [x] 1.2 A value is written as its text, and chars as the text they are
- [x] 1.3 The call through a `using static` is the console's
- [x] 1.4 A value with no type of its own, and a null C#'s flow does not see, are written as .NET writes them, by every call that
  writes a text
- [x] 1.5 The runtime reads a format by .NET's grammar, and refuses one as .NET does

## 2. Proof

- [x] 2.1 Every overload of `Write` and `WriteLine` prints alike on both sides, and an overload with no row fails the test
- [x] 2.2 Formats with spaces and malformed ones answer and throw alike, through `string.Format` and the console
- [x] 2.3 Each kind of value, each shape of a format, a null array, a method group and a `using static`
