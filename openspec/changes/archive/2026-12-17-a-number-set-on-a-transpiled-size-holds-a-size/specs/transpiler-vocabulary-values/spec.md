## ADDED Requirements

### Requirement: A number converted to a size is the size .NET holds, wherever it lands

The build SHALL call a vocabulary conversion from a number (`SizeValue`'s and `TileLength`'s) wherever its value lands
in code eqc writes, so that the browser holds the size .NET holds, and SHALL pass the number through only where it is
handed to the construction of a type whose twin is written by hand, an argument of its constructor or a member its
initializer or a `with` assigns, where the twin normalizes it itself.

#### Scenario: A local

- **WHEN** a component's browser-side code evaluates `SizeValue s = 300; return s.Kind;`
- **THEN** it answers `Fixed`, as in .NET

#### Scenario: A parameter of a local function

- **WHEN** it evaluates `float Of(SizeValue s) => s.Value; return Of(120);`
- **THEN** it answers `120`, as in .NET

#### Scenario: A length

- **WHEN** it evaluates `TileLength t = 30; return t.IsAuto;`
- **THEN** it answers `false`, as in .NET

#### Scenario: A copy made with a new size

- **WHEN** it evaluates `return (new BoxStyle() with { Width = 120 }).Width.Kind;`
- **THEN** it answers `Fixed`, as in .NET, the copy built as a new twin that normalizes the number

#### Scenario: A node twin's own member

- **WHEN** it evaluates `return new BoxStyle { Width = 120 }.Width.Kind;`
- **THEN** it answers `Fixed`, as in .NET, the number handed to the twin as it is
