## Why

`static T Most<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b;` is the shape an app writes to order what it does
not know, and the build refused it (EQ2004): `CompareTo` through `IComparable<T>` had no translation, on a type parameter and on a
value held as the interface (#3290). The browser holds what the answer needs. A number, a text and a date say what they are, and a
type of the app's own carries its `compareTo`.

## What Changes

- `IComparable<T>.CompareTo` builds, called on a type parameter held to it, on the interface and on an interface of the app's that
  derives from it. The value compares itself, as its own type does.
- Generic code that compares two of its values cannot be closed over a type whose values the browser holds as a text, or whose order
  it does not have: a `char`, a `Guid`, a tuple that holds one or an enum, a `Version`. The build refuses it where the type is named,
  and says to take a `Comparison<T>` beside the values. So does code that casts a value to `IComparable<T>`, closed over a type that
  is no `IComparable` of itself, which .NET throws at.
- A tuple named at the call hands the browser the order of each item whose value does not show it.
- A conversion a generic type of the app's declares is called by the name its class has it under (#3332). A call closed over a type
  asked for another, and the page threw: the proof of an implicit conversion that compares its value found it.

A `char` held as `IComparable<char>` is in a box that says it is one, and `IComparable<Guid>` names the type at the call, so both
answer. `IComparable.CompareTo`, which takes any object, stays refused.

## Capabilities

### Modified Capabilities

- `transpiler-bcl`: a new requirement for `CompareTo` through `IComparable<T>`.
- `transpiler-expressions`: a new requirement for the conversions a generic type declares.

## Prior art

- **Flutter**: Dart's `T extends Comparable<T>` is this shape, and `a.compareTo(b)` is a method every number, `String` and
  `DateTime` has in the browser too, since dart2js writes the dispatch: a call on an unknown receiver goes through an interceptor that
  asks the value what it is. `comparedTo` is that interceptor, for one method. Dart has no `char`, and its enums are objects, so
  nothing there is held as another type's value.
- **Blazor** and **.NET MAUI**: .NET itself runs, in the browser and on the device.

## Impact

- `src/eQuantic.UI.Compiler`: `ComparableStrategy`, and `ComparedParameters`, asked where a generic method or type is closed, and
  `RecordTypeEmitter.ConversionNameFor`.
- `src/eQuantic.UI.Runtime`: `comparedTo` in `utils/ordering.ts`.
