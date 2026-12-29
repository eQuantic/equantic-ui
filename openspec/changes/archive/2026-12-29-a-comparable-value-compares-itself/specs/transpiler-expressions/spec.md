## ADDED Requirements

### Requirement: A generic type's conversion is one member of its class

An implicit or an explicit conversion a generic type of the app's declares SHALL be called by the name its class has it under, the
declared one, whatever type the call closes the type over, in generic code and out of it, in a type written inside a generic one, and
where one type declares several.

#### Scenario: From the type parameter

- **WHEN** `Top<int> top = 9;` runs, `Top<T>` declaring an implicit operator from `T`
- **THEN** `top` holds 9, as in .NET; it threw, having asked the class for a conversion from `int`

#### Scenario: To a text

- **WHEN** `(string)top` runs over a `Top<string>` that holds `a`, `Top<T>` declaring an explicit operator to `T`
- **THEN** it answers `a`, as in .NET; it was the text of the class's own JavaScript
