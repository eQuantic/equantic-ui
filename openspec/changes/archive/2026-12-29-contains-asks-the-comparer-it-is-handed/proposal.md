## Why

`new[] { "a", "b" }.Contains("A", StringComparer.OrdinalIgnoreCase)` was false in the browser and true in .NET. `Contains` read its
first argument alone and sought the value by the element type's own equality, and the build said nothing of the comparer it left out
(#3282). The static form, `Enumerable.Contains(source, value, comparer)`, was refused.

A comparer an app writes the way C# writes one did not build at all: `public bool Equals(string? a, string? b)` lowers to `equals`,
the name the runtime asks a value for its own equality by, and was refused with EQ1007.

## What Changes

- `Contains` asks the comparer it is handed: a `StringComparer`'s six, `EqualityComparer<T>.Create`, a comparer the app writes, and
  the element type's own equality for a null one.
- The default comparer of a base is refused (EQ2007) where it asks another `IEquatable<T>` than the element type's own does, by every
  operator and constructor that takes a comparer: it was taken for the element's.
- The static form of `Contains` builds, with a comparer and without.
- A comparer no twin carries fails the build with EQ2007, as a sort's does.
- A class that implements `IEqualityComparer<T>` builds. Its `Equals(T, T)` and its `GetHashCode(T)` hold names of their own on the
  twin, as a typed `Equals` does, so what it compares never answers for what it equals.

A comparer is refused by the operators that keep what they read (`ToDictionary`, `GroupBy`, `Distinct`…), since the runtime's
collections find an element by a hash of its own. `Contains` keeps nothing: it walks its source and asks.

## Capabilities

### Modified Capabilities

- `transpiler-classes`: a new requirement for the members of an `IEqualityComparer<T>`.
- `transpiler-sequences`: a new requirement for `Contains` with a comparer, and one that every operator reads the comparer it takes or
  refuses it.

## Prior art

- **Flutter**: Dart's `Iterable.contains` takes no comparer. An app writes `any((e) => equality.equals(e, value))`, with an
  `Equality` of `package:collection`, which is what this one is written as.
- **Blazor** and **.NET MAUI**: LINQ itself runs, in the browser's .NET and on the device.

## Impact

- `src/eQuantic.UI.Compiler`: `LinqContainsStrategy`, `EqualityAskedFor` beside the comparers a sort asks for, and
  `TwinMethodName` for the comparer's members.
- `src/eQuantic.UI.Runtime`: `equalTo`, `stringEquality` and `createdEquality` in `utils/list.ts`.
