# Transpiler BCL

## ADDED Requirements

### Requirement: An app's collection answers Contains itself

`ICollection<T>.Contains`, `IReadOnlySet<T>.Contains`, and LINQ's `Contains` with no comparer in either form, over a value whose class is an
`ICollection<T>` of the type asked, SHALL ask the class's own `Contains`, an explicit member of the interface and an override included,
once, and SHALL NOT enumerate it. A dictionary SHALL find a pair, and a view of its keys a key, as the dictionary finds a key. LINQ's
`Contains` over a value that is no `ICollection<T>`, or is one of another type than the sequence is of, one of .NET's own handed on as a
sequence of a base of its elements included, SHALL walk it and compare its elements by the element type's default equality, whatever
members it has, and so SHALL it any source handed a comparer, and `Intersect` and
`Except` the sequence they are handed. LINQ's `Contains` over a null source SHALL throw .NET's `ArgumentNullException` naming `source`,
`ICollection<T>.Contains` over a null one its `NullReferenceException`, and an array's over a null array, which C# hands on as a span,
SHALL answer false. An array and a `List<T>` the build can see SHALL be searched with nothing asked of them first.

#### Scenario: Held as an interface

- **WHEN** a `Bag : ICollection<int>` that holds 1 and 2 says it contains 42 alone, and browser-side code asks
  `ICollection<int> held = bag; held.Contains(42)` and `held.Contains(1)`
- **THEN** the answers are true and false, as in .NET, and the bag is not enumerated

#### Scenario: Handed to LINQ

- **WHEN** browser-side code asks `Enumerable.Contains(bag, 42)`, and the same of `bag` held as an `IEnumerable<int>`
- **THEN** both answer true, as in .NET

#### Scenario: A collection of another type

- **WHEN** a `Words : ICollection<string>` that holds `"a"` says it contains `"z"` alone, and browser-side code holds it as an
  `IEnumerable<object>` and asks LINQ's `Contains("z")` and `Contains("a")`
- **THEN** the answers are false and true, as in .NET, its elements walked, where the same asked of an `IEnumerable<string>` answers
  true and false

#### Scenario: A sorted set handed on as a sequence of a base

- **WHEN** a `SortedSet<Card>` that orders its cards by their rank holds one of rank 1, and browser-side code holds the set as an
  `IEnumerable<object>` and as an `IEnumerable<Card>` and asks each for another card of rank 1
- **THEN** the answers are false and true, as in .NET, the first walked and the second found by the set's order

#### Scenario: Generic code asked for a base

- **WHEN** a `Has<T>(IEnumerable<T> source, T value)` that asks LINQ's `Contains` is called as `Has<object>(words, "z")` over the `Words` above
- **THEN** the answer is false, as in .NET

#### Scenario: A class that is no collection

- **WHEN** browser-side code asks LINQ's `Contains(42)` of an `IReadOnlyCollection<int>` that holds 1 and 2 and has a `Contains` of its own
- **THEN** the answer is false, as in .NET, its elements walked

#### Scenario: A null sequence

- **WHEN** browser-side code asks `Contains(1)` of an `IEnumerable<int>` that is null
- **THEN** it throws an `ArgumentNullException` that names `source`, as in .NET

#### Scenario: A null array

- **WHEN** browser-side code asks `none!.Contains(1)` of an `int[]?` that is null
- **THEN** the answer is false, as in .NET

### Requirement: A queue, a stack and a linked list find by the element's own equality

`Contains` of a `Queue<T>`, a `Stack<T>` and a `LinkedList<T>`, and a linked list's `Find`, `FindLast` and `Remove` of a value, SHALL compare
as `EqualityComparer<T>.Default` does: a value, a record and a tuple by what they hold, a class by the `IEquatable<T>` or the `Equals` it
writes, and any other object by reference. So SHALL each handed on as a method, and a linked list asked through `ICollection<T>`.

#### Scenario: A class with no Equals

- **WHEN** browser-side code asks a `Queue<Row>`, a `Stack<Row>` and a `LinkedList<Row>` that hold one row whether they contain another with the
  same members, `Row` a class with no `Equals`
- **THEN** each answers false, as in .NET, and the linked list removes nothing for it

#### Scenario: A class that answers IEquatable alone

- **WHEN** a `Card : IEquatable<Card>` is equal to another by its number, and browser-side code asks a `Queue<Card>` for one of the same number
- **THEN** the answer is true, as in .NET
