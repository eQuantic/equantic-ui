# transpiler-sequences

## MODIFIED Requirements

### Requirement: A key orders as its type does, or by the comparer handed

The key of an ordering, of a `MinBy` and of a `MaxBy` SHALL compare by its type's order, the one `Max` and a sorted
collection take: text in the current culture, a decimal and a date by value, an enum by its members' values, a NaN before
every number, null first, a tuple by its items in turn, and a type of the app's by the `CompareTo` it wrote. A comparer
handed to the call SHALL be the one that compares, and null SHALL stand for the default. A key .NET cannot compare SHALL
throw once two different ones are compared, a list held as itself, as an `object` or as an interface included, and one
object beside itself or a null SHALL be answered, as .NET answers both before it asks either; a struct is boxed at each
comparison, and SHALL throw beside itself too. A key whose type has no faithful order in
the browser SHALL fail the build with EQ1004, and so SHALL a `MinBy` or a `MaxBy` over a type parameter that says neither
`class` nor `struct`, whose answer for no element the browser cannot tell. A key held as `object`, as an `Enum`, as an
interface or as a class with no order of its own SHALL compare by what its value shows it is, a tuple's items included, a char by
its code and an enum's member by its value: an
object SHALL be asked only where its class is an `IComparable`, an `IComparable<T>` alone or a method of that name being
none, and where the first of two is not one the second SHALL be asked and its answer turned round. Two values of different types
SHALL throw .NET's ArgumentException, and so SHALL two items of different types in two tuples once the order comes to them: two
tuples whose items before those differ are ordered by the ones that differ.

#### Scenario: Names

- **WHEN** `new[] { "b", "B", "a", "C" }.Order()` is joined
- **THEN** it is `a,b,B,C`, where by code unit it is `B,C,a,b`

#### Scenario: An enum

- **WHEN** rows are ordered by an enum declared `Low, High, Average`
- **THEN** `High` comes before `Average`

#### Scenario: One object at every row

- **WHEN** rows are ordered by a class with no order of its own, which each of them holds one instance of, and then by a number
- **THEN** they come in the order of the number, and nothing throws

#### Scenario: A comparer

- **WHEN** `new[] { 1, 2, 3 }.OrderBy(x => x, Comparer<int>.Create((a, b) => b - a))` is joined
- **THEN** it is `3,2,1`

#### Scenario: A char held as an object

- **WHEN** `new[] { 'b', 'B', 'a' }.OrderBy(c => (object)c)` is joined, and `new[] { "b", "B", "a" }.OrderBy(c => (object)c)` is
- **THEN** the first is `B,a,b`, by code, and the second `a,b,B`, by culture, as in .NET; both were the second

#### Scenario: Two tuples whose objects are of different types

- **WHEN** `(2, (object)5)` and `(1, (object)"x")`, each held as an `object`, are ordered
- **THEN** the second comes first, by its number, as in .NET, whatever the objects after it are

#### Scenario: A member inside a tuple held as an object

- **WHEN** rows are ordered by `(object)(1, tone)` over an enum declared `Warm, Cool`
- **THEN** `Warm` comes before `Cool`, by its value, where it was by its name
