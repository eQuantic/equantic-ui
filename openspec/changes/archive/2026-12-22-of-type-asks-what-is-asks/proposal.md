# Proposal

Closes #2626, a Bug under #2498.

## Why

`OfType<T>()` had a type test of its own, written from the type's spelling, while `x is T`, `x as T` and every type pattern share one that reads the type's symbol. So the two disagreed: `OfType<long>()` kept the ints and left the longs, which are BigInts, `OfType<decimal>()` kept any number, and an exception, a `char`, a `List<int>` or an interface was written as `$x instanceof InvalidOperationException`, a name no module declares, which threw a ReferenceError when the query was walked. A member of an enum held in its box was never kept, for the same reason.

`Cast<T>()` handed its source back, so a member or a float left an `object[]` still in its box, and `Enum.GetValues<Tone>().Cast<int>()` answered the members' keys.

## What Changes

- **`OfType<T>()` asks what `x is T` asks**, through the same code, over the type the source holds its elements as. A member or a float held in a box leaves it. Where the element's static type already answers, it answers: a list of ints holds no double, which the browser could not tell from an int, and a list of strings no char. A type parameter answers nothing, so the element is asked.
- **`Cast<T>()` reads each element as `(T)(object)x` does**: out of its box, into one, or a member as its number. An element of another type is refused with .NET's InvalidCastException where the unboxing cast refuses it. Where the cast changes nothing the browser holds, the source is still what it answers.
- **A type test over a nullable type** (`o is int?`, `o as Tone?`) asks its value's test, and one over a `List<T>` asks whether the value is an array. Both were true for any value that is not null.
- **A type test over an array** (`xs is int[]`, `xs as T[]`) is answered where the type the value is held as says what the elements are, and was refused everywhere as a type of a package the build has no source for. Over an `object` it stays refused, with the reason: no array in the browser says what it holds.
- **`OfType` of an enum or a float over a sequence with no element type** (`IEnumerable`, `Array`) is a build error (EQ1004): its elements may be a list's members as they are or an object's in their boxes, and nothing says which. So is `OfType` of a type the browser has no test for (`Guid`, a delegate) over elements that may be anything, which it would keep all of, and `OfType` of a number over an interface of another number of its width, which may hold an array .NET reads as either, or of an array of one over elements that are arrays of the other.
- Both strategies move to the IR.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `transpiler-sequences`: a requirement of its own for `OfType` and `Cast`.
- `transpiler-expressions`: "A type pattern tests the type" covers a nullable type, a list and an array.

## Impact

- **`src/eQuantic.UI.Compiler`:** `OfTypeStrategy`, `CastStrategy`, `AsExpressionStrategy`, `PatternConverter.TypeCheck` (an overload that is handed the type the value is held as), `TwinlessTypeExtensions`, `Boxing`, `LinqSource`. The compiler's surface is a tool's.
- **No runtime change:** the queries are the `where` and the `select` the runtime already walks.
- **What is not here:** a type test the browser has nothing to answer from, a list from a list of another type, from an array or from a value tuple held as `object` included, and an int from a double of one value.
