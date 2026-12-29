# Design

## Prior art

**Dart**, whose patterns Flutter's developers write, has the same rule as C#: each getter a pattern asks is invoked once for the
value it is asked of. Its front end holds one only where it has to. `Cache`, in the SDK's
`pkg/front_end/lib/src/type_inference/matching_cache.dart`, counts how many times each expression is used while the whole
operation is read, and writes it in place when that is once and in a late variable when it is more. A use of an expression
counts for what it reads the first time only, since a cached read runs once. It asks nothing about whose the getter is.

**Blazor** and **.NET MAUI** run C# itself, and Roslyn keeps every member its decision graph reads in a temporary, which the
JIT removes. Nothing can be told apart there, and a browser pays for each temporary with an arrow and an array.

This does what Dart's does, over text: eqc writes JavaScript for a pattern as it reads it, so a member is written as a name
first, and what the name stands for is decided when the operation is whole.

## Decisions

### Counted, not guessed

#1150 asked of each member whether its read could run the app's code, and held it when the member or the value's type was the
app's. .NET's own type was the exception, because holding there would have put an arrow and an array around every
`{ Count: > 0 }`.

What made that costly was holding at the first mention, when nobody knows whether there will be a second. A pattern now writes a
name, and the operation settles its names last. A name its texts mention once is replaced by the read, which nothing can then
read twice. A name they mention more is replaced by the box that holds the read, and declared.

So the question about whose the member is can go. Every property an override or an implementation may answer for is asked once.

### Why not ask which types may answer

The other way to spare `{ Count: > 0 }` is to look for a class of the app's that overrides the member. It answers wrong where it
matters most. The SDK's components and a referenced project are compiled before the app that hands them its class, and
`static bool IsEmpty(IReadOnlyCollection<int> xs)` in a library cannot know who will implement it.

### What a mention is

It is counted in the operation's code: the text with its strings blanked, which the writers already read names in. An `is` has
one text, a switch expression one, and a switch statement one for each arm's condition. A read written inside another read
counts once, however often the outer one is written, since that one runs once. An operation inside this one, a guard's or an
arm's own, is settled before it, and its names are never taken for this one's: an operation is numbered by where it starts, and
by the next number no operation around it has where that one is taken. Two start at one place when each sits in a query's
clause or a `?.` tail, which are converted as copies that count from their own start.

### What a `Deconstruct` hands back stays held

The pattern assigns those parts to the name itself, in the test that calls the app's `Deconstruct`, so the name is always
declared. Only a member's name is settled.

### The runtime asks a count once, and asks before it reads

`count` reads the count into a local. `collectionCount` finds out first whether the source is an `ICollection<T>`, by what it has
and not by reading it, and reads the count of one alone. It asked a `size` before the count, so a collection of the app's with a
`Size` of its own beside its `Count` was sized by the wrong one.

## Risks / Trade-offs

A pattern that mentions a virtual member of .NET's more than once now holds it, in the arrow and the array an app's getter already
had. In the SDK's own components that is no pattern today, and the one that was held no longer is.

What is held is typed `any` in TypeScript, as every temporary the scanner declares is. What is written in place keeps its type.

## Out of scope

- A field or an auto-property that a `when` guard writes is read again by the next arm, where C# keeps the first answer.
- A record's positional property with a getter of its own, read by a positional pattern.
- A list, a LINQ operator and a sorted set that never ask an app's collection its `Count`, where .NET does.

Each has a cause of its own and is not made better or worse here.
