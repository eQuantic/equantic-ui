# transpiler-expressions

## MODIFIED Requirements

### Requirement: A call through IEquatable of another type reaches the method it binds

A call through `IEquatable<U>` in generic code SHALL reach the `Equals` the contract binds for the other value's type, where a class implements the interface for several types, its own among them. The class SHALL carry the test of each of its types, as `x is T` writes it, the narrower first, and the type no value tells SHALL be the one taken when no other matches. A class of the same assembly SHALL be asked by the name it declares, so that the module of the class that asks imports none for a test. Types whose values the browser holds alike SHALL be left to `Equals(object)`.

#### Scenario: A class that answers several types

- **WHEN** a program evaluates `Same<Multi, int>(m, 1)` and `Same<Multi, string>(m, "a")` through `static bool Same<T, U>(T a, U b) where T : IEquatable<U> => a.Equals(b)`
- **THEN** each answers what the method for its type answers, as in .NET

#### Scenario: A decimal, over the served runtime

- **WHEN** a class is `IEquatable<decimal>` and `IEquatable<string>`, and a program evaluates `Same(priced, 5m)` over the served set
- **THEN** its `Equals(decimal)` answers

#### Scenario: A class that answers its own type and others

- **WHEN** a record struct is `IEquatable<Tag>` and `IEquatable<decimal>`, and a program evaluates `Same(tag, 5m)` and `Same(tag, new Tag(5))`
- **THEN** each answers what the method for its type answers, as in .NET

#### Scenario: A record that is IEquatable of a string

- **WHEN** a record is `IEquatable<string>`, and a program hands it a record of its own type through `T : IEquatable<U>`
- **THEN** their members are compared, as in .NET

#### Scenario: A class and its base

- **WHEN** a class is `IEquatable<Plain>` and `IEquatable<Derived>`, and a program hands it a `Derived` held as one
- **THEN** its `Equals(Derived)` answers, as in .NET

#### Scenario: A base that answers for the classes derived from it

- **WHEN** `Figure` is `IEquatable<Figure>`, `IEquatable<Round>` and `IEquatable<Boxy>`, both derived from it, and a program hands it a `Round`
- **THEN** its `Equals(Round)` answers, as in .NET

#### Scenario: A test that names a class whose base reaches the one that asks

- **WHEN** a page enters by `Aspect`, whose module reaches `Badge`, and `Badge` is `IEquatable<Disc>` and `IEquatable<int>`, where `Disc` derives from `Aspect`
- **THEN** the page loads, and `Badge` answers a `Disc` by its `Equals(Disc)`

#### Scenario: Two forms of one generic type

- **WHEN** a class is `IEquatable<Slot<int>>`, `IEquatable<Slot<string>>` and `IEquatable<int>`, and generic code hands it a `Slot<string>`
- **THEN** its `Equals(object)` answers, and neither method is handed the other's value
