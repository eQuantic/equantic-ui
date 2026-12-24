# transpiler-vocabulary-values Delta

## ADDED Requirements

### Requirement: Every member of a vocabulary type is on its twin, in its shape

Every public member of a vocabulary type whose twin is written by hand SHALL be on that twin, instance and static,
inherited members included, in the shape C# gives it: a value where C# reads a property or a field, a function where C#
calls a method, and SHALL answer in the browser what it answers in .NET. A member no page has a use for SHALL be marked
`[ServerOnly]`, so that the build refuses the read (EQ2010). The type check of the runtime SHALL fail on a member a twin
lacks or holds in another shape, naming it. The members SHALL be derived from the vocabulary, never listed.

#### Scenario: A box's insets added up

- **WHEN** a component's browser-side code evaluates `new EdgeInsets(0.1f, 0.2f, 0.7f, 0.4f).Horizontal`
- **THEN** it answers the single .NET adds, where it read `undefined`

#### Scenario: A transform's fractions resolved

- **WHEN** it evaluates `Transform2D.FractionalTranslate(0.1f, 0.7f).Resolved(33.3f, 7.7f).TranslateX`
- **THEN** it answers what .NET answers, where the call threw

#### Scenario: A row walked as a row

- **WHEN** it runs `foreach (var child in new Row { new Text("a"), new Text("b") })`
- **THEN** the loop runs twice, as in .NET, where the row was no iterable

#### Scenario: A member added to a vocabulary type

- **WHEN** a public property is added to a vocabulary type, the generated module is written again and the twin is left as
  it was
- **THEN** the runtime's type check fails, naming the member

#### Scenario: A field mirrored as a method

- **WHEN** a twin declares `none()` where C# has the static field `VectorPaint.None`
- **THEN** the runtime's type check fails, naming `none`

#### Scenario: A member of the host's

- **WHEN** a component calls `ArtworkPattern.SizeIn`
- **THEN** the build fails with EQ2010, naming it

### Requirement: A vocabulary type refuses an argument with .NET's exception

A twin SHALL refuse every argument its C# type refuses, and no other, with the exception .NET throws: the same type, the
same parameter's name, an actual value where .NET's has one, and the same message, whether the argument came through a
constructor, an object initializer or a static method.

#### Scenario: A size off the scale

- **WHEN** a component's browser-side code catches `ArgumentException` around `new Icon(Icons.Search, 18.5f)`
- **THEN** the clause takes it, as in .NET, where a `RangeError` went past it

#### Scenario: A value the exception states

- **WHEN** it catches `ArgumentOutOfRangeException` around `new Flexible(child, 1, -20.5f)`
- **THEN** `ParamName` is `Basis`, `ActualValue` is `-20.5`, and the message is .NET's, its last line
  `Actual value was -20.5.`

#### Scenario: A null where a value is needed

- **WHEN** it evaluates `new LayoutId(null, child)`
- **THEN** it throws `ArgumentNullException` naming `id`, as in .NET, where the node was built

#### Scenario: A type that refused nothing

- **WHEN** it evaluates `new Spinner(18)`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where a spinner of 18 was drawn after hydration
