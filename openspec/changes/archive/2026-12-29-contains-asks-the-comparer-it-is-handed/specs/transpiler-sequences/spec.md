## ADDED Requirements

### Requirement: Contains asks the comparer it is handed

LINQ's `Contains` with an `IEqualityComparer<T>`, and an array's, SHALL walk its source and ask the comparer of each element, the
element handed first, until one is found, a set's own equality never asked. The comparers that cross are a `StringComparer`'s six and
`EqualityComparer<T>.Create`, each written in the call, a class of the app's that implements the interface, by explicit members
included, the default of the element type, and a null one, which asks for that default. Any other SHALL fail the build with EQ2007,
the default of a base included where the base's `IEquatable<T>` is another than the element type's. `Enumerable.Contains` in its
static form SHALL answer as the extension does, its arguments evaluated in the order they are written: a collection by its own
`Contains` where no comparer is written.

#### Scenario: A text in another case

- **WHEN** browser-side code asks `new[] { "a", "b" }.Contains("A", StringComparer.OrdinalIgnoreCase)`
- **THEN** the answer is true, as in .NET, where it was false

#### Scenario: A comparer the app writes

- **WHEN** browser-side code asks a list of rows for one with the same id, by a comparer of the app's that compares the ids
- **THEN** it is found, as in .NET

#### Scenario: A null comparer

- **WHEN** browser-side code hands `Contains` a comparer that is null when the call runs
- **THEN** the value is sought by the element type's default equality, as in .NET

#### Scenario: The static form

- **WHEN** browser-side code asks `Enumerable.Contains(words, "A", StringComparer.OrdinalIgnoreCase)`
- **THEN** the answer is the extension's

#### Scenario: The default of a base

- **WHEN** a component hands `EqualityComparer<object>.Default` to a `Contains` over a class that implements `IEquatable<T>` over itself
- **THEN** the build fails with EQ2007, where the class's own equality was asked

### Requirement: No LINQ operator leaves its comparer out

Every overload of a LINQ operator that takes an `IEqualityComparer<T>` or an `IComparer<T>` SHALL read the comparer it is handed, or
fail the build. A test SHALL read the overloads from the .NET it runs on, so that one a later .NET brings is asked too.

#### Scenario: An operator that keeps what it reads

- **WHEN** a component computes `words.Union(others, StringComparer.OrdinalIgnoreCase)`
- **THEN** the build fails
