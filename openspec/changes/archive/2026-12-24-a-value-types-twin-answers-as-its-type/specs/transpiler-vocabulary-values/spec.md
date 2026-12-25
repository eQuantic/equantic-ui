# transpiler-vocabulary-values Delta

## ADDED Requirements

### Requirement: Every member of a vocabulary type is on its twin, in its shape

Every public member of a vocabulary type whose twin is written by hand SHALL be on that twin, instance and static,
inherited members included, in the shape C# gives it: a value where C# reads a property or a field, a function where C#
calls a method, and SHALL answer in the browser what it answers in .NET. A member no page has a use for SHALL be marked
`[ServerOnly]`, so that the build refuses the read (EQ2010). A member C# never holds null SHALL hold C#'s default until
something sets it. The type check of the runtime SHALL fail on a member a twin lacks, holds in another shape, or may leave
undefined where C# never holds null, naming it. The members SHALL be derived from the vocabulary, never listed.

#### Scenario: A box's insets added up

- **WHEN** a component's browser-side code evaluates `new EdgeInsets(0.1f, 0.2f, 0.7f, 0.4f).Horizontal`
- **THEN** it answers the single .NET adds, where it read `undefined`

#### Scenario: A transform's fractions resolved

- **WHEN** it evaluates `Transform2D.FractionalTranslate(0.1f, 0.7f).Resolved(33.3f, 7.7f).TranslateX`
- **THEN** it answers what .NET answers, where the call threw

#### Scenario: A row walked as a row

- **WHEN** it runs `foreach (var child in new Row { new Text("a"), new Text("b") })`
- **THEN** the loop runs twice, as in .NET, where the row was no iterable

#### Scenario: A member nothing set

- **WHEN** it reads `new BoxStyle().Width.Kind`, `new Text("a").GridSpan` and `new BoxStyle().Cursor`
- **THEN** they answer `Hug`, 0 and `Default`, where the first read threw and the others were `undefined`

#### Scenario: A photograph a person picked

- **WHEN** a component calls `ToDataUri()` on what `IPhotoLibrary.PickImageAsync` answered
- **THEN** it answers the image's data URI, where the call threw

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

#### Scenario: A type no module the check reads declares

- **WHEN** a public type is added to the vocabulary with no twin, or its twin is written where the check does not look
- **THEN** a test fails, naming the type, unless it is listed with the reason the browser owes none

### Requirement: What an initializer sets on a value is laid over the value its constructor built

An object initializer on a record or a struct of the vocabulary whose twin is built from its constructor's arguments
SHALL set each member after the constructor ran on the arguments the call wrote, as C# does, whatever the members and
however many arguments the call left out.

#### Scenario: Three round corners and a square one

- **WHEN** a component's browser-side code evaluates `new CornerRadii(20) { TopLeft = 0 }`
- **THEN** `TopLeft` is 0 and the other three are 20, where `TopLeft` was 20 and `TopRight` was an object

#### Scenario: A member the constructor also takes

- **WHEN** it evaluates `new Size(20, 20) { Width = 100 }`
- **THEN** the width is 100 and the height 20, where the width was 20

### Requirement: A vocabulary type refuses an argument with .NET's exception

A twin SHALL refuse every argument its C# type refuses, and no other, with the exception .NET throws: the same type, the
same parameter's name, an actual value where .NET's has one, and the same message, whether the argument came through a
constructor, an object initializer, a `with` expression or a static method. An argument SHALL be refused though an object
initializer sets the same member after it, since C# runs the constructor first.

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

#### Scenario: A copy that breaks the rule

- **WHEN** it evaluates `new GridPattern(10, ink) with { Cell = 0 }`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where the copy was made

#### Scenario: An argument the initializer replaces

- **WHEN** it evaluates `new Spacer(0) { Flex = 2 }`
- **THEN** it throws, as in .NET, where the spacer was built with the 2

#### Scenario: A type that refused nothing

- **WHEN** it evaluates `new Spinner(18)`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where a spinner of 18 was drawn after hydration
