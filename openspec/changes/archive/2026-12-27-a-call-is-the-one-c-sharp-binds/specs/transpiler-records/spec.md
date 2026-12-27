## ADDED Requirements

### Requirement: What a generic method writes by reference knows its closed type

A generic record or struct that generic code writes in an `out` or in a `ref` SHALL carry the closed type its caller's variable
has, as the one it answers does: in a local, an element, a member, a parameter handed on, a delegate's and a deconstruction's part.

#### Scenario: An out

- **WHEN** `Give(1, out var box)` runs over `void Give<T>(T value, out Box<T> box)`, which writes `new Box<T>(value)`
- **THEN** `box` never equals a `Box<double>` that holds 1, and equals a `Box<int>` that does

#### Scenario: A part of a deconstruction

- **WHEN** `var (a, b) = new Two<int>(1)` runs over an app's `Deconstruct(out Box<T> a, out int b)`
- **THEN** `a` never equals a `Box<double>` that holds 1
