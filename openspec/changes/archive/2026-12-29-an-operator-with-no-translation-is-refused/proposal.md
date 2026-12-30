## Why

An operator or a conversion that a type of .NET's or of a package's declares was written as JavaScript's own operator, or as its
operand alone, and the build said nothing. A page showed whatever that answered: a `Half` was never rounded (`(int)(Half)2049` is
2048, and was 2049), `(Int128)5 / 2` was 2.5, two `Vector2` the server sent were added into the text
`[object Object][object Object]`, and `new Version(1, 9) < new Version(1, 10)`, over two values the server sent, compared two texts
and was false (#3257).

Walking the base library found 925 of them, 659 written with no translation. A few of those are right, because the value is one the
browser holds as .NET does: a `Guid`'s, a segment on its way into a span, and a `JsonNode` made from a number.

## What Changes

- **BREAKING**: an operator or a conversion of a compiled type that the build has no translation for fails the build with EQ2004. The
  error names it and says what to write.
- **BREAKING**: an operator of a number reached through a type parameter (`a + b` where `T : INumber<T>`) fails the build with EQ2018,
  as one an app's own interface declares does.
- What the browser answers as .NET does keeps building: a date's operators, a span's, a `Guid`'s, a segment made of an array and
  a span made of a segment, and a `JsonNode` made from a bool, a text, an integer, a `double` or a `decimal`. They are a list of
  signatures, one each, and a test runs every one of them on both sides. An array on its way into a `Memory<T>`, whose slices the
  browser has no form of, is refused.
- A cast reads a `bool`, a `char`, a `string`, a `double` or an integer of up to 32 bits out of a `JsonNode`, and throws as .NET does
  for a value of another kind and for a number the type does not hold. The browser answered both. It still answers where .NET asks what
  JSON does not say: a node the page made from a value of another C# type, and an integer written `3.0` (#3330). A cast to a `long`, a `decimal`, a
  `float`, a date or a `Guid` is refused: the browser holds the number or the text the JSON was read as, which is none of them.
- A compound assignment over a type that only converts to a number and back (`price += 5`) converts both ways, where it joined the
  object and the number into a text, and `price++` over one is refused.
- A comparison with a null keeps building for every type, since it asks whether there is a value.
- `TimeOnly - TimeOnly` answers the span between the two, which was `NaN`, `a >= b` over two `Guid?` of nothing is false, which was
  true, and a segment or a span made of a null array holds nothing, where reading its length threw.
- Two tuples compare item by item where one is written with a bare `null` beside a nullable number, and by each item's own `!=` where
  the page writes `!=`.

## Capabilities

### Modified Capabilities

- `transpiler-expressions`: a new requirement, for the operators of a compiled type.
- `transpiler-interfaces`: an operator reached through a type parameter is refused whoever declares the interface.

## Prior art

- **Flutter**: Dart has no operator the web compiler lacks. A type of `dart:typed_data` the web cannot hold (`Int64List`) throws
  `UnsupportedError` where it is made, at run time.
- **Blazor**: the .NET runtime itself is in the browser, so an operator is .NET's own.
- **.NET MAUI**: the same runtime, on the device.

None of the three has this gap to close. This one is the transpiler's, and it closes it where the other two never open it: at the build.

## Impact

- `src/eQuantic.UI.Compiler`: `TranslatedOperators`, asked by `UserDefinedOperators`, which every place that applies an operator
  goes through, and by the two that do not: a step (`a++`) and a tuple's equality.
- An app that computes in client code with one of these types changes the type it holds, or computes in a `[ServerAction]`.
