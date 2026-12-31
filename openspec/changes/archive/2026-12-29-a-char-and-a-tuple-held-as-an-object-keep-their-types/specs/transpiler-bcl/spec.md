# transpiler-bcl

## MODIFIED Requirements

### Requirement: Object.Equals and an inherited Equals answer as .NET's

`object.Equals(a, b)`, `Object.Equals(a, b)`, `System.Object.Equals(a, b)` and bare `Equals(a, b)` SHALL
answer what .NET's `object.Equals(object, object)` answers: true when both are null or the same
reference, false when one is null, and otherwise the first parameter's own `Equals(object)`, whatever the
second operand is and in whichever order the call names the two, evaluating both arguments as written, and
SHALL find a value whose type refuses every other (a number, a char, a bool, an enum, a tuple, a struct
that does not override `Equals`, a string, an anonymous object) unequal to one whose type is known to be
another, a byte and an int or a char and a string included. An instance `Equals(object)` inherited from
`object` SHALL answer as .NET's: by reference for an array, a list, a `StringBuilder` and a class that
does not override `Equals`, through the override where one exists, and on an `object` receiver by what
the value turns out to be, a tuple held as `object` compared by its elements. Where either value's type
before C# boxed it is an array, a list or a class that does not override `Equals`, the comparison SHALL be
by reference or through the other value's own override. A char, a float and an enum's member held as `object`, alone or
in a tuple, SHALL equal a value of their own type alone, and a list in such a tuple itself alone. Calling `Equals` or `ToString` on a null reference
receiver (a record, a plain class, an interface, a `string` or an `object`, a method group included)
SHALL throw `NullReferenceException` after evaluating any argument, while an interpolation hole and a
concatenation of null write nothing.

#### Scenario: Static object.Equals across values, nulls and types

- **WHEN** `object.Equals(1, 1)`, `Object.Equals(null, null)`, `System.Object.Equals("a", null)`,
  `object.Equals(new P(1), new P(1))`, `object.Equals((byte)1, 1)`, `object.Equals('a', "a")`,
  `object.Equals((1, 2), new[] { 1, 2 })` and bare `Equals("x", "x")` run
- **THEN** they answer true, true, false, true, false, false, false and true, as in .NET; the browser
  threw `object is not defined` or `Object.equals is not a function`

#### Scenario: The first parameter's Equals decides

- **WHEN** `object.Equals(objB: "x", objA: m)` and `object.Equals(any, (1, 2))` run over an instance `m`
  of a class whose `Equals(object)` accepts `"x"` and an instance `any` of one whose `Equals(object)`
  answers true
- **THEN** they answer true and true, as in .NET, `"x"` evaluated before `m`; the browser asked the
  string's equality and the tuple's

#### Scenario: Inherited Equals on a class, a StringBuilder and a list

- **WHEN** `c1.Equals(c1)`, `c1.Equals(c2)`, `sb.Equals(sb)`, `l1.Equals((object)l2)`,
  `object.Equals(l1, l2)` and `o.Equals(l2)` run over `var c1 = new C(); var c2 = new C(); var sb = new StringBuilder("a");`
  and `var l1 = new List<int> { 1 }; var l2 = new List<int> { 1 }; object o = l1;`
- **THEN** they answer true, false, true, false, false and false, as in .NET; the browser refused
  `StringBuilder.Equals`, threw `c1.equals is not a function`, and compared the two lists by their items

#### Scenario: A tuple held as object

- **WHEN** `new HashSet<object> { (1, 2) }.Contains((1, 2))`, `new object[] { (1, 2), (1, 2) }.Distinct().Count()`
  and `a.Equals(b)` run over `object a = (1, 2), b = (1, 2);`
- **THEN** they answer true, 1 and true, as in .NET

#### Scenario: A list inside a tuple held as object

- **WHEN** `a.Equals(b)`, `a.Equals((1, list))` and `new HashSet<object> { (1, list), (1, same) }.Count` run over
  `var list = new List<int> { 1 }; var same = new List<int> { 1 }; object a = (1, list), b = (1, same);`
