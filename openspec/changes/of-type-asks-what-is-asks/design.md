# Design

## Context

`PatternConverter.TypeCheck` is the one place that knows what the browser holds for each .NET type. `is`, `as`, a pattern, a `case` and a typed `catch` go through it, and it reads the bound tree to learn what the tested value is held as, since a member held as `object` is a box and one held as its own type is a key. `OfType` has no such node: the value tested is an element the C# never names.

## Decisions

**The test takes the type the value is held as.** `TypeCheck` gains an overload with that type as a parameter, and the one every pattern calls asks the bound tree for it and calls the other. The alternative was a parenthesized `x is T` synthesized for the strategy to translate, which the semantic model cannot bind.

**The element's static type answers where it can.** An element that converts to `T` by identity, by a reference conversion or by boxing is a `T` unless it is null, so the test is a null check and the element is converted as any other value is. A value type is no other type than the one it says, so `List<int>.OfType<double>()` is empty. Asked at run time, a whole double and an int would have been one number. The same holds where C# has no conversion between the two, a sealed class and another type, or only an operator the app wrote, which `OfType` never calls: a list of strings holds no char, though a text of one character is one in the browser. A type parameter says nothing of the kind, whatever its constraint, so neither side of the pair may name one.

**`Cast` converts by the table every cast goes through** (`ValueFlow.Apply`), and only for what .NET's walk allows. The walk boxes each element and unboxes it as `T`, so an `int` asked for as a `long` is refused there, where C#'s own conversion would widen it: only a boxing, an unboxing, a reference conversion, and an enum with the number under it are converted. Any other pair hands the source on as before.

**No element type and an enum is a build error, not a guess.** An `IEnumerable` may be a list that holds members as their keys, or an `ArrayList` that holds boxes. `Enum.GetValues(typeof(Tone))` is an `Array` too, whose members the runtime boxes, so it is read as an `object[]` and `Cast<int>()` over it answers the numbers. `Cast<Tone>()` over any other such sequence hands it back as before.

**An array of an integer is one of its other sign and of every enum over either.** The CLR reads an `int[]` as an `IEnumerable<uint>` and as one of any enum over `int` or `uint`, and .NET hands such a source back before it asks an element: measured, `new[] { Tone.Cool }.OfType<int>()` has one element, `new[] { -1 }.OfType<uint>()` holds 4294967295, and the same over a `List<Tone>` and a `List<int>` has none. A `nint` and a `long`, a `char` and a `ushort`, a `bool` and a `byte` are not read so. Over an array, `Enum.GetValues(typeof(Tone))` included, that pair is `Cast`'s, each element converted as an unchecked cast converts it. An `IEnumerable<int>` may be either, so the pair is refused there. One level down the same holds of each element: an `int[]` is an `IEnumerable<uint>` and an `int[][]` a `uint[][]` to the CLR, where C# has no conversion between them, which would have been read as "none of them". The numbers inside would need converting too, so that pair is refused rather than kept with its numbers as they are.

**An array is tested only where its elements are said.** `Array.isArray` is all the browser can ask, so over an `object` the first array arm of a switch would take every array: `string[]` an `int[]`. Over an `IEnumerable<int>` the type says it, and `xs as int[] ?? xs.ToArray()` is worth having. Anywhere else the test is refused, as it was before, with a reason of its own. A `List<T>` over an `object` keeps being answered, by any JavaScript array where it was by any value: the test built and ran in apps before, so refusing it is a break this fix does not need, and the spec and the wiki name the limit.

**A type nothing can be asked for is a build error.** The shared test answers `x != null` for a `Guid`, a delegate or a dictionary. As a filter that keeps every element, where the test `OfType` had before failed at run time, so `OfType` refuses it (EQ1004) unless the element's static type answers.

## Risks

- A list and a value tuple held as `object` are both arrays, and `o is List<int>` takes both. A list is marked where C# converts it to `object`, so asking for the mark would tell them apart, and it would also lose every list no conversion marked: one the server sent, and one boxed in generic code. A tuple beside a list in one `object[]` is the rarer of the two, so the test stays an array's, and the spec and the wiki say so.
- `Cast` joins the operators whose result is a query, so what follows it reads a walk rather than an array. A `ToList` after it copies through `$eq.linq.toArray` where it sliced.
