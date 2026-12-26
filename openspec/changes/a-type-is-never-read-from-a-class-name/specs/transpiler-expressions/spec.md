# transpiler-expressions

## MODIFIED Requirements

### Requirement: A call through IEquatable of another type reaches the method it binds

A call through `IEquatable<U>` in generic code SHALL reach the `Equals` the contract binds for the other value's type, where a class implements the interface for several types, its own among them. The class SHALL carry the test of each of its types, as `x is T` writes it, the narrower first, and the type no value tells SHALL be the one taken when no other matches.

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
