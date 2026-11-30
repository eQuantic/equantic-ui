## ADDED Requirements

### Requirement: A primary constructor's parameter a method reads is held, however the method reads it

A class's or a struct's primary-constructor parameter that a method, an accessor or a lambda reads SHALL be held by each instance of its twin, whether the read is in a statement, in a local's initializer or in a lambda's body, and the member SHALL answer what .NET answers. A parameter read only by the initializers of the type's properties and fields SHALL stay the constructor's, held by nothing.

#### Scenario: A parameter read only in a local's initializer

- **WHEN** `class Columns(int count) { public int Width(int total) { var each = total / count; return each; } }` is built with 4 and asked for `Width(100)`
- **THEN** the twin answers 25, as .NET does, where it read `this.count` as undefined

#### Scenario: A parameter read in a local's initializer and in a lambda

- **WHEN** `class Tiles(int gap)` reads `gap` in a loop over a local array and in a lambda a local holds, and `new Tiles(5).Span(3)` is asked
- **THEN** the twin answers 15, as .NET does

#### Scenario: A parameter read by a property's initializer and a local's

- **WHEN** `class Sized2(int side) { public int Size { get; } = side; public int Twice() { var t = side * 2; return t; } }` is built with 7
- **THEN** `Size` is 7 and `Twice()` is 14, as .NET answers
