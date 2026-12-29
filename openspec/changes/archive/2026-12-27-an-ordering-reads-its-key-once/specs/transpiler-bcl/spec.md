# transpiler-bcl

## MODIFIED Requirements

### Requirement: The shared random source crosses

`Random.Shared.NextDouble()` and `Random.Shared.Next()`, `Next(max)` and `Next(min, max)` SHALL answer a number of the
range .NET documents, from the browser's own source, inside the key of an ordering, of a `MinBy` and of a `MaxBy`
included. A `Random` built by its constructor SHALL stay refused (EQ2004): its sequence is .NET's.

#### Scenario: A number from zero up to one

- **WHEN** a component reads `Random.Shared.NextDouble()` a thousand times on both targets
- **THEN** every answer is at least 0 and below 1, and not all are equal

#### Scenario: A draw inside an ordering's key

- **WHEN** a component writes `items.OrderBy(_ => Random.Shared.Next())`, or the same under `using static System.Random`, over three items
  six thousand times
- **THEN** it builds, and each of the six orders comes out about a thousand times, as in .NET

#### Scenario: A draw inside the key of the least

- **WHEN** a component writes `items.MinBy(_ => Random.Shared.Next())`
- **THEN** it builds, and each item has an even chance, as in .NET

### Requirement: A sorted collection orders as its element type does

A `SortedSet`, a `SortedDictionary` and a `SortedList` built in the browser SHALL order their
elements or keys as .NET's `Comparer<T>.Default` orders the element type: a number by its value, a
double with its NaN first and equal to another NaN, a string in the current culture, an enum by its
value, and a decimal, a date and a type of the app's own that implements `IComparable` by its
`CompareTo`, one written as an explicit member of the interface included. A type of the SDK's that compares SHALL
order by its twin's `CompareTo`. One held as `object` or as an interface SHALL order by what each value is, and one
held as an interface that is `IComparable` of itself by the order the interface asks. A collection made over a type
whose `CompareTo` is marked `[ServerOnly]` SHALL fail the build with EQ2010 where it is made. One of a class or a struct .NET cannot compare, a type that is
`IComparable<T>` of another type alone among them, SHALL throw once two of its values are compared, as
.NET's does, a `SortedList` in the `InvalidOperationException` it wraps the first in. A collection expression
SHALL add its elements in turn, so of two equal ones the first stays. A `StringComparer.Ordinal` handed to
a sorted set SHALL order by code unit.

#### Scenario: Strings in the culture

- **WHEN** browser-side code adds `b`, `B`, `a`, `A` and `_x` to a `SortedSet<string>` and enumerates it
- **THEN** it enumerates `_x`, `a`, `A`, `b`, `B`, as in .NET

#### Scenario: Decimals by their value

- **WHEN** browser-side code adds `10m`, `9m`, `1.0m` and `1.00m` to a `SortedSet<decimal>`
- **THEN** it holds three elements and enumerates `1.0`, `9`, `10`, as in .NET

#### Scenario: An enum by its value

- **WHEN** browser-side code adds `Mid`, `Alpha` and `Zeta` of `enum Rank { Zeta, Alpha, Mid = 5 }` to a
  `SortedSet<Rank>`, and asks `Max()` of the three
- **THEN** it enumerates `Zeta`, `Alpha`, `Mid`, and `Max()` is `Mid`, as in .NET

#### Scenario: An ordinal comparer

- **WHEN** browser-side code builds `new SortedSet<string>(StringComparer.Ordinal)` and adds `b`, `B`,
  `a` and `A`
- **THEN** it enumerates `A`, `B`, `a`, `b`, as in .NET

#### Scenario: A CompareTo written as an explicit member

- **WHEN** browser-side code adds three values, 3, 1 and 2, to a `SortedSet` of a type that writes
  `int IComparable<T>.CompareTo(T? other)`
- **THEN** it holds the three and enumerates 1, 2 and 3, as in .NET

#### Scenario: A type that does not compare

- **WHEN** browser-side code adds a second value to a `SortedSet` of a record that is no `IComparable`
- **THEN** it throws .NET's `ArgumentException`, `At least one object must implement IComparable.`

#### Scenario: A type that compares with another one

- **WHEN** browser-side code adds a second `Celsius` to a `SortedSet<Celsius>`, where `Celsius` is `IComparable<Kelvin>` alone
- **THEN** it throws the same `ArgumentException`, and its `CompareTo` is not called with a `Celsius`

#### Scenario: Two equal elements of a collection expression

- **WHEN** browser-side code writes `SortedSet<decimal> set = [1.00m, 2m, 1.0m]` and joins it
- **THEN** the answer is `1.00,2`, as in .NET
