# Spec delta

## ADDED Requirements

### Requirement: A value held as an object crosses with what it is

Where the type of a member says nothing of the value it holds, the server SHALL write what the value is beside it, and the browser SHALL
hold what boxing that value there makes: its text, a type test, `Equals` and a cast to its type SHALL answer what they answer in .NET.
Those members are the ones declared `object`, `ValueType`, `Enum`, or one of .NET's interfaces for any value (`IComparable`,
`IComparable<T>`, `IEquatable<T>`, `IFormattable`, `ISpanFormattable`, `IUtf8SpanFormattable`, `IConvertible`, `ICloneable`), and, in a generic
component, the ones its definition declares by a type parameter of its own, themselves or inside a list, a dictionary, a tuple or a member of
an object. It holds in a page's state, in a Server Action's answer and in a topic's payload, and it goes from the server to the browser alone.

The value SHALL stand in `{ "$held": <what it is>, "value": <the value> }`. A text, a bool, an integer of 32 bits or fewer, a double a JSON
number holds, a null, and a `Uri` and a `Version`, which the browser holds as their text, SHALL cross bare. A list, an array, a
tuple, a pair and an anonymous object SHALL say what each value they hold is. What prints the name of its class in .NET, a list, an array
or an `ExpandoObject`, SHALL say that name beside the value, `"text"`, where every type in it is .NET's, and an anonymous object the names
its members have in C#, so each writes the text it writes there. The browser SHALL read such a mark only where a member is
held so, and what a visitor typed SHALL always be inside one, whatever its own members are called.

The name of a type SHALL reach the browser only where it is one of .NET's own values or a type the component's own code names: one it
casts a held value to, tests one for, or puts in such a member, its `PrefetchAsync` and its Server Actions included. eqc SHALL write that
list for each component beside the bundle. A value of any other type SHALL NOT be written: its member SHALL stay out of the page, or its
action SHALL fail, and the log SHALL name the member and the type, which no response SHALL carry. A value the component's code puts in such a
member that the browser has nothing to build from, a stream, a function, a type marked `[ServerOnly]`, SHALL fail the build with EQ2027.

#### Scenario: A pair, a long, a date and a decimal

- **WHEN** a page's `PrefetchAsync` fills four members declared `object?` with `new KeyValuePair<string, int>("a", 1)`, `9007199254740993L`,
  `new DateOnly(2026, 12, 31)` and `2.50m`
- **THEN** `((KeyValuePair<string, int>)_pair).Key` is `a`, `(long)_long + 1` is `9007199254740994`, `((DateOnly)_date).AddDays(1).Year` is
  `2027` and `(decimal)_price * 2` is `5.00`, in a page that is loaded and in one a link leads to

#### Scenario: A value the page only shows

- **WHEN** a member declared `object?` holds `Status.InProgress` and the page writes `$"{_status}"`
- **THEN** the browser writes `InProgress`, as the server did

#### Scenario: The text of what holds other values

- **WHEN** two members declared `object?` hold `new List<long> { 1 }` and `new { Name = "n" }`, and the page writes each
- **THEN** the browser writes ``System.Collections.Generic.List`1[System.Int64]`` and `{ Name = n }`, as the server did

#### Scenario: What a visitor typed is called as the mark is

- **WHEN** a member declared `object?` holds a `Dictionary<string, object>` with the keys `$held` and `value`
- **THEN** the browser holds a dictionary of those two keys

#### Scenario: A type parameter

- **WHEN** a page composes a `Feed<Dog>`, whose loaded field is declared `T`, and writes that field
- **THEN** the browser writes the text of the `Dog`

#### Scenario: A type no code of the page names

- **WHEN** a service hands a page an `object` that is a `Sealed`, a record of the app's the page's code does not name, and the page holds it
- **THEN** the page is served without that member, the log names the member and `Sealed`, and neither the document nor the state a navigation
  is answered with holds that name

#### Scenario: A topic of objects

- **WHEN** a record of the app's is published to a `ServerTopic<object>`, which any page may listen to
- **THEN** publishing it throws, and the message says to declare the topic by the type

#### Scenario: A stream in a member declared object

- **WHEN** a page's `PrefetchAsync` writes `_file = File.OpenRead("a.txt")`, where `_file` is declared `object?`
- **THEN** the build fails with EQ2027

## MODIFIED Requirements

### Requirement: A value held in any of these positions crosses whole

Whatever the browser makes of it, the server SHALL write every public member of a value, and of what the value holds, in
each of these positions: inside a class or a package's type, in a shape the browser holds as no class of its own, and where the value's
own type is not the one declared. Under an `object`, or a type parameter of a generic component's own, the value crosses with what it is
beside it ("A value held as an object crosses with what it is"), and the browser rebuilds it by that.
A member the app keeps from the wire SHALL stay out of it whichever way the value is written.

#### Scenario: The same record in a plain class

- **WHEN** a page holds a `List<GridRow>` in one field and a class whose member is a `GridRow` in another
- **THEN** the list's rows cross without `total`, the class's row crosses with it, and the page reads the same total from
  both

#### Scenario: Held as object

- **WHEN** a page's field declared `object` holds a `GridRow`
- **THEN** the row crosses with its type beside it and without its `total`, which the browser's row computes

#### Scenario: A derived record in a field of its base

- **WHEN** a page's field declared `Shape` holds a `Circle`, a record derived from it that computes `Area`
- **THEN** `area` crosses

#### Scenario: A row held by a generic component

- **WHEN** a page composes a `Feed<GridRow>`, whose loaded field is declared `T`
- **THEN** the row crosses with its type beside it, and the component reads its `total` in the browser

#### Scenario: A member the app hides

- **WHEN** a modifier on the wire's options leaves a record's `Notes` out, and a Server Action answers that record
- **THEN** its response holds no `notes`
