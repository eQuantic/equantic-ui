## ADDED Requirements

### Requirement: A vocabulary struct's zero is .NET's

A vocabulary struct SHALL have in the browser the zero .NET gives it, every member at its own type's zero, wherever C# makes
one: a `default` of the type or a `default` literal, an array's element, a field or a property nothing set, an optional
parameter left out whose default is the struct's, and `new T()` where the struct declares no constructor without parameters.
A struct a page may hold SHALL NOT be without one: the suite reads the structs from the vocabulary, executes the zero of
each on both sides, and fails naming one whose twin has none, unless the type stays on the server (`[ServerOnly]`).

#### Scenario: A default's member

- **WHEN** a component's browser-side code evaluates `default(TypeStyle).Size`
- **THEN** it answers 0, as in .NET, where the read threw

#### Scenario: A struct whose constructor has defaults of its own

- **WHEN** it evaluates `new Transform2D().ScaleX` and `new Transform2D(3).ScaleX`
- **THEN** they answer 0 and 1, as in .NET, where the first answered 1

#### Scenario: An array's element

- **WHEN** it evaluates `new Transform2D[2][0].ScaleX`
- **THEN** it answers 0, as in .NET, where the read threw

#### Scenario: An initializer over the zero

- **WHEN** it evaluates `new Transform2D { TranslateX = 3 }.ScaleX`
- **THEN** it answers 0, as in .NET

#### Scenario: A struct with an initializer of its own

- **WHEN** it evaluates `default(BoxStyle).BorderSides` and `new BoxStyle().BorderSides`
- **THEN** they answer `None` and `All`, as in .NET

#### Scenario: An argument left out

- **WHEN** it evaluates `new Box().Style.BorderSides`, whose constructor declares `BoxStyle style = default`
- **THEN** it answers `None`, as in .NET, where it answered `All`

#### Scenario: A value that arrives from the server

- **WHEN** a page's state holds a `SizeValue` of 44 and a component of it draws with `SizeValue.Hug`
- **THEN** the state's value is 44 and `SizeValue.Hug` still hugs: a value is built on a zero of its own

#### Scenario: A struct added with no zero

- **WHEN** a public struct is added to the vocabulary and its twin has no `$zero()`
- **THEN** the conformance suite fails, naming the struct

### Requirement: A vocabulary record's text is .NET's

The text of a vocabulary record SHALL be in the browser the text .NET writes for it, from `ToString()`, an interpolation
hole, a concatenation, a composite format, `string.Join` or a delegate of `ToString`, whether the type is known where it is
written or the value is held as an `object`, and inside the text of another record, the app's own included. A record the
browser holds as plain data (`Color`, `Curve`, `FrameTick`) SHALL write it where its type is known, and its text held as an
`object` is #2992. Its members SHALL be the ones .NET prints, in its order, the derived ones among them, and a number SHALL
be written in the page's culture, inside a format asked for in the invariant culture too. A list held by a record SHALL be
written by the name of an array of its elements. A value a service of the browser hands a page SHALL write it as one the
page built does. The suite SHALL read the records from the vocabulary, execute the text of each on both sides, and fail
naming one whose twin writes another.

#### Scenario: A point

- **WHEN** a component's browser-side code evaluates `new Point(1, 2.5f).ToString()`, `$"{new Point(1, 2.5f)}"` and, over an
  `object p` that holds the point, `"" + p`
- **THEN** each is `Point { X = 1, Y = 2.5 }`, as in .NET, where each was `[object Object]`

#### Scenario: A record that prints what it derives

- **WHEN** it evaluates `EdgeInsets.All(3).ToString()`
- **THEN** the text ends with the `Horizontal` and the `Vertical` .NET prints

#### Scenario: A flags enum in a record

- **WHEN** it evaluates `new KeyChord("a", KeyModifiers.Command | KeyModifiers.Shift).ToString()`
- **THEN** it is `KeyChord { Key = a, Modifiers = Shift, Command }`, as in .NET

#### Scenario: Inside a record of the app's own

- **WHEN** an app declares `public record Pin(string Name, Point At)` and evaluates `new Pin("a", new Point(1, 2.5f)).ToString()`
- **THEN** it is `Pin { Name = a, At = Point { X = 1, Y = 2.5 } }`, as in .NET

#### Scenario: Another culture

- **WHEN** the page's culture is `pt-BR` and it evaluates `new Point(1, 2.5f).ToString()`
- **THEN** it is `Point { X = 1, Y = 2,5 }`, as in .NET

#### Scenario: A record inside a format in the invariant culture

- **WHEN** the page's culture is `pt-BR` and it evaluates
  `string.Format(CultureInfo.InvariantCulture, "{0} {1}", new Point(1, 2.5f), 1.5)`
- **THEN** it is `Point { X = 1, Y = 2,5 } 1.5`, as in .NET, which hands the format's culture to a value that takes one

#### Scenario: What a service answers

- **WHEN** a page with no connection evaluates `$"{network.Current}"` over its `INetworkStatus`
- **THEN** it is `NetworkState { Online = False, Kind = None }`, as in .NET, where it was `[object Object]`

#### Scenario: A record added whose twin says nothing

- **WHEN** a public record is added to the vocabulary and its twin is not registered with its text
- **THEN** the suite fails, naming the record
