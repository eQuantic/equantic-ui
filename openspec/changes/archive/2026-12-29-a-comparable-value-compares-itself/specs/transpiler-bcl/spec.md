## ADDED Requirements

### Requirement: CompareTo through IComparable of a type

`IComparable<T>.CompareTo`, called on a value of a type parameter held to it, on a value held as the interface or on an interface that
derives from it, SHALL answer below, at or above zero where .NET's answer is, by the value's own type: a number by its value with NaN
first, a text by the current culture, a date, a span and a decimal by theirs, a tuple by its items in turn, and a type of the app's by
the `CompareTo` it wrote, an explicit member of the interface included. Each item of a tuple SHALL order by the default comparer of its
own type, a null first, one that is `IComparable` of itself alone included, and an item held as an `object` by what it holds. An item
nothing orders SHALL throw .NET's `ArgumentException`. A null receiver SHALL throw .NET's `NullReferenceException`.

Where the call itself names the type, as in `IComparable<char>` or `IComparable<(Rank, int)>`, that type SHALL say the order, a
`char`'s, a `Guid`'s and an enum's among them, and only a type of .NET's with no order in the browser SHALL fail the build with EQ2004.

Generic code that compares two values of its type parameter, itself or through generic code it hands the parameter to, SHALL fail the
build with EQ2004 where it is closed over a type whose order the value does not say in the browser: a `char`, a `Guid`, a type of
.NET's with no order there, or a tuple that holds one of those, an enum or a type that does not compare. Code that casts a value to
`IComparable<T>` SHALL fail it where the type is no `IComparable` of itself, which .NET throws at. The message SHALL name the type and
say to take a `Comparison<T>`.

A call, a method group, a property, an indexer, an operator, an event or a conversion, an implicit one included, SHALL be asked for the
one member it names, and the types that override or implement it. A construction and a base SHALL be asked for the whole type, and an
interface for the default members the type takes of it, the refusal being at the entry of the base list that hands the type on. A type
that writes such a member itself, and generic code that compares none of the values in the browser, one whose comparison is in a member
or a type marked `[ServerOnly]` included, SHALL take any type.

#### Scenario: The larger of two

- **WHEN** browser-side code calls `Most(10, 9)`, `Most("a", "B")` and `Most(new Step(4), new Step(11))` over
  `static T Most<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b;`
- **THEN** they answer 10, `B` and the step of 11, as in .NET

#### Scenario: A value held as the interface

- **WHEN** browser-side code asks `held.CompareTo(3)` over `IComparable<int> held = 5;`
- **THEN** the answer is 1, as in .NET

#### Scenario: A char through a type parameter

- **WHEN** a component calls `Most('a', 'B')`
- **THEN** the build fails with EQ2004 at the call, naming the `char`

#### Scenario: A tuple named at the call

- **WHEN** browser-side code asks `held.CompareTo((1, 'B'))` over `IComparable<(int, char)> held = (1, 'a');`
- **THEN** the answer is above zero, as in .NET, where a char orders by its code

#### Scenario: A cast .NET throws at

- **WHEN** a component calls `Cast(Status.Active, Status.Pending)` over
  `static int Cast<T>(T a, T b) => ((IComparable<T>)a!).CompareTo(b);`
- **THEN** the build fails with EQ2004 at the call, saying that a `Status` is no `IComparable<Status>`

#### Scenario: A type that takes it closed over a char

- **WHEN** a record implements `IRanged<char>`, whose default member `Holds` compares two values of its `T`
- **THEN** the build fails with EQ2004 at the interface it names

#### Scenario: A type that answers the member itself

- **WHEN** a record implements `IRanged<char>` and writes its own `Holds`, or takes the one an interface of the app's overrides it with
- **THEN** it builds, and a call of `Holds` through `IRanged<char>` answers as in .NET

#### Scenario: Generic code that only holds them

- **WHEN** a component calls `First('a', 'B')` over `static T First<T>(T a, T b) where T : IComparable<T> => a;`
- **THEN** it builds
