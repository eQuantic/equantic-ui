# Design

## Context

`PatternConverter.TypeCheck` is the one place that knows what the browser holds for each .NET type. `is`, `as`, a pattern, a `case` and a typed `catch` go through it, and it reads the bound tree to learn what the tested value is held as, since a member held as `object` is a box and one held as its own type is a key. `OfType` has no such node: the value tested is an element the C# never names.

## Decisions

**The test takes the type the value is held as.** `TypeCheck` gains an overload with that type as a parameter, and the one every pattern calls asks the bound tree for it and calls the other. The alternative was a parenthesized `x is T` synthesized for the strategy to translate, which the semantic model cannot bind.

**The element's static type answers where it can.** An element that converts to `T` by identity, by a reference conversion or by boxing is a `T` unless it is null, so the test is a null check and the element is converted as any other value is. A value type is no other type than the one it says, so `List<int>.OfType<double>()` is empty. Asked at run time, a whole double and an int would have been one number.

**`Cast` converts by the table every cast goes through** (`ValueFlow.Apply`), and only for what .NET's walk allows. The walk boxes each element and unboxes it as `T`, so an `int` asked for as a `long` is refused there, where C#'s own conversion would widen it: only a boxing, an unboxing, a reference conversion, and an enum with the number under it are converted. Any other pair hands the source on as before.

**No element type and an enum is a build error, not a guess.** An `IEnumerable` may be a list that holds members as their keys, or an `ArrayList` that holds boxes. `Enum.GetValues(typeof(Tone))` is an `Array` too, whose members the runtime boxes, so it is read as an `object[]` and `Cast<int>()` over it answers the numbers. `Cast<Tone>()` over any other such sequence hands it back as before.

**An array of an enum is a sequence of its numbers.** The CLR reads a `Tone[]` as an `IEnumerable<int>` and as one of any other enum over `int`, and .NET hands such a source back before it asks an element: measured, `new[] { Tone.Cool }.OfType<int>()` has one element and the same over a `List<Tone>` has none. So over an array, `Enum.GetValues(typeof(Tone))` included, that pair is `Cast`'s.

**A type nothing can be asked for is a build error.** The shared test answers `x != null` for a `Guid`, a delegate or a dictionary. As a filter that keeps every element, where the test `OfType` had before failed at run time, so `OfType` refuses it (EQ1004) unless the element's static type answers.

## Risks

- `Cast` joins the operators whose result is a query, so what follows it reads a walk rather than an array. A `ToList` after it copies through `$eq.linq.toArray` where it sliced.
