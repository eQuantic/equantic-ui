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

An enum member and a float held as a type parameter or a `dynamic`, and what a function answers, a sequence holds or a variable lent by `ref`
holds as a type parameter, are outside this (#3365).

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

#### Scenario: Two values told their text

- **WHEN** `object a = (1, 2); object b = (1, 2);` are compared and hashed
- **THEN** they are equal with one hash, as in .NET, and two lists held so are not
