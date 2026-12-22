## ADDED Requirements

### Requirement: An enum value the twin types any is read as its number under the runtime's type check

A cast to a number of an enum value whose twin's type is `any` (a BCL enum such as `System.DayOfWeek`, which the runtime has no union type for), the cast back, and the value's hash SHALL pass the runtime's strict `tsc`, and SHALL answer what .NET answers. Where the module is TypeScript, the table the value is read from SHALL be typed as one any key indexes; where it is JavaScript, it SHALL be written as before.

#### Scenario: A nullable day read as its number

- **WHEN** a type the runtime transpiles holds `DayOfWeek? First` and reads `First is { } day ? (int)day : 1`
- **THEN** its TypeScript twin passes the strict `tsc`, and for `DayOfWeek.Monday` the value is 1, as .NET answers

#### Scenario: A number read back as a day, and a day's hash

- **WHEN** the same type reads `(DayOfWeek)number` and `day.GetHashCode()`
- **THEN** its twin passes the strict `tsc`, the day for 1 is Monday, and the hash is the hash of 1, as .NET's `Enum.GetHashCode` answers

#### Scenario: A module written as JavaScript

- **WHEN** the same cast is written into a module with no type annotations
- **THEN** the table is written as `(({ 'sunday': 0, … })[day] ?? day)`, with no `as`
