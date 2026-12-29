# Proposal

Closes #3315, a Bug.

## Why

`ICollection<T>.Contains` and LINQ's `Contains` over a collection of the app's own walk it in the browser and compare its elements, so
the `Contains` the class writes is never asked. A collection that finds by its own rule, a range or an index, answers wrong with nothing
said. A null sequence answers `false`, where .NET throws `ArgumentNullException`, and a null array throws, where C# hands it on as a span
of nothing.

## What Changes

- A class that is an `ICollection<T>` is asked its own `Contains`, held as any interface or handed to LINQ, its static form included. An
  array and a list the build can see keep `includes`, and pay nothing for it.
- A null sequence throws the `ArgumentNullException` of `source` where LINQ is asked, and a `NullReferenceException` where the
  collection is.
- A null array handed to `Contains` answers `false`, as the empty span C# makes of it.

## Prior art

- **Flutter**: `Iterable.contains` is a member a class overrides, and Dart always calls the class's own.
- **Blazor and .NET MAUI**: .NET's own: `Enumerable.Contains` tests for an `ICollection<T>` first, and walks anything else.

The browser does as .NET does, by the mark a class's twin already carries for the interfaces it implements (#3064).

## Impact

- Affected specs: `transpiler-bcl`.
- Affected code: `ContainsStrategy`, `LinqContainsStrategy` and the runtime's `collections` and `query`.
