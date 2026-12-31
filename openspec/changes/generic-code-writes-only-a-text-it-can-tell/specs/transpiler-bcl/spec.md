## MODIFIED Requirements

### Requirement: A value held as an interface or a type parameter writes its text as the value does

A value whose static type is `object`, `dynamic`, an interface or a type parameter SHALL write the text .NET writes for the value it holds:
a number or a date in the culture in force, a type of the app's by its own `ToString`, a tuple, a pair and an anonymous object by their
members, each as its own type writes it, an array, a list, a dictionary, a set and a delegate by the full name of its type, and a value the
browser holds as data by its record's text. It SHALL be that text by `ToString()`, an interpolation, a concatenation, `string.Join`,
`string.Concat`, `string.Format`, a `StringBuilder` and `Convert.ToString`, and as a member of a record, a tuple or a list of objects.

A value SHALL be told its text where C# converts it, the left of a `??`, an `as`, a pattern, a tuple's element and the part of a deconstruction
among them, and where code generic over its type, compiled from source, takes it as an argument, by `in` too, or as what a field or a property
of a `T` is given. What it is told SHALL be no part of the value: its equality, its hash, its keys, its JSON and a
copy of it SHALL be as they were.

A collection held as an interface of a collection's SHALL be told where it goes into a member of a record, a tuple, a pair or an
anonymous object, whose text writes it, and where a record's own public property answers it. A collection expression that goes there SHALL be
told the type C# makes for its interface: a list where it can be added to, an array for no elements, and the read-only class the C# compiler
writes for any other. What C# makes of the values a `params` of an interface lists is told nothing.
Held so anywhere else, and wherever nothing told it, it SHALL write `System.Collections.IEnumerable`, the same on every page, and never its
items. A collection class of the app's own SHALL write its own `ToString`. An array told its text SHALL keep its size: an `Add` through an
`IList<T>` or an `ICollection<T>` SHALL be refused as .NET refuses it.

Generic code whose text the browser cannot tell SHALL be refused where it is closed ("Generic code writes only a text it can tell").

A tuple or a pair that goes into an `object` with a member, a float, a char or a list in it, whose items are in boxes there, SHALL write the
text its type says all the same, and one a cast to a type parameter gives out of its box SHALL keep that text. An item C# held as an
`object` before SHALL write itself. An element of a sequence handed over as an `object` SHALL write the text of its type.

#### Scenario: A number behind an interface on a pt-BR page

- **WHEN** `IFormattable x = 1.5; return $"{x}";` runs on a pt-BR page
- **THEN** it answers `1,5`, as .NET does; it answered `1.5`

#### Scenario: A tuple, an array and a list held as an object

- **WHEN** `object o = (0.1f, "b"); return o + "a";` runs, and the same over `new int[2]` and `new List<int> { 1 }`
- **THEN** they answer `(0.1, b)a`, `System.Int32[]a` and ``System.Collections.Generic.List`1[System.Int32]a``, as .NET does; they answered
  `0.10000000149011612,ba`, `0,0a` and `1a`

#### Scenario: A record's members typed as interfaces

- **WHEN** `new Named(new List<int> { 1 }, new[] { "a" }).ToString()` runs over `record Named(IReadOnlyList<int> Items, IEnumerable<string> Others)`
- **THEN** it answers ``Named { Items = System.Collections.Generic.List`1[System.Int32], Others = System.String[] }``, as .NET does; it answered
  `Named { Items = 1, Others = a }`

#### Scenario: A collection expression in a record

