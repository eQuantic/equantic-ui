## MODIFIED Requirements

### Requirement: A vocabulary type refuses an argument with .NET's exception

A twin SHALL refuse every argument its C# type refuses, and no other, with the exception .NET throws: the same type, the
same parameter's name, an actual value where .NET's has one, and the same message, whether the argument came through a
constructor, an object initializer, a `with` expression or a static method. An argument SHALL be refused though an object
initializer sets the same member after it, since C# runs the constructor first.

#### Scenario: A size below zero

- **WHEN** a component's browser-side code catches `ArgumentException` around `new Icon(Icons.Search, -0.5f)`
- **THEN** the clause takes it, as in .NET, where a `RangeError` went past it

#### Scenario: A value the exception states

- **WHEN** it catches `ArgumentOutOfRangeException` around `new Flexible(child, 1, -20.5f)`
- **THEN** `ParamName` is `basis`, `ActualValue` is `-20.5`, and the message is .NET's, its last line
  `Actual value was -20.5.`

#### Scenario: A null where a value is needed

- **WHEN** it evaluates `new LayoutId(null, child)`
- **THEN** it throws `ArgumentNullException` naming `id`, as in .NET, where the node was built

#### Scenario: A copy that breaks the rule

- **WHEN** it evaluates `new GridPattern(10, ink) with { Cell = 0 }`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where the copy was made

#### Scenario: An argument the initializer replaces

- **WHEN** it evaluates `new Text("a", headingLevel: 9) { HeadingLevel = 2 }`
- **THEN** it throws, as in .NET, where the text was built with the 2

#### Scenario: A type that refused nothing

- **WHEN** it evaluates `new Spinner(-1)`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where a spinner was built
