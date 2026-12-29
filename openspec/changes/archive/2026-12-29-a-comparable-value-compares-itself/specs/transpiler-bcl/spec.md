## ADDED Requirements

### Requirement: CompareTo through IComparable of a type

`IComparable<T>.CompareTo`, called on a value of a type parameter held to it, on a value held as the interface or on an interface that
derives from it, SHALL answer as the value's own type does: a number by its value with NaN first, a text by the current culture, a
date, a span and a decimal by theirs, a tuple by its items in turn, and a type of the app's by the `CompareTo` it wrote, an explicit
member of the interface included. Each item of a tuple SHALL order by the default comparer of its own type, a null first, one that is
`IComparable` of itself alone included. A null receiver SHALL throw .NET's `NullReferenceException`. Generic code that compares two
values of its type parameter, itself or through generic code it hands the parameter to, SHALL fail the build with EQ2004 where it is
closed over a type whose order the value does not say in the browser: a `char`, a `Guid`, a tuple that holds one, an enum or a type that
does not compare, or a type of .NET's with no order there. A call, a method group, a property, an indexer or an operator SHALL be asked
for the one member it names, and the types that override or implement it, and a construction, a base and an interface for the whole type.
The message SHALL name the type and say to take a `Comparison<T>`. Generic code that compares none of them in the browser, one whose
comparison is marked `[ServerOnly]` included, SHALL take any type.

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

#### Scenario: A type that takes it closed over a char

- **WHEN** a record implements `IRanged<char>`, whose default member `Holds` compares two values of its `T`
- **THEN** the build fails with EQ2004 at the interface it names

#### Scenario: Generic code that only holds them

- **WHEN** a component calls `First('a', 'B')` over `static T First<T>(T a, T b) where T : IComparable<T> => a;`
- **THEN** it builds
