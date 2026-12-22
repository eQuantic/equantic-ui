# Spec delta

## ADDED Requirements

### Requirement: An empty nullable's GetValueOrDefault is its type's zero

`GetValueOrDefault()` with no argument, over a nullable that holds nothing, SHALL answer the default of the value's type as
the `default` keyword answers it, for every type the browser has a zero of, and a new value each time for a struct that is
not readonly.

#### Scenario: A date, an identifier and a character

- **WHEN** `d.GetValueOrDefault().Year` runs over an empty `DateTime? d`, `g.GetValueOrDefault() == Guid.Empty` over an
  empty `Guid? g`, and `(int)c.GetValueOrDefault()` over an empty `char? c`
- **THEN** they answer 1, true and 0, as in .NET, where the browser threw or answered null

#### Scenario: A struct

- **WHEN** `s.GetValueOrDefault().Row` runs over an empty nullable of `struct Spot { public int Row; }`
- **THEN** it answers 0

#### Scenario: A type parameter

- **WHEN** `x.GetValueOrDefault()` runs over an empty `T? x` in a method generic over a struct `T`, called with an `int`, and
  1 is added to the answer
- **THEN** the sum is 1, though the method is not told what `T` is
