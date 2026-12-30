# Proposal

Closes #3163, a Bug under #3142.

## Why

eqc wrote a type test of a class of .NET's (`o is StringBuilder`, `o as Dictionary<string, int>`, an arm of a `switch`) as `o != null`
wherever no rule of its own took the type. So a string was a `StringBuilder`, the first such arm took every value, and the build
said nothing. `OfType<T>()` had met the same null check and refused it (#2626), and `is`, `as` and a pattern had not.

## What Changes

- Each class of the runtime's that stands for one of .NET's says its .NET name under `TYPE`, as the dates and the decimal do
  (#3044), and a type test asks the value for that name through `$eq.types.is`. The module that asks imports no class.
- A type no value in the browser says it is fails the build with EQ2004 at the line of the C#: a `Uri`, a `Guid`, a delegate, a
  tuple, a `Task`, `Enum`, `Array`. `OfType` reports the same EQ2004 where it reported EQ1004 for them.
- A type of the vocabulary that is no node (a brush, a size, a style) is asked for its class, and the browser's `Navigator` is a
  class. One that crosses as its data alone (`Color`, `Curve`, `FrameTick`) is refused with EQ2004.
- A value already held as the type is asked for null alone, whatever the type.
- The equality an app writes over one of these classes, `IEquatable<StringBuilder>`, reads the same test.

## Impact

- `PatternConverter`, the new `TypesTheirValuesSay`, `OfTypeStrategy`, and the runtime's collections, `StringBuilder` and
  cancellation. `Eq.TypesIs` joins the compiler's surface, a tool's.
- BREAKING: a build that tested an `object` for one of the refused types fails where it ran a test that any value passed.
- The type arguments stay erased, as a list's are: `o is Queue<int>` holds for a queue of strings.
