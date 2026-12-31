# transpiler-vocabulary-values Specification

## Purpose
What a member of a vocabulary value type does in the browser, where the runtime ships the type's
twin and eqc only calls it: every member a component can use answers what it answers in .NET.

## Requirements

### Requirement: An instance member of a value the browser holds as data answers as in .NET

A call of a public instance method on a vocabulary value type the browser holds as plain data
SHALL answer in the browser what it answers in .NET, for every such method the type declares except
`GetHashCode`, which no type lowers yet (#519), and the build SHALL NOT emit the call as a method of
the value.

#### Scenario: WithOpacity

- **WHEN** a component's browser-side code evaluates `Color.FromRgb(0xF8, 0x71, 0x71).WithOpacity(0.8f)`
- **THEN** the result's channels are `R = 248, G = 113, B = 113, A = 204`, as in .NET

#### Scenario: MidpointWith

- **WHEN** it evaluates `Color.FromRgb(0, 0, 0).MidpointWith(Color.White)`
- **THEN** the result's channels are `R = 128, G = 128, B = 128, A = 255`, as in .NET

#### Scenario: Every method of every such type

- **WHEN** the coverage suite enumerates the public instance methods and properties of every
  vocabulary value type the browser holds as plain data, `GetHashCode` excepted
- **THEN** each one is executed on both sides, and the browser's answer equals .NET's

### Requirement: The text of a value the browser holds as data is .NET's

The text of such a value, from `ToString()`, an interpolation hole or a concatenation, SHALL be
the text .NET writes for it, held as its own type, as an `object` or an interface, in a list or a tuple of objects, and by code of the app's
that takes it as a type parameter.

#### Scenario: ToString and an interpolation hole

- **WHEN** a component's browser-side code evaluates `Color.FromRgba(1, 2, 3, 4).ToString()` and
  `$"{Color.FromRgba(1, 2, 3, 4)}"`
- **THEN** both are `Color { R = 1, G = 2, B = 3, A = 4 }`

#### Scenario: Held as an object

- **WHEN** it evaluates `object o = Color.White;` and writes `"" + o`, `o.ToString()`, `string.Join("|", new object[] { o })` and `new List<object> { o }[0]`
- **THEN** each is `Color { R = 255, G = 255, B = 255, A = 255 }`, as in .NET; they were `[object Object]`

### Requirement: Only the vocabulary's type is the vocabulary's

A construction SHALL be lowered as a vocabulary value type's only when it constructs that type, by
symbol. An app's own type that shares the name SHALL be built as the app's type.

#### Scenario: The vocabulary's Color

- **WHEN** a component evaluates `new Color(1, 2, 3, 4)` with `eQuantic.UI.Primitives.Color` in scope
- **THEN** the value's channels are `R = 1, G = 2, B = 3, A = 4`, and its members answer as in the
  scenarios above

#### Scenario: An app's own Color

- **WHEN** an app declares `public sealed record Color(string Name, int Hue, int Light)` in its own
  namespace and a component evaluates `new Color("brand", 10, 50).Name`
- **THEN** the answer is `brand`, from the app's own record

### Requirement: A TypeStyle scales as .NET scales it

`TypeStyle.ScaledSize`, `TypeStyle.ScaledLineHeight` and `TypeStyle.ScaledTracking` SHALL answer in
the browser what they answer in .NET, in single precision, for each way a style states its growth:
the platform's own size with the line box and the tracking at the style's ratio, a linear growth
whose factor is never read under 0.5 nor over the scaling's ceiling, and the straight line between
two stops. Neither side SHALL round an answer to a step. `TypeScaling`, `TypeStop` and `TypeScale`
SHALL be values a component builds and reads in the browser as it does in .NET, each refusing what
.NET refuses, in the same words.

#### Scenario: A style of 13 on 16.5, scaled

- **WHEN** a `TypeStyle` of size 13 and line height 16.5 that grows by `TypeScaling.Linear(1, 1.3f)` is scaled by `TypeScale.Proportional` of 0.2, 1.15, 1.237 and 3
- **THEN** its size is 6.5, 14.95, 16.081 and 16.9, and its line height 8.25, 18.975, 20.4105 and 21.45, each the single .NET answers

#### Scenario: A table of stops, scaled

- **WHEN** a component evaluates `TypeScaling.Stops(new(0.5f, 10, 12), new(1, 16, 20), new(2, 24, 28))` on a style of 16 on 20, at factors of 0.75, 1 and 1.5
- **THEN** the size is 13, 16 and 20, and the line height 16, 20 and 24, on both sides

#### Scenario: A theme's record that holds a table of stops

- **WHEN** a theme carries a record whose style of 13.6 on 16.4 grows by `TypeScaling.Stops(new(14f / 17, 11.2f, 14.1f), new(1, 13.6f, 16.4f), new(53f / 17, 43.3f, 50.2f))`, and the browser reads the record
- **THEN** each number of the table is the single .NET holds, and the scaling equals one built in the browser from the same stops

#### Scenario: A style a component builds

- **WHEN** a component builds `new TypeStyle(13, 18, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f))` and reads `Scaling.Kind`, `Scaling.Growth` and `Scaling.Ceiling`
- **THEN** it reads `Linear`, 1 and 1.3 in the browser, as in .NET

### Requirement: A curve is the record C# reads, wherever the browser holds one

A `Curve` in browser-side code SHALL be the record's data, `{ x1, y1, x2, y2 }`, each point the
single C# holds, whether it is a preset, a motion role's curve, a transition's easing, a curve a
component makes or a curve a page's state carries. Its points, equality, text, copy and
deconstruction SHALL answer as they do in .NET, and a transition's easing SHALL write the same
`cubic-bezier()` on the server and in the browser.

#### Scenario: A preset's point

- **WHEN** a component's browser-side code evaluates `Curve.Standard.X1`
- **THEN** it answers `0.2`, as in .NET, where it read `undefined`

#### Scenario: A motion role's curve

- **WHEN** it evaluates `Motion.Press.Curve.X1`
- **THEN** it answers `0.2`, as in .NET

#### Scenario: A curve a component makes

- **WHEN** it evaluates `new Curve(0.2f, 0.9f, 0.3f, 1.25f).Y2`
- **THEN** it answers `1.25`, where the construction threw "is not a constructor"

#### Scenario: A preset equals the same curve made in code

- **WHEN** it evaluates `new Curve(0.2f, 0f, 0f, 1f) == Curve.Standard`
- **THEN** it answers `true`, as in .NET

#### Scenario: The text

- **WHEN** it evaluates `Curve.Standard.ToString()` and `$"{Curve.Accelerate}"`
- **THEN** they are `Curve { X1 = 0.2, Y1 = 0, X2 = 0, Y2 = 1 }` and
  `Curve { X1 = 0.3, Y1 = 0, X2 = 1, Y2 = 1 }`, as in .NET

#### Scenario: A transition's easing

- **WHEN** a box's style is `new TransitionSpec(StyleChannels.Opacity, 150) { Easing = new Curve(0.2f, 0.9f, 0.3f, 1.25f) }`
- **THEN** the server and the browser both write `opacity 150ms cubic-bezier(0.2, 0.9, 0.3, 1.25)`

#### Scenario: A curve in a page's state

- **WHEN** a page holds a `Curve` field that crosses in its hydration payload
- **THEN** the payload's spec describes it by its four single members and names no class to build
  it on

### Requirement: An extension whose home stays on the host fails the build

A call or a method group of an extension method whose home, or the method itself, is `[ServerOnly]`
SHALL fail the build with EQ2010 on whatever receiver it is reached, and SHALL name no import of the
home. The value it is reached on SHALL still cross.

#### Scenario: The curve's evaluator on its receiver

- **WHEN** a component evaluates `Curve.Standard.Ease(0.5f)`
- **THEN** the build fails with EQ2010 naming `CurveEvaluator.Ease`, where it built and threw in the
  browser

#### Scenario: A delegate of the evaluator

- **WHEN** a component makes `Func<Curve, float, float> ease = CurveEvaluator.Ease`
- **THEN** the build fails with EQ2010

#### Scenario: Another host-only home on a value that crosses

- **WHEN** a component evaluates `new Text("hi").Resolve(theme)`, an extension of `EffectiveTypeStyle`
- **THEN** the build fails with EQ2010

#### Scenario: The curve still crosses

- **WHEN** a component reads `Curve.Standard.X1` or makes `new Curve(0.2f, 0.9f, 0.3f, 1.25f)`
- **THEN** the build reports nothing: only the evaluator stays on the host

### Requirement: A record member of a value the browser holds as data is the delegate its call is

`Equals`, `ToString` and `GetHashCode` of a vocabulary value type the browser holds as plain data,
made into a delegate, SHALL answer what their calls answer, through the helpers the calls use, on a
`Color` as on a `Curve`. The delegate SHALL read its receiver once, when it is made, as C# copies the
receiver into the delegate.

#### Scenario: Equals as a delegate

- **WHEN** a component's browser-side code makes `Func<Curve, bool> same = Curve.Standard.Equals` and
  calls `same(new Curve(0.2f, 0f, 0f, 1f))`
- **THEN** it answers `true`, as in .NET, where making the delegate threw

#### Scenario: ToString as a delegate

- **WHEN** it makes `Func<string> text = Color.FromRgba(1, 2, 3, 4).ToString` and calls it
- **THEN** it answers `Color { R = 1, G = 2, B = 3, A = 4 }`, as in .NET, where it answered
  `[object Object]`

#### Scenario: A curve's text as a delegate keeps its singles

- **WHEN** it makes `Func<string> text = Curve.Standard.ToString` and calls it
- **THEN** it answers `Curve { X1 = 0.2, Y1 = 0, X2 = 0, Y2 = 1 }`, as in .NET

#### Scenario: The receiver is read once

- **WHEN** it makes `Func<string> text = Make().ToString`, where `Make` counts its runs, and calls the
  delegate twice
- **THEN** `Make` has run once, as in .NET

#### Scenario: The value the delegate was made with

- **WHEN** it makes `Func<string> text = c.ToString` over a local `c` holding `Curve.Standard`, assigns
  `Curve.Decelerate` to `c`, and calls the delegate
- **THEN** it answers the standard curve's text, as in .NET

### Requirement: A size handed as a number is the size the node holds in the browser

A node twin SHALL normalize every size it is handed as a number through `SizeValue.from`, as C#'s implicit conversion
from a number makes it a fixed size, so that the node the browser holds has the size the node .NET holds has, and a
realizer reading it lowers the same element on both sides.

#### Scenario: A canvas sized in dp

- **WHEN** a component builds `Canvas(draw, width: 96, height: 96)`
- **THEN** the browser's node holds a fixed size of 96 by 96, and lowers to an `<svg>` with the `viewBox` and the shapes
  the server wrote, drawn at once

#### Scenario: A canvas whose initializer names its size

- **WHEN** a component builds `new Canvas(draw) { Width = 96, Height = 48 }`
- **THEN** the browser's node holds a fixed size of 96 by 48

#### Scenario: Its page hydrates

- **WHEN** a page with such a canvas is the first document, rendered by the server
- **THEN** the client's build adopts the server's markup with no difference

### Requirement: Every member a number crosses into as itself is held to the value C# made

Every public constructor parameter and every settable property of the vocabulary whose type is the target of a
conversion from a number marked `[ConversionPassesThrough]` SHALL be proven by a case of the runtime that builds its
twin as eqc emits it and holds the value the twin keeps to the value C#'s conversion makes. The members SHALL be derived
from the vocabulary, never listed, so that a member added later fails the guard until its case exists.

#### Scenario: A member without its case

- **WHEN** the vocabulary gains a node whose `Width` is a `SizeValue`, and `size-seams.spec.ts` has no case named for it
- **THEN** `SizeSeamsTests` fails, naming that member

#### Scenario: A twin that keeps the number

- **WHEN** a twin holds a number it was handed where C# holds a `SizeValue`
- **THEN** the member's case in `size-seams.spec.ts` fails

#### Scenario: A box capped at zero

- **WHEN** a component builds `new BoxStyle { MaxWidth = 0 }`
- **THEN** the browser's style holds a fixed size of zero, and lowers to `max-width: 0`, as the server's realizer
  writes it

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

### Requirement: A value the browser measures reaches C# as .NET holds it

Where C# declares a `float`, or a value of the vocabulary with a `float` inside it, what the runtime hands C# code SHALL
be the nearest single to what the browser measured. It holds for what a node's callback takes, for what an interface of the
vocabulary hands whoever subscribes to it, and for what the runtime tells a model of the shared library.

#### Scenario: A frame's delta

- **WHEN** a component subscribed to `IFrameTicker` hears two frames whose times are 0.1 ms apart
- **THEN** the second tick's `DeltaMs` is `0.1f`

#### Scenario: A pointer over the code

- **WHEN** a mouse rests on a code editor and presses it at a point 0.1 px from its corner on each axis
- **THEN** the editor's model is told of a hover and of a press at `new Point(0.1f, 0.1f)`

#### Scenario: A finger that pans a table

- **WHEN** a finger pans a table from a point 0.1 px from its corner
- **THEN** each place the table's scroll is told of is a `Point` of singles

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

#### Scenario: A size below zero

- **WHEN** a component's browser-side code catches `ArgumentException` around `new Icon(Icons.Search, -0.5f)`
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

- **WHEN** it evaluates `new Spinner(-1)`
- **THEN** it throws the `ArgumentOutOfRangeException` .NET throws, where a spinner was built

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