- **WHEN** `new Named([], ["a", "b"]).ToString()` runs over `record Named(IReadOnlyList<int> Items, IEnumerable<string> Others)`
- **THEN** it answers ``Named { Items = System.Int32[], Others = <>z__ReadOnlyArray`1[System.String] }``, as .NET does

#### Scenario: A conversion the source does not write

- **WHEN** `List<int>? list = [1]; object other = "none"; object o = list ?? other; return $"{o}";` runs, and the same over `list as object` and
  `list is object o`
- **THEN** each answers ``System.Collections.Generic.List`1[System.Int32]``, as .NET does; they answered `(1)`

#### Scenario: A lambda held as an object

- **WHEN** `object o = () => 1; return $"{o}";` runs
- **THEN** it answers ``System.Func`1[System.Int32]``, as .NET does; it answered `() => 1`

#### Scenario: A record's computed member

- **WHEN** a record declares `public IReadOnlyList<int> Ids => _ids;` over a `List<int>` and its text is written
- **THEN** it writes ``Ids = System.Collections.Generic.List`1[System.Int32]``, as .NET does

#### Scenario: An array in a record's list

- **WHEN** `new Sized(new int[1]).Xs.Add(2)` runs over `record Sized(IList<int> Xs)`
- **THEN** it throws `NotSupportedException`, as .NET does, and the record writes `Sized { Xs = System.Int32[] }`

#### Scenario: A collection held as an interface outside a record

- **WHEN** `IReadOnlyList<int> xs = new List<int> { 1, 2 }; return "a" + xs;` runs
- **THEN** it answers `aSystem.Collections.IEnumerable` in the browser, where .NET names the list's type; it answered `a1,2`

#### Scenario: A generic body

- **WHEN** `(1, 0.1f).Show()` runs over `static string Show<T>(this T value) => $"<{value}>"`, and `new Boxed<int[]>(new[] { 1 }).ToString()` over `record Boxed<T>(T Value)`
- **THEN** they answer `<(1, 0.1)>` and `Boxed { Value = System.Int32[] }`, as .NET does

#### Scenario: A variable lent to a generic body

- **WHEN** `Swap(ref a, ref b)` runs over `static void Swap<T>(ref T a, ref T b)` and two arrays, and `Read(in t)` over
  `static string Read<T>(in T value) => "" + value` and a `(1, 0.1f)`
- **THEN** the two arrays change places, and the second answers `(1, 0.1)`, as in .NET

#### Scenario: A tuple whose items are in boxes

- **WHEN** `object o = ('a', Tone.Cool, new List<int> { 1 }); return o + "";` runs, and `(object, int) t = (Tone.Cool, 1); object p = t; return p + "";`
- **THEN** they answer ``(a, Cool, System.Collections.Generic.List`1[System.Int32])`` and `(Cool, 1)`, as in .NET

#### Scenario: A tuple out of its box as a type parameter

- **WHEN** `static T Get<T>(object o) => (T)o;` is handed a `(1, 0.1f)`, and a method generic over its type adds what it answers to a text
- **THEN** the text is `(1, 0.1)`, as in .NET

#### Scenario: Two values told their text

- **WHEN** `object a = (1, 2); object b = (1, 2);` are compared and hashed
- **THEN** they are equal with one hash, as in .NET, and two lists held so are not

## ADDED Requirements

### Requirement: Generic code writes only a text it can tell

Generic code that writes a value of its type parameter as text, itself or through generic code it hands the parameter to, SHALL fail the build
with EQ2004 where it is closed over a type whose text nothing tells there: an enum, a float or a JSON value wherever it is written, and an
array, a list, a delegate, an anonymous object, a value held as data or a tuple with such an item where what is written is what a function
answered, a sequence holds, a lambda was handed or a variable lent by reference holds. Such a value SHALL count as one nothing told wherever
other generic code hands it on: to a function that hands it back, and to a constructor, a method, a property or a base that keeps it in an
object. So SHALL one that a method called by its name alone is handed, `xs.Select(Show)`. The values a `params` lists SHALL count as handed one
by one, a loop's, an index's and those LINQ hands a lambda among them, and what a pattern names, `value is { } some`, SHALL be what it matched.
A float written by a constant format that fixes its digits, in an interpolation, a `ToString` or a composite format, SHALL be written. The
message SHALL name the type and the parameter, and say to hand the text or to take a `Func<T, string>` beside the value.

Generic code that takes such a function and writes the value itself only where none was handed SHALL take any type where one is handed, to it
or to the object that hands it on.

A member that runs only where code names it SHALL be asked there, in an object initializer and a pattern too, one C# calls without a name (`Add`, `GetEnumerator`, `Deconstruct`) where the
type is made, and a `ToString` where a text is written, so a type that writes its `T` in one that is named takes any type as long as nothing
calls it. Generic code that hands a value on, compares it, counts it or keeps it SHALL take any
type, and one that writes it SHALL take every type whose value says its own text.

The text C# writes for a record of the app's closed over an enum, a float or a JSON value SHALL be the one .NET writes, where the static type
names the record: by `ToString()`, in a text, inside another record and held as an `object`. Where a class of the app's derives from the record
closed over the same type it SHALL fail the build with EQ2004, and so SHALL a record that holds one of its own kind. One held as an interface of
the app's SHALL keep the text its type writes for it, and one held as a base or an interface that says nothing of its type parameter, whose text
nothing keeps, SHALL fail the build where the text is written, or where it goes into an `object`, and nowhere else.

A local `dynamic` that is given an enum's member or a float SHALL fail the build with EQ2004 where it is written as text, by a call C# binds at
run time too, `d.ToString()` or `Console.WriteLine(d)`.

#### Scenario: An enum's member through a type parameter

- **WHEN** a component calls `Show(Tone.Cold)` or `Show(0.1f)` over `static string Show<T>(T value) => $"<{value}>";`
- **THEN** the build fails with EQ2004 at the call, naming the type; the page wrote `<cold>` and `<0.10000000149011612>`

#### Scenario: What a function answers

- **WHEN** a component calls `Of(() => new List<int> { 1 })` over `static string Of<T>(Func<T> f) => "" + f();`
- **THEN** the build fails with EQ2004 at the call, and `Show(new List<int> { 1 })`, which hands the list as a value, answers as .NET does

#### Scenario: What an object keeps

- **WHEN** `static string By<T>(Func<T> f) { var slot = new Slot<T>(); slot.Set(f()); return slot.Text(); }` is closed over `List<int>`, and
  `Slot<T>.Text()` writes what `Set` keeps
- **THEN** the build fails with EQ2004 where `By` is called, and `new Slot<List<int>>()` handed a list by code that knows the type answers as
  .NET does as long as no generic code hands a `Slot<T>` what nothing told

#### Scenario: A record held as its base

- **WHEN** a component hands `new Changed<Tone>(Tone.Cold)` to `void Publish(Message one)` over `record Changed<T>(T Value) : Message;`
- **THEN** it builds, and `$"{message}"` over a `Message` fails the build with EQ2004, naming the `Changed<Tone>` it may be

#### Scenario: A function handed beside the value

- **WHEN** a component calls `Label(Tone.Cold, tone => "cold")` over
  `static string Label<T>(T value, Func<T, string>? text = null) => text is null ? $"{value}" : text(value);`
- **THEN** it builds and answers `cold`, and `Label(Tone.Cold)` fails the build with EQ2004

#### Scenario: A record closed over an enum

- **WHEN** `new Boxed<Tone>(Tone.Cold).ToString()` runs over `record Boxed<T>(T Value);`
- **THEN** it answers `Boxed { Value = Cold }`, as .NET does; it answered `Boxed { Value = cold }`

#### Scenario: Generic code that writes nothing

- **WHEN** a component calls `Count(new[] { 0.1f })` over `static int Count<T>(IEnumerable<T> all) => all.Count();`
- **THEN** it builds, and answers 1

#### Scenario: A dynamic that holds a float

- **WHEN** a component writes `dynamic d = 0.1f; var text = d + "a";`
- **THEN** the build fails with EQ2004 at the sum
