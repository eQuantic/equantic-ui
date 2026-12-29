# Transpiler BCL

## MODIFIED Requirements

### Requirement: A sorted collection orders as its element type does

A `SortedSet`, a `SortedDictionary` and a `SortedList` built in the browser SHALL order their
elements or keys as .NET's `Comparer<T>.Default` orders the element type: a number by its value, a
double with its NaN first and equal to another NaN, a string in the current culture, an enum by its
value, and a decimal, a date and a type of the app's own that implements `IComparable` by its
`CompareTo`, one written as an explicit member of the interface included. A type of the SDK's that compares SHALL
order by its twin's `CompareTo`. One held as `object` or as an interface SHALL order by what each value is, and one
held as an interface that is `IComparable` of itself by the order the interface asks. One made by generic code over its
own type parameter, alone or inside a tuple, SHALL order by what each value shows it is, a null first, and generic code that makes one
SHALL fail the build with EQ2004 where it is closed over a type whose value does not show it: a `char`, a `Guid`, an enum that is no
flags enum, or a tuple that holds one. That message SHALL say to keep a `List<T>` sorted by a `Comparison<T>`. A collection made over a type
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

#### Scenario: Texts in a set that generic code makes

- **WHEN** browser-side code calls `Set("b", "B", "a")` over `static string Set<T>(params T[] items) => string.Join(",", new SortedSet<T>(items));`
- **THEN** it answers `a,b,B`, as in .NET

#### Scenario: Decimals as the keys of a dictionary that generic code makes

- **WHEN** generic code adds the keys `10m`, `9m` and `1.5m` to a `SortedDictionary<TKey, int>` of its own type parameter
- **THEN** its `Keys` enumerate `1.5`, `9` and `10`, as in .NET

#### Scenario: An enum in a set that generic code makes

- **WHEN** a component calls `Set(Rank.Mid, Rank.Zeta)`
- **THEN** the build fails with EQ2004 at the call, naming `Rank`'s member held as its name

#### Scenario: A set handed to generic code

- **WHEN** a component hands a `SortedSet<char>` it made to `static int Count<T>(SortedSet<T> kept) => kept.Count;`
- **THEN** it builds, and the set keeps the order it was made with
