## ADDED Requirements

### Requirement: A helper that takes any value names no type

A helper of the runtime that takes a value of any type, the formatter, `ICollection<T>.Add`, the guards of an argument, a
`Convert` of an `object`, an unboxing and the hydration of a field with no spec, SHALL ask the value for what depends on its
type, and SHALL import, directly or through another module, neither the decimal, nor the dates, nor the sorted collections. What it answers SHALL be what .NET
answers for the type the value has.

#### Scenario: The formatter's imports

- **WHEN** the set's metafile is read
- **THEN** no static path goes from one of these helpers to the module of a decimal, of a date or of a sorted collection, and the
  build's test names the modules on one that does

#### Scenario: A value held as an object

- **WHEN** a page writes `$"{value:d}"` of a field typed `object` that holds a `DateOnly`, in a culture
- **THEN** the text is the one .NET writes for a `DateOnly` in that culture

#### Scenario: A value of the wrong type

- **WHEN** a page unboxes an `object` that holds a `DateTime` as an `int`
- **THEN** the exception says `Unable to cast object of type 'System.DateTime' to type 'System.Int32'.`
