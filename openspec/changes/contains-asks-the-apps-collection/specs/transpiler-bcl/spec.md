# Transpiler BCL

## ADDED Requirements

### Requirement: An app's collection answers Contains itself

`ICollection<T>.Contains`, and LINQ's `Contains` with no comparer in either form, over a value whose class is an `ICollection<T>` SHALL ask
the class's own `Contains`, an explicit member of the interface and an override included, once, and SHALL NOT enumerate it. A value that
is no `ICollection<T>` SHALL be walked and its elements compared by the element type's default equality, whatever members it has, and so
SHALL any source handed a comparer. LINQ's `Contains` over a null source SHALL throw .NET's `ArgumentNullException` naming `source`,
`ICollection<T>.Contains` over a null one its `NullReferenceException`, and an array's over a null array, which C# hands on as a span,
SHALL answer false. An array and a `List<T>` the build can see SHALL be searched with nothing asked of them first.

#### Scenario: Held as an interface

- **WHEN** a `Bag : ICollection<int>` that holds 1 and 2 says it contains 42 alone, and browser-side code asks
  `ICollection<int> held = bag; held.Contains(42)` and `held.Contains(1)`
- **THEN** the answers are true and false, as in .NET, and the bag is not enumerated

#### Scenario: Handed to LINQ

- **WHEN** browser-side code asks `Enumerable.Contains(bag, 42)`, and the same of `bag` held as an `IEnumerable<int>`
- **THEN** both answer true, as in .NET

#### Scenario: A class that is no collection

- **WHEN** browser-side code asks LINQ's `Contains(42)` of an `IReadOnlyCollection<int>` that holds 1 and 2 and has a `Contains` of its own
- **THEN** the answer is false, as in .NET, its elements walked

#### Scenario: A null sequence

- **WHEN** browser-side code asks `Contains(1)` of an `IEnumerable<int>` that is null
- **THEN** it throws an `ArgumentNullException` that names `source`, as in .NET

#### Scenario: A null array

- **WHEN** browser-side code asks `none!.Contains(1)` of an `int[]?` that is null
- **THEN** the answer is false, as in .NET
