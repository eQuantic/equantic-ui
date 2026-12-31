# A copy asks the app's collection for its count

## Why

.NET asks an `ICollection<T>` for its `Count` before it copies or counts it. #3058 made a set, a queue, a stack and a dictionary ask
it once in the browser, and a list, a sorted set and LINQ still copied without asking (#3064): a `Count` of the app's that logs, loads
or counts never ran.

One more shape of a class of the app's passed eqc and failed in the bundle, with a message about a generated file (#2985):
`base.ToString()` with no base of the app's. The other one that issue names, a class over a .NET collection, is #3099's to answer,
whose rule holds every class of .NET's.

## What Changes

- `new List<T>(x)`, `new SortedSet<T>(x)`, `AddRange`, `InsertRange`, a sorted set's `Overlaps` and `SymmetricExceptWith`, `ToList`,
  `ToArray`, `ToDictionary`, `SequenceEqual`, an ordering's copy, `Count()` and `Any()` ask an `ICollection<T>` its count once, by the
  one place #3058 left. The `Count()` of `Concat`, `Append` and `Prepend` adds up what each side counts, a
  projection's elements counted and not projected. `Where`, a `Count` with a test and a linked list walk, and ask nothing. How many times
  an operator that waits to be walked (`Reverse`, `Distinct`, `Skip`) asks is #3174's, with those .NET reads by position.
- What a class is says whether it is asked: a class that is an `ICollection<T>`, or an `ICollection`, says so in the `$interfaces` its
  twin already carries, and so do the runtime's own. A `Size` or a `CopyTo` a class happened to have was taken for a count.
- `Count()` over what may be a collection of the app's, an interface, a type parameter or a class of the build's, is the runtime's to
  answer. Over an array it is still `length`.
- `base.ToString()` answers the base's text, or the name of what the object is. The text C# writes for a record is over the members of
  what the object is, since the `PrintMembers` it calls is virtual.
- `base.Equals(o)` in a struct compares its fields, where one that overrode `Equals` with it called itself until the stack ran out.
- `base.ToString()` over a class of .NET's that writes a text of its own, an exception, is refused with EQ1004, and so is a generic type
  that takes its text from a base whose text is its name.

## Prior art

.NET is what is copied: `List<T>(IEnumerable<T>)`, `EnumerableHelpers.ToArray` and `Enumerable.TryGetNonEnumeratedCount` each test for
`ICollection<T>` and read `Count` once. Blazor and MAUI run .NET itself, so neither question comes
up there.

## Impact

- `transpiler-records` and `runtime-collections`.
- Two shapes that built and wrote another text than .NET's fail the build now, each with what to write: `base.ToString()` in an exception
  of the app's, and a generic type over a class whose text is `base.ToString()`.