- **THEN** they answer false, true and 2, as in .NET, since a list is equal to itself alone; the browser compared the two lists by
  their items

#### Scenario: Equals and ToString on a null record or class instance

- **WHEN** `p.Equals(null)`, `p.Equals(Step())`, `p.ToString()`, `c.ToString()`, `s.ToString()` and
  `o.ToString()` run over `P? p = null; C? c = null; string? s = null; object? o = null;`
- **THEN** each throws `NullReferenceException`, `Step()` running before `p.Equals(Step())` throws, while
  `$"{p}{c}{s}{o}"` and `"" + p + c` answer `""`, as in .NET; the browser answered false, `"null"` and `""`

### Requirement: Convert to an integer rounds and checks as the overload C# bound does

`Convert.To<integer>` of a value that is not text SHALL answer what the overload C# bound answers: a double
or a float rounded half to even, a decimal by `decimal.Round`, a char as its code unit, a bool as 1 or 0, an
integer as itself, each inside the target's range or refused with .NET's OverflowException in its words, a
`long` or a `ulong` target held as a BigInt. An `object`, a nullable and an enum, which C# boxes for the
`object` overload, SHALL be read by what they hold when the call runs: a null as 0, a text as the type's
`Parse` reads it in the culture the call names, a number as the type it holds. `Convert.ToDouble`, `ToSingle`,
`ToBoolean` and `ToChar` of an `object` SHALL read it the same way. A char held in an `object` SHALL be read as the char it is:
its code into an integer, and refused with .NET's InvalidCastException into a real number, a bool and a date.

#### Scenario: Out of range

- **WHEN** `Convert.ToByte(300)` runs
- **THEN** it throws "Value was either too large or too small for an unsigned byte.", as .NET does; it
  answered 300

#### Scenario: A narrow width of a double

- **WHEN** `Convert.ToInt16(1e10)` runs
- **THEN** it throws "Value was either too large or too small for an Int32.", as .NET does, whose overload
  goes through `ToInt32(double)`

#### Scenario: A long

- **WHEN** `Convert.ToInt64(2.5) + 1L` runs
- **THEN** it answers 3, as .NET does; it threw a TypeError for mixing a number with a BigInt

#### Scenario: A decimal and a char

- **WHEN** `Convert.ToInt32(3.5m)` and `Convert.ToInt32('A')` run
- **THEN** they answer 4 and 65, as .NET does; they answered the Decimal 3.5 and the text "A"

#### Scenario: A text held in an object

- **WHEN** `object o = "1,5"; Convert.ToInt32(o, CultureInfo.InvariantCulture)` runs
- **THEN** it throws "The input string '1,5' was not in a correct format.", as .NET does

### Requirement: A primitive's Equals answers by its own type

`Equals` on `bool`, `char`, every integer width, `float`, `double` and `decimal`, typed or taking `object`, SHALL build, and `Equals(object)` SHALL be true only for an equal value of the receiver's own type, with both values evaluated, the receiver first. The other value's type SHALL be read from the bound tree before C# boxed it. A `double` and a `float` SHALL find NaN equal to NaN. A value already held as `object` SHALL compare by what it holds, where an int and a double of one value cannot be told apart. A char held so is no text.

#### Scenario: A value of another type

- **WHEN** a program evaluates `1.Equals((object)1.0)`, `'a'.Equals((object)"a")` or `1.Equals((object)1L)`
- **THEN** the answer is False, as in .NET

#### Scenario: Every primitive builds

- **WHEN** a program evaluates `((byte)1).Equals((object)(byte)1)`, `1m.Equals((object)1m)` or `double.NaN.Equals((object)double.NaN)`
- **THEN** the build succeeds and the answer is True, as in .NET

#### Scenario: Both values are evaluated

- **WHEN** a program evaluates `A().Equals((object)B())`, where `A` returns an int and `B` a double
- **THEN** `A` runs, then `B`, and the answer is False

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
