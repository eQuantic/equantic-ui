# transpiler-expressions Specification

## Purpose
How eqc translates a C# expression, pattern or local into the JavaScript twin: the answer the twin
gives is the one .NET gives, and plain JavaScript holds nothing of TypeScript.

## Requirements

### Requirement: An extended property pattern reads each member of its path

An extended property pattern (`{ A.B: pattern }`) SHALL be translated as the nested pattern
`{ A: { B: pattern } }`: each member of the path named as a member access names it, and a member
that is null before the last SHALL make the pattern answer false.

#### Scenario: A count through a member

- **WHEN** `new Bag(new List<int> { 1, 2 }, null) switch { { Items.Count: > 1 } => 1, _ => 0 }` runs
- **THEN** it answers 1, as .NET does

#### Scenario: A null on the path

- **WHEN** `new Bag(new List<int> { 1 }, null) switch { { Corner.X: 0 } => 1, _ => 0 }` runs
- **THEN** it answers 0, as .NET does, and nothing throws

### Requirement: A string crosses whole

Every string the transpiler writes from a C# value SHALL be the value .NET holds, code unit for code
unit, in a module that parses and can be written as UTF-8: a string literal, a char literal, an
interpolated string's text, a `const` inlined where it is read, an interpolation's format, the
default a named argument skips, a resource lookup's id and key, and `nameof`. A line break, a
surrogate that is not half of a pair, a control, a format character, U+2028 and U+2029 SHALL be
written as escapes, and a well-formed surrogate pair SHALL stay one code point.

#### Scenario: A default holding a line break

- **WHEN** `record Sep(string Joined = "a" + "\n", char Line = '\n', string Plain = "\r\n")` is
  constructed without arguments and its three members are concatenated
- **THEN** the answer is `a`, a line feed, a line feed, a carriage return and a line feed, as .NET
  gives it

#### Scenario: A lone surrogate in a string literal

- **WHEN** `return (int)char.GetUnicodeCategory("x\uD83D", 1);` runs
- **THEN** it answers 16 (Surrogate), as .NET does, where the module holding the literal could not
  be written and the build stopped with EQ0001

#### Scenario: A pair between two lone halves

- **WHEN** `var s = "\uD83D\uD83D\uDE00\uDE00";` is read with `char.IsSurrogatePair(s, 1)`,
  `char.IsSurrogatePair(s, 0)` and `char.ConvertToUtf32(s[1], s[2])`
- **THEN** the answers are true, false and 128512, as .NET gives them

#### Scenario: A format with quoted text

- **WHEN** `$"{new DateTime(2026, 10, 3):dd 'de' MMMM}"` runs under the invariant culture
- **THEN** it answers `03 de October`, as .NET does, where Bun refused the module

#### Scenario: A skipped default holding a quote

- **WHEN** `string Join(string a = "it's", char c = ',', int b = 0) => a + c + b;` is called as
  `Join(b: 1)`
- **THEN** it answers `it's,1`, as .NET does, where the call closed the default's quotes

### Requirement: Plain JavaScript carries no annotation

A module eqc writes without type annotations, as the design host asks, SHALL hold no TypeScript
syntax, a local's declared type and a component's constructor parameters included.

#### Scenario: A local that starts null

- **WHEN** `string? label = null;` is compiled with type annotations off
- **THEN** it is written `let label = null;`, and with them on `let label: string | null = null;`

#### Scenario: A component that takes its parameters through its constructor

- **WHEN** `Tally(string tag, int size = 2, params int[] items)`, a component, is compiled with type
  annotations off
- **THEN** its twin's constructor is written `constructor(tag, size = 2, items, props)`, bun loads the
  module, and `new Tally("t")` reads an empty `items` as .NET does; with them on it is written
  `constructor(tag?: any, size: any = 2, items?: any, props?: any)`

### Requirement: A char literal is its value

A char literal SHALL cross as the character C# reads, whichever escape spells it, and `nameof` SHALL
answer the name C# answers, not the identifier's spelling.

#### Scenario: The escapes only C# has

- **WHEN** `var s = "\a\e"; return s[0] == '\a' && s[1] == '\e';` runs
- **THEN** it answers true, as .NET does, where `'\a'` and `'\e'` were `'a'` and `'e'` to JavaScript

#### Scenario: A hexadecimal escape of any length

- **WHEN** `return "A" + '\x041' + '\U00000041';` runs
- **THEN** it answers `AAA`, as .NET does, where `'\x041'` was two characters

#### Scenario: Every spelling of a code unit

- **WHEN** each of `'\a'`, `'\e'`, `'\x7'`, `'\x007'`, `'\x0041'`, `'\0'`, `' '` and `'A'` runs alone as
  `var s = "" + <literal>; return s.Length + ":" + (int)s[0];`
- **THEN** each answers a length of 1 and the code .NET reads, `7`, `27`, `7`, `7`, `65`, `0`, `32` and `65`,
  where JavaScript read the token text of `'\x7'` as a syntax error, of `'\x007'` as two characters and of
  `'\x0041'` as three

#### Scenario: nameof of a verbatim identifier

- **WHEN** `var @class = 1; return nameof(@class);` runs
- **THEN** it answers `class`, as .NET does, where the twin answered `@class`

### Requirement: A raw interpolated string keeps its braces

A raw interpolated string's braces SHALL be its text unless as many of them as the string has
dollars open a hole; only a regular or a verbatim interpolated string SHALL read a doubled brace as
one brace.

#### Scenario: Three dollars and two braces

- **WHEN** `var n = 1; return $$$"""a{{b}}c{{{n}}}""";` runs
- **THEN** it answers `a{{b}}c1`, as .NET does, where the twin answered `a{b}c1`

#### Scenario: A regular interpolated string's doubled brace

- **WHEN** `var n = 1; return $"{{a}}{n}";` runs
- **THEN** it answers `{a}1`, as .NET does

### Requirement: A literal with no JavaScript spelling is refused

A literal that JavaScript has no spelling for SHALL fail the build with EQ1004 at the literal,
and SHALL NOT be written into the module as C#.

#### Scenario: A UTF-8 literal

- **WHEN** a component reads `"ab"u8.Length`
- **THEN** the build fails with EQ1004 naming the literal, where Bun met `"ab"u8.length` in the
  module and reported a syntax error against no C# line

### Requirement: An expression the transpiler lowers runs where C# runs it

A C# expression the transpiler lowers through a construct of its own SHALL run where C# runs it: once,
in C#'s order, and in the function C# runs it in, so that an `await` in it is the enclosing method's.
`checked(…)` and `unchecked(…)` SHALL be their operand, each operation in it settled under the bound
tree's context; a `throw` expression's exception, `Trim`'s characters and receiver, and
`Enumerable.Range`'s and `Repeat`'s arguments SHALL be passed as arguments, never held in a function
the transpiler writes around them. `Trim` of no characters SHALL trim white space, and `Range` and
`Repeat` SHALL refuse a negative count with an `ArgumentOutOfRangeException`, as .NET does.

#### Scenario: An await in checked

- **WHEN** `async Task<int> F() { await Task.Yield(); return 1; } return checked(await F() + 1);` runs
- **THEN** it answers 2, as .NET does, where the module did not parse

#### Scenario: An await in a throw expression

- **WHEN** `string s = null; try { return s ?? throw new InvalidOperationException(await M()); } catch (InvalidOperationException e) { return e.Message; }` runs, `M` answering `m` after a yield
- **THEN** it answers `m`, as .NET does

#### Scenario: An await among Trim's characters

- **WHEN** `return "xxaxx".Trim(await C());` runs, `C` answering `'x'` after a yield
- **THEN** it answers `a`, as .NET does

#### Scenario: Range's start evaluated once

- **WHEN** `var calls = 0; int Start() { calls++; return 1; } var r = string.Join(",", Enumerable.Range(Start(), 3)); return r + ":" + calls;` runs
- **THEN** it answers `1,2,3:1`, as .NET does, where `Start` ran three times and the answer was `1,3,5:3`

#### Scenario: Repeat's element evaluated once

- **WHEN** `var xs = Enumerable.Repeat(new List<int>(), 3).ToList(); return object.ReferenceEquals(xs[0], xs[1]);` runs
- **THEN** it answers true, as .NET does, where the three lists were three

### Requirement: A type pattern tests the type

A type pattern with nothing bound (`o is int`, `int => …`, `case int:`, either side of `or` and
`and`) SHALL test the value's type as a declaration pattern does, read off the type's symbol: a
string, a bool, a long as a BigInt, an integral type as a whole number, a real as a number, and a
decimal and the dates as the runtime's classes. A nullable type (`o is int?`, `o as Tone?`) SHALL be tested as the
type of its value. A `List<T>` SHALL be tested as a JavaScript array, so it is not told from a list of another type, from an
array or from a value tuple held as `object`, which are JavaScript arrays too. An array SHALL be tested so where the type
the value is held as says what its elements are (`IEnumerable<int>` asked for `int[]`), and is not told from a list there;
over any other value (an `object`, an `IEnumerable<object>` asked for `string[]`) the test SHALL be refused with EQ2004,
since no array in the browser says what it holds. A class of .NET's the
browser holds as an object of the runtime's (the dictionaries, the sets, `Queue`, `Stack`, `LinkedList` and its node, a `StringBuilder`, a
`CancellationToken`, its source and its registration) SHALL be tested by the .NET type the value says it is, its type arguments
left out, with no import of the class. A `Lookup<TKey, TElement>` SHALL be tested as a JavaScript array where the value is held as the
`ILookup<TKey, TElement>` it implements, since the browser holds a lookup as the array of its groups. `VisualNode` SHALL be tested as a node of the vocabulary or a component, which the runtime
holds as classes that share no base, and any other class or struct of the vocabulary (a brush, a size, a style) by its class,
unless the browser holds it as its data. A value already held as the type SHALL be tested for null alone. Any other type, one no
value in the browser says it is (`Uri`, `Guid`, `Enum`, `Array`, a delegate, a tuple, a `Task`), SHALL be refused with EQ2004 at
the line of the C#, and SHALL never be answered as a null check. A type test against a type parameter (`x is T`, `x as T`,
a type pattern `T t`, a `catch (T e)`) SHALL be refused with EQ2016, which names the parameter, since the browser
carries no type arguments at run time, and SHALL never be answered as a null check.

#### Scenario: A long among ints

- **WHEN** browser-side code asks `o is int or long` of an `object` holding `5L`
- **THEN** the answer is `true`, as in .NET

#### Scenario: A switch over types

- **WHEN** a switch statement over an `object` holding `5` has `case long:` and then `case int:`
- **THEN** the `int` section runs, as in .NET

#### Scenario: A test against a type parameter is refused

- **WHEN** a generic class's method tests `value is T`, `value as T` or a switch arm `T made`
- **THEN** the build fails with EQ2016, naming `T`, once per test

#### Scenario: A test against a class still compiles

- **WHEN** the same class's method tests `value is Shape`, where `Shape` is a class
- **THEN** no EQ2016 is reported

#### Scenario: A nullable type is its value's

- **WHEN** browser-side code asks `o is int?` and `o as Tone?` of an `object` holding `"x"`
- **THEN** the first is false and the second null, as in .NET; both took any value that is not null

#### Scenario: A list

- **WHEN** browser-side code asks `o is List<int>` of an `object` holding `"x"`
- **THEN** the answer is `false`, as in .NET; it was true for any value that is not null

#### Scenario: An array

- **WHEN** browser-side code asks `o is int[]` and `o as int[]` of an `IEnumerable<int>` holding `new[] { 1, 2 }` and of one holding a `HashSet<int>`
- **THEN** the first is true and gives the array, and the second false and null, as in .NET; the build refused both

#### Scenario: An array held as object

- **WHEN** browser-side code writes `o switch { string[] => "texts", int[] => "numbers", _ => "other" }` over an `object`
- **THEN** the build fails with EQ2004, naming the array type, since the first arm would take every array

#### Scenario: A class of .NET's

- **WHEN** browser-side code asks `o is StringBuilder` and `o is Dictionary<string, int>` of an `object` holding `"x"`, and `o as StringBuilder` of one holding `1`
- **THEN** the first two are false and the third null, as in .NET; each took any value that is not null

#### Scenario: A lookup

- **WHEN** browser-side code asks `made is Lookup<string, int>` of an `ILookup<string, int>` holding what `ToLookup` made, and of one holding a class of the app's
- **THEN** the first is true and the second false, as in .NET; the same test of an `object` fails the build with EQ2004

#### Scenario: Any node

- **WHEN** browser-side code asks `o is VisualNode` of an `object` holding a component of the app's, a `Text` and `"x"`
- **THEN** the answers are `true`, `true` and `false`, as in .NET; the third was true

#### Scenario: Which brush it is

- **WHEN** browser-side code asks `brush is DrawingPattern` and `brush is Pattern` of a `Brush` holding a `GridPattern`
- **THEN** the answers are `false` and `true`, as in .NET; the first was true

#### Scenario: The arms of a switch over .NET's classes

- **WHEN** a switch over an `object` holding a `Queue<int>` has an arm for `Stack<int>` and then one for `Queue<int>`
- **THEN** the second arm runs, as in .NET

#### Scenario: A type no value says it is

- **WHEN** browser-side code asks `o is Uri`, `o is Guid`, `o as Action` or `o is Task` of an `object`
- **THEN** the build fails with EQ2004, naming the type, at that line

#### Scenario: A value held as the type

- **WHEN** browser-side code asks `id is Guid` of a `Guid?` and `go is Action` of an `Action?`
- **THEN** it builds, and the answer is whether the value is there, as in .NET

### Requirement: A named constant in an is test compares with its value

`x is C`, where `C` binds as a constant (a `const` field or an enum member), and a constant pattern
in any other spelling (`x is 1.5m`, `case Limits.Max:`) SHALL test `x` against the constant's value
through one rule: a null constant SHALL match any absence, a decimal and a NaN SHALL compare by value,
and any other constant SHALL compare as its literal, an enum member as the value the browser holds for
it and a long as a BigInt.

#### Scenario: A const

- **WHEN** browser-side code asks `x is Limits.Max` of `x = 3`, where `Limits.Max` is the const `10`
- **THEN** the answer is `false`, as in .NET

#### Scenario: A long, a decimal and a NaN

- **WHEN** browser-side code asks `x is Limits.Five` of `long x = 5`, `o is Limits.Rate` of an
  `object` holding `1.5m`, and `d is double.NaN` of `double d = double.NaN`
- **THEN** each answer is `true`, as in .NET

### Requirement: A long constant is a long

A `long` or `ulong` constant SHALL cross as the BigInt every long is in the browser, whatever its size.

#### Scenario: A constant in arithmetic

- **WHEN** browser-side code computes `t.Ticks / TimeSpan.TicksPerDay` for a two-day `TimeSpan`
- **THEN** it answers `2`, as in .NET

### Requirement: A char type test asks for one code unit

`o is char` SHALL be true only for a string of one UTF-16 code unit, the browser's value of a char.

#### Scenario: A string is no char

- **WHEN** a switch over an `object` holding `"hello"` has a `char` arm before a `string` arm
- **THEN** the `string` arm is taken, as in .NET

### Requirement: A null-conditional call evaluates as C# does, an awaited argument included

A null-conditional access (`a?.M(x)`, `a?[i]`, and a chain behind one) SHALL evaluate its receiver
once and SHALL answer null when the receiver is null, without evaluating the rest of the chain or
its arguments. An argument that awaits SHALL be awaited in the method it is written in, only when
the receiver is not null, so a method that meets a null receiver goes on without suspending, and
the call's own answer SHALL NOT be awaited: a task it returns stays a task. This SHALL hold whatever
the receiver is (a local, a parameter, `this`, a call, an element, a property, or a guard in the
tail of another), in a statement, in a loop a label names and in a lambda, every call of which
SHALL keep its own receiver.

#### Scenario: An awaited argument behind a string

- **WHEN** `string s = "abc";` runs `var r = s?.StartsWith(await Needle(), StringComparison.Ordinal);`,
  where `Needle` counts its calls and answers `"a"`
- **THEN** `r` is true and `Needle` was called once

#### Scenario: An awaited argument behind a null receiver

- **WHEN** `string s = null;` runs the same line
- **THEN** `r` is null and `Needle` was never called

#### Scenario: A null receiver does not suspend the method

- **WHEN** an async method runs `var r = s?.StartsWith(await Needle(), StringComparison.Ordinal);`
  and then sets `finished = true`, with `s` null, and its caller reads `finished` before awaiting it
- **THEN** the caller reads true

#### Scenario: A receiver that is not a local

- **WHEN** a method runs `var r = Get()?.StartsWith(await Needle(), StringComparison.Ordinal);`,
  where `Get` counts its calls and answers `"abc"` and `Needle` counts its calls and answers `"a"`
- **THEN** it builds, `r` is true, and `Get` and `Needle` were each called once

#### Scenario: An awaited argument behind a call that answers null

- **WHEN** `Get` answers null in the same line
- **THEN** `r` is null, `Get` was called once and `Needle` never

#### Scenario: A guard in the tail of another

- **WHEN** a method returns `Get()?.Replace((await Inner())?.Trim() ?? "q", "x")`, where `Get`
  answers `"abc"` and `Inner` answers `" b "`
- **THEN** it returns `"axc"`

#### Scenario: A lambda run three times at once

- **WHEN** `Func<int, Task<string>> f = async i => arr[i]?.Replace(await Echo("b"), "x");` runs
  `f(0)`, `f(1)` and `f(2)` under `Task.WhenAll`, with `arr` holding `"abc"`, `"bcd"` and null
- **THEN** the answers are `"axc"`, `"xcd"` and null

#### Scenario: A loop a label names

- **WHEN** `outer: while (Next()?.Trim() is { } v) { if (v == "b") continue outer; seen += v; }`
  runs while `Next` hands out `" a "`, `" b "` and null, counting the calls in `at` from -1
- **THEN** `seen + at` is `"a2"`, as in .NET

### Requirement: A method named Invoke is a method

`x.Invoke(…)` SHALL be a call of `x` only when `x` is a delegate, decided by the bound symbol; a method
of that name on any other type SHALL be called as the method it is.

#### Scenario: A class with an Invoke method

- **WHEN** a class declares `int Invoke()` and another calls `other.Invoke()`
- **THEN** the twin calls `other.invoke()`, and a `Func<int>`'s `make.Invoke()` is `make()`

### Requirement: An annotation names what a module has

A twin's annotation SHALL name a type whose C# name names nothing in TypeScript by what it crosses as:
an exception as `Error`, the JavaScript error that carries its .NET types, an interface as `any`, an
enum as its members (the vocabulary's union, a number when it is [Flags], a string otherwise), and a
delegate as its function. One rule SHALL decide it on every path that writes an annotation: a class's
members and parameters, a record's members, parameters and setters, a local, the item type of an empty
list, a local function's parameters and a lambda's. A lambda's parameter SHALL be annotated as a member
of its type is: a `long` or a `ulong` as `bigint`, and a `decimal` as `Decimal`, which the module imports. A record's static that starts as null SHALL be annotated with
its type and the null. The build context, which C# names `ComponentContext`, SHALL be annotated
`BuildContext`, the name the runtime exports to every module, and a module that writes it SHALL import
it; its `typeScale` SHALL be the number C# holds. An app's own type named `BuildContext` SHALL be the
app's: no module SHALL import that name from the runtime for it.

#### Scenario: An event of exceptions and lists of an interface and of exceptions

- **WHEN** a class declares `event Action<Exception>? Failed` and a method declares
  `new List<Exception>()` and `new List<IDisposable>()`
- **THEN** the twin annotates `(exception: Error) => void`, `Error[]` and `any[]`

#### Scenario: A record and a method that reach every path

- **WHEN** a record declares an `Exception`, an interface, an app enum and a delegate `Measure` among
  its members, and a method declares an `IThing` local, a null `Exception?`, an empty `List<Action>`
  and a local function taking an exception
- **THEN** no annotation of the twin names `Exception`, `IThing`, the enum, `Measure` or `Action`, and
  they read `Error`, `any`, `string`, `(text: string) => number` and `(() => void)[]`

#### Scenario: A helper class that takes the build context

- **WHEN** a static class of the shared library declares a method that takes a `ComponentContext` and
  scales a `TypeStyle`'s line height by its `TypeScale`
- **THEN** the twin annotates the parameter `BuildContext`, imports it, and passes the runtime's type
  check

#### Scenario: An app's own class named BuildContext

- **WHEN** an app declares a class named `BuildContext`
- **THEN** its module declares the class, and imports nothing of that name from the runtime

#### Scenario: A lambda over a long and one over a decimal

- **WHEN** a component of the shared library's fixtures maps a `List<long>` with `tick => tick * 2L`
  and averages a `List<decimal>` with `each => each`
- **THEN** the twin annotates `(tick: bigint)` and `(each: Decimal)`, imports `Decimal`, and passes the
  runtime's type check

### Requirement: An enum member is its name, whatever it is called

An enum member SHALL be written as its enum's representation whatever its name, `Value` and `HasValue`
included. Those two names SHALL be taken for `Nullable<T>`'s members only where the semantic model
cannot say what they are.

#### Scenario: Members named like Nullable's

- **WHEN** a method compares `reading == Reading.Value` and `reading == Reading.HasValue`, where
  `Reading` is an enum
- **THEN** the twin compares with `'value'` and `'hasValue'`, and reads no `Reading` object

#### Scenario: Nullable's own

- **WHEN** a method reads `count.HasValue` and `count.Value` of an `int?`
- **THEN** neither is read as a member in the browser

### Requirement: A null-conditional read answers null where its value is used

A null-conditional read that C# answers with `null` SHALL answer `null` in the browser wherever its
value is used, never `undefined`: assigned, passed, returned, stored or compared. Where nothing can
tell the two apart (a call that returns nothing, a statement that discards the value, the left of a
`??`, the tail of another null-conditional) the translation MAY stay JavaScript's optional chain.

#### Scenario: A dictionary that looks for null

- **WHEN** a value read as `p?.Name` with `p` null is stored in a dictionary, and the code asks
  `ContainsValue(null)`
- **THEN** it answers true, as in .NET

#### Scenario: A chain of two

- **WHEN** `b?.Next?.Tag` is assigned to a local
- **THEN** the local holds null when either link is null, the chain answering once where it ends

#### Scenario: A chain behind a guard

- **WHEN** `p?.Name.Pick()?.Length` is stored, where `Pick` is an extension that answers null, so the
  outer link is a guard rather than a chain
- **THEN** the stored value is null, as in .NET

#### Scenario: A call that returns nothing

- **WHEN** `b?.Ring()` calls a method that returns `void`
- **THEN** it stays a bare optional chain, with no value to answer

### Requirement: A method group reads its receiver once

A method group bound to its receiver SHALL evaluate the receiver once, when the delegate is made, as C#
does. A receiver whose second read nothing can observe, a plain name or `this`, MAY be written twice.

#### Scenario: A receiver that is a call

- **WHEN** `Func<int> read = c.Make().Value` is made and called, where `Make` counts its calls
- **THEN** `Make` has run once, as in .NET

### Requirement: A method group on base or of an extension binds what C# binds

A method group on `base` SHALL call the base's method on this object, and a method group of an
extension method the build compiles SHALL be bound on the home its call goes to, with the receiver
first and read once. A group of an extension no source of the build declares SHALL be the delegate
its call is, and SHALL fail the build with that call's refusal where the call has no translation.

#### Scenario: A group on base

- **WHEN** `Func<string> quiet = base.Sound` is made in a class that overrides `Sound`, and called
- **THEN** it answers the base's `Sound`, and the module that holds it parses

#### Scenario: A group of an extension

- **WHEN** `Func<string> twice = s.Twice` is made over an extension method `Twice`, and called
- **THEN** it answers what `s.Twice()` answers, and a receiver that is a call has run once

#### Scenario: A group of an extension of the platform

- **WHEN** `Func<bool> any = list.Any` is made over the BCL's `Enumerable.Any`, and called
- **THEN** it answers what `list.Any()` answers, where the build failed with EQ2004

#### Scenario: A group of an extension nothing emits

- **WHEN** `Func<IEnumerable<int>> shuffled = list.Shuffle` is made over the BCL's `Enumerable.Shuffle`
- **THEN** the build fails with EQ2004 naming `System.Linq.Enumerable.Shuffle`

### Requirement: A range over a type with a Slice calls its Slice

A range used as an index over a type eqc writes, with a `Length` or a `Count` and a
`Slice(int start, int length)`, SHALL call that `Slice` as C# lowers the range: with the start and the
length computed from the endpoints and the count, the receiver evaluated once, then the endpoints in
the order they are written, then the count, read only where an endpoint counts from the end or the end
is left open. A range handed to an indexer that takes the `Range` itself SHALL fail the build with
EQ2004, since a System.Range value has no translation. A range over a string, an array or a list SHALL
keep answering as it does.

#### Scenario: A range over a type with Slice

- **WHEN** browser-side code computes `new Strip()[1..3]` over a type whose `Slice(start, length)` copies five elements
- **THEN** the slice holds 2 elements, `2,3`, as in .NET, where `slice(1, 3)` held three

#### Scenario: The order a range is read in

- **WHEN** browser-side code computes `Strip.R(s)[^Strip.At("A", 3)..^Strip.At("B", 1)]`, each call logging its step and `Length` logging `L`
- **THEN** the log is `RABL` before the slice, as in .NET

#### Scenario: An indexer over Range

- **WHEN** a component computes `new Ranged()[1..3]` over a type that declares `this[Range r]`
- **THEN** the build fails with EQ2004 at the range

### Requirement: A ToString method group writes what its call writes

The `ToString` method group of a value whose type writes its text SHALL write what the call writes, of
the value as it is when the delegate is made: an array's, a list's, a dictionary's, a set's and a
delegate's type name (`System.Int32[]`), an enum's member name, and a tuple's, an anonymous object's
and a data value's text. Its receiver SHALL be read once, when the delegate is made, and a null
reference SHALL be refused there with the NullReferenceException .NET throws.

#### Scenario: An array's group

- **WHEN** `var xs = new[] { 1, 2 }; Func<string> text = xs.ToString; xs = new[] { 3 };` and `text()` runs
- **THEN** it writes `System.Int32[]`, as in .NET, where the browser wrote `1,2`

#### Scenario: An enum's group

- **WHEN** `Func<string> f = Scale.Large.ToString` is made and called
- **THEN** it writes `Large`, as in .NET

#### Scenario: A receiver that is a call

- **WHEN** `Func<string> t = Make().ToString` is made and called twice, where `Make` counts its calls
- **THEN** `Make` has run once, and both calls write `System.Int32[]`

### Requirement: A nullable tuple's element reads through the guard

An element of a nullable tuple read through `?.`, by its declared name or by its position, SHALL
answer the element, and null when the tuple is null, as in C#.

#### Scenario: By name and by position

- **WHEN** browser-side code computes `t?.A ?? -1` and `t?.Item2 ?? -1` for `(int A, int B)? t = (1, 2)`
- **THEN** they are 1 and 2, as in .NET; in the browser `t?.A` read undefined

#### Scenario: A null tuple

- **WHEN** browser-side code computes `t?.B ?? -1` for a null `(int A, int B)? t`
- **THEN** it is -1, as in .NET

### Requirement: A method group of a member no twin carries is the delegate its call is

A method group of a member the browser has no twin of, a .NET type's or a package's, SHALL be the
delegate its call is: a function over the method's own parameters, which are the delegate's, whose
body is the call those parameters make, translated as that call is wherever it is written. No argument
the caller of the delegate passes beyond the delegate's parameters SHALL reach the call. The receiver
SHALL be read once, where the delegate is made, and a null one SHALL be refused there, as .NET refuses
to make the delegate: with an ArgumentException for a method .NET calls directly and a
NullReferenceException for a virtual one. A group whose call has no translation SHALL fail the build
with the call's own refusal, reported where the group is written. An `out` or a `ref` parameter of the
method SHALL be the function's, a reference to the variable the delegate is handed.

#### Scenario: A reader handed to Select, in the page's culture

- **WHEN** browser-side code in pt-BR runs
  `new List<string> { "2024-01-15", "2024/01/15 21:30", "01/02/2024" }.Select(DateTime.Parse)` and writes
  each date as `ToString("o")`
- **THEN** the third is the first of February, as in .NET; the index `Select` hands its callback is
  never read as the invariant culture's flag

#### Scenario: A TimeSpan's ToString as a delegate

- **WHEN** browser-side code runs `var t = new TimeSpan(1, 2, 3, 4, 500); Func<string, string> f = t.ToString;
  t = TimeSpan.Zero; return f("g");`
- **THEN** it is `1:2:03:04.5`, as in .NET, written from the value the delegate was made with

#### Scenario: Math.Round as a delegate

- **WHEN** browser-side code runs `Func<double, double> round = Math.Round;` over 0.5, 1.5, 2.5, -0.5 and -1.5
- **THEN** they are 0, 2, 2, -0 and -2, as in .NET

#### Scenario: A null receiver

- **WHEN** browser-side code makes `Func<string> f = s.ToUpper` and `Func<int, bool> g = l.Contains` with
  `s` a null string and `l` a null `IList<int>`
- **THEN** the first throws ArgumentException with "Delegate to an instance method cannot have null
  'this'." and the second NullReferenceException, where each delegate is made

#### Scenario: A group whose call has no translation

- **WHEN** a component writes `Func<string, string, IFormatProvider, TimeSpan> read = TimeSpan.ParseExact`
- **THEN** the build fails with EQ2004 naming `System.TimeSpan.ParseExact` at the group, and the module
  names no `parseExact`

#### Scenario: A group that hands a value back through an out

- **WHEN** a component writes `SpanReader read = TimeSpan.TryParse`, with
  `delegate bool SpanReader(string text, out TimeSpan value)`
- **THEN** the build fails with EQ2004 naming `System.TimeSpan.TryParse`, whose call has no translation, and
  `Reading read = int.TryParse`, whose call has one, fills the variable `read("42", out var n)` hands it, as in .NET

### Requirement: A delegate built with new is the function it is built from

`new D(x)`, where `D` is a delegate type, SHALL be the function `x` is where `x` is a method group or
a lambda. Where `x` is another delegate, it SHALL be a new function over `x`'s `Invoke`, as .NET builds
it, and never `x` itself: `x` read once where the new one is made, and a null `x` refused there with
the ArgumentException .NET throws, whatever `D`'s parameters are.

#### Scenario: Three delegates built with new

- **WHEN** browser-side code runs `var parse = new Func<string, DateTime>(DateTime.Parse);
  var twice = new Func<int, int>(x => x * 2); var again = new Func<int, int>(twice);` and calls each
- **THEN** they answer as in .NET, where `new Func(…)` named a class nothing defines

#### Scenario: A delegate built from another

- **WHEN** browser-side code makes `var g = new Func<int, int>(f);` over a delegate `f`, compares `g == f`,
  points `f` at another function and calls `g`, and builds one over a null delegate
- **THEN** `g == f` is False, `g` calls the `f` it was made over, and the null one throws ArgumentException
  "Delegate to an instance method cannot have null 'this'." where it is made, as in .NET, where `g` was
  `f` itself

#### Scenario: A delegate over ref built from another

- **WHEN** browser-side code makes `var f = new Handed(g)` over a delegate `g` of
  `delegate void Handed(ref Cell cell, out int before)` and calls `f(ref cell, out var n)`
- **THEN** `g`'s body writes `cell` and `n`, as in .NET, where the build failed with EQ2004

### Requirement: A struct's operator over nullable values is lifted as C# lifts it

An operator applied over nullable values where C# lifts it, a record struct's equality, the equality of
a value the browser holds as data and an operator or a conversion a struct declares, SHALL answer as
C#'s lifted operator answers. An equality SHALL find two absent values equal and an absent value unequal
to any value, without the operator, and SHALL compare two values by the struct's own equality: a record
struct's member by member, a struct's by the `==` or `!=` it declares. A relation SHALL be false where a
value is absent. Any other operator, a unary one, a compound assignment and a step included, and a
user-defined conversion from a nullable value to a nullable value, SHALL answer null for an absent value,
the operator running only over a value. The operands SHALL be evaluated once each, in order. An operator
declared over the nullable values themselves SHALL be called as it is written, a null included, and an
element of a nullable type in a tuple's equality SHALL compare through the same lift.

#### Scenario: Two nullable record structs built apart

- **WHEN** browser-side code compares `Spot? a = new Spot(1, 2), b = new Spot(1, 2);` with `a == b` and
  `a != b`, for `record struct Spot(int Row, int Col)`, and keeps `var before = target;`, builds
  `target = new Spot(1, 2);` again and answers `target != before`
- **THEN** they are True, False and False, as in .NET, where the browser compared two references

#### Scenario: An absent record struct

- **WHEN** browser-side code compares `Spot? a = null, b = null;` and `Spot? c = new Spot(1, 2), d = null;`
  with `a == b` and `c == d`
- **THEN** they are True and False, as in .NET

#### Scenario: The spreadsheet's range

- **WHEN** a class of an app keeps a `SheetRange?`, rebuilds it for a row and answers whether it moved
  with `Target != before`, built as an app's build builds it, in TypeScript and in JavaScript
- **THEN** the same row is no move and another row is one, as in .NET, where every move was one

#### Scenario: A struct's own equality over nullable values

- **WHEN** `struct Reach` declares `==` and `!=` over `Start` alone, and browser-side code compares
  `Reach? a = new Reach(1, 5), b = new Reach(1, 9);`, `Reach? c = null, d = null;` and
  `Reach? e = new Reach(1, 5), f = null;` with `==`
- **THEN** they are True, True and False, as in .NET, the operator called for the two values only, where
  the browser handed it the null and threw

#### Scenario: A relation and the other operators of a struct

- **WHEN** browser-side code computes `a < b`, `a + b` and `-a` for `Reach? a = null, b = new Reach(2, 0);`,
  and `m += new Reach(2, 0)` for a null `Reach? m`
- **THEN** they are False, null, null and null, as in .NET

#### Scenario: A conversion between two nullable types

- **WHEN** `record struct Cents(int Amount)` declares `implicit operator Cents(int)` and
  `explicit operator int(Cents)`, and browser-side code computes `Cents? c = n;` and `(int?)c` for a null
  `int? n` and a null `Cents? c`
- **THEN** both are null, as in .NET, where the browser built a `Cents` holding null and threw

#### Scenario: An operator declared over the nullable values

- **WHEN** `struct Probe` declares `operator ==(Probe? a, Probe? b)`, which reads a null as -1, and
  browser-side code compares `Probe? a = null, b = new Probe(-1);` with `a == b`
- **THEN** it is True, the operator's own answer, as in .NET

#### Scenario: A tuple's nullable element

- **WHEN** browser-side code compares `(Reach?, int) a = (null, 1), b = (null, 1);` with `a == b`
- **THEN** it is True, as in .NET, where the browser handed `Reach`'s operator the nulls and threw

### Requirement: A nullable struct's own member is read as the struct's

A member a struct declares, read on a nullable value of the struct through `?.` or in a property pattern,
SHALL be read as the struct's own member, whatever its name, `Value`, `HasValue`, `GetValueOrDefault` and
`Count` included, and SHALL answer null through `?.` for an empty value. `Nullable<T>`'s own `Value`,
`HasValue` and `GetValueOrDefault` SHALL be taken by the member the semantic model binds, and by their
names only where the model cannot say. A `Count` read on a nullable value SHALL be its value's, since
`Nullable<T>` declares none.

#### Scenario: A struct's own Value and HasValue through ?.

- **WHEN** `struct Probe` declares `int Value` and `bool HasValue => Value > 0`, and browser-side code
  computes `a?.Value` and `a?.HasValue` for `Probe? a = new Probe(0)`
- **THEN** they are 0 and False, as in .NET, where the browser answered the `Probe` itself and True

#### Scenario: A record struct's own Count

- **WHEN** browser-side code computes `c?.Count` and `c is { Count: 4 }` for `Cents? c = new Cents(4)`,
  where `record struct Cents(int Count)`
- **THEN** they are 4 and True, as in .NET, where the browser read a `length` no struct has

#### Scenario: A vocabulary value and the spreadsheet's

- **WHEN** browser-side code computes `s?.Value` for `SizeValue? s = SizeValue.Fixed(10)`, and a class of
  an app answers `Last?.Value` for a `SheetCellSnapshot?` recorded with `"x"`, built as an app's build
  builds it, in TypeScript and in JavaScript
- **THEN** they are 10 and `"x"`, as in .NET

#### Scenario: Nullable's own members

- **WHEN** browser-side code computes `a.HasValue` and `a.Value.Value` for `Probe? a = new Probe(3)`, and
  `b.GetValueOrDefault(new Probe(7)).Value` for an empty `Probe? b`
- **THEN** they are True, 3 and 7, as in .NET

### Requirement: An empty nullable unwrapped to a value throws

A nullable value unwrapped to a type that is not nullable SHALL throw `InvalidOperationException` with
.NET's message, "Nullable object must have a value.", when it is empty, before anything converts it,
wherever C# unwraps it: `Value`, a cast to the value's type or to another (a number, a char, a decimal, a
struct, an enum), the conversion C# applies around the value a struct's own conversion operator takes, and
a `foreach` element of a type that is not nullable. The value SHALL be read once. A present value SHALL
convert as it did, and a lifted conversion, to a nullable type, SHALL still answer null for null.

#### Scenario: A struct's own conversion operator

- **WHEN** `record struct Cents(int Count)` declares `explicit operator Cents(int value)`, and browser-side
  code computes `(Cents)n` for an empty `int? n`, catching `InvalidOperationException`
- **THEN** it is caught with "Nullable object must have a value.", as in .NET, where the browser built a
  `Cents` holding null; for `int? n = 5`, `((Cents)n).Count` is 5

#### Scenario: A cast and Value

- **WHEN** browser-side code computes `(int)n`, `(long)n`, `n.Value`, `(Level)e` and `(int)e` for an empty
  `int? n` and an empty `Level? e`, where `Level` is an enum
- **THEN** each throws `InvalidOperationException`, as in .NET, where the browser carried the null on

#### Scenario: A foreach over nullable elements

- **WHEN** browser-side code adds up `foreach (int x in xs)` over `new List<int?> { 1, null }`
- **THEN** the first element is added and the second throws `InvalidOperationException`, as in .NET

#### Scenario: A lifted conversion keeps its null

- **WHEN** browser-side code computes `(Cents?)n` and `long? l = n` for an empty `int? n`
- **THEN** both are null, as in .NET

### Requirement: A params parameter takes what C# hands it

eqc SHALL pass a params parameter what the bound tree says the call hands it: each element a call lists,
as it is, after a named argument too, or a collection handed whole, passed as it is, named or not. An array handed to a params
parameter of another element type SHALL be one element where C# makes it one. A C# 13 params collection SHALL be read as
an array is. A call that lists no element SHALL hand an empty array. This SHALL hold for a call, an app type's constructor, a component's among them, a vocabulary type's
constructor, and the call a constructor makes to its base's, the one C# writes for a type that says nothing
included, alike. A type over an `HtmlElement` is outside it: its twin hands its base nothing (#2875).

#### Scenario: A collection handed whole

- **WHEN** `record FontFamily(string Name, params IReadOnlyList<FontFile> Files)` is built as
  `new FontFamily("Brand", [regular, italic])`
- **THEN** `Files.Count` is `2`, as in .NET

#### Scenario: Elements listed after a named argument

- **WHEN** `static string Tagged(string tag, params int[] xs)` is called as `Tagged(tag: "t", 1, 2, 3)`
- **THEN** `xs.Length` is `3`, as in .NET

#### Scenario: An array of ints handed to params object[]

- **WHEN** `static int Objects(params object[] xs) => xs.Length` is called with an `int[]` of two
- **THEN** it answers `1`, as in .NET

#### Scenario: A component given no element

- **WHEN** `class Tags(params string[] names) : StatelessComponent { public int N => names.Length; }` is built as `new Tags()`
- **THEN** `N` is `0`, as in .NET, where the page read the length of undefined and threw

#### Scenario: A type that says nothing to a base with a params parameter

- **WHEN** `class Over : Tags { public int Width { get; init; } }`, or `record Under : Kept;` over
  `record Kept(params string[] Names)`, is built as `new Over { Width = 3 }` or `new Under()`
- **THEN** the base holds an empty array, and `Width` is `3`

#### Scenario: A params collection listed at a constructor

- **WHEN** a class whose constructor takes `params IReadOnlyList<int>` is built as `new Bag(1, 2, 3)`
- **THEN** the build completes and the constructor reads three elements, as in .NET

### Requirement: A pattern reads its input once

The value an `is` pattern tests SHALL be evaluated once, whatever the pattern's shape (`or`, `and`, `not`,
relational, type, property, positional and list patterns, a binding, and their combinations), and so SHALL
the value of `x is Type`: a call, a property whose getter has an effect, and a member of `this` alike. An
input the pattern names nothing of SHALL be evaluated all the same. A switch expression and a switch
statement SHALL evaluate their input once.

#### Scenario: A getter through an or

- **WHEN** `var c = new Counter(); var hit = c.Value is 2 or 1; return c.Reads * 10 + (hit ? 1 : 0);` runs,
  `Value` a property whose getter counts its reads in `Reads` and answers 1
- **THEN** it answers 11, as .NET does, where the getter ran twice and the answer was 21

#### Scenario: A getter through a binding

- **WHEN** `var c = new Counter(); return c.Value is > 0 and var v ? c.Reads * 10 + v : -1;` runs
- **THEN** it answers 11, as .NET does

#### Scenario: A getter through the type test

- **WHEN** `var c = new Counter(); var hit = c.Text is char; return c.Reads * 10 + (hit ? 1 : 0);` runs,
  `Text` a getter that counts its reads and answers `"xy"`
- **THEN** it answers 10, as .NET does, where the getter ran to ask the type and again to ask the length

#### Scenario: A call through a property pattern

- **WHEN** `int n = 0; Pt Make() { n++; return new Pt(1, 2); } var hit = Make() is { X: 1, Y: 2 }; return n * 10 + (hit ? 1 : 0);` runs
- **THEN** it answers 11, as .NET does

#### Scenario: An input the pattern names nothing of

- **WHEN** `int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is var _; return n * 10 + (hit ? 1 : 0);` runs
- **THEN** it answers 11, as .NET does, where `f` was never called and the answer was 1

#### Scenario: An input behind an alternative that matches everything

- **WHEN** `int n = 0; System.Func<int> f = () => { n++; return 1; }; var hit = f() is var _ or 2; return n * 10 + (hit ? 1 : 0);` runs
- **THEN** it answers 11, as .NET does, where the input's one read sat behind `true ||` and never ran

### Requirement: A property pattern reads its member as a member access reads it

eqc SHALL translate the read of a member a property pattern names exactly as it translates a member access
of the same member on a value of the same type, through the same strategies, at any depth: in a pattern
nested in another, in a positional part, in a list's element and in each member of an extended path, and
wherever the pattern is written, the tail of a `?.` included. The type of the value a pattern reads from
SHALL be the one the bound pattern narrows to. A .NET member no value in the browser carries SHALL be
refused in a pattern with EQ2004, as its member access is.

#### Scenario: A count in a nested pattern

- **WHEN** `h is { Roles: { Count: 1 } }` and `h is { Inner: { Count: 2 } }` run, where `Roles` is a
  `HashSet<int>` holding one element and `Inner` is a `record Stats(int Count)` built with 2
- **THEN** both answer True, as .NET does

#### Scenario: A tuple's element

- **WHEN** `(1, 2) is { Item1: 1, Item2: 2 }` runs
- **THEN** it answers True, as .NET does

#### Scenario: A dictionary's keys and values

- **WHEN** `map is { Keys.Count: 1, Values.Count: 1 }` runs over a dictionary holding one entry
- **THEN** it answers True, as .NET does

#### Scenario: A member no browser value carries

- **WHEN** browser-side code tests `l is { Capacity: 8 }` for a `List<int>`
- **THEN** the build fails with EQ2004, as it fails for `l.Capacity`

#### Scenario: A pattern in the tail of a null-conditional access

- **WHEN** `xs?.Any(x => x is { Length: 1 })` runs, where `xs` is an array holding `"a"` and `"bb"`
- **THEN** it answers True, as .NET does, and `xs?.Any(…)` over a null `xs` answers null

### Requirement: An element counted from the end reads its receiver once

An element of an array, a list or a string counted from the end (`a[^n]`) SHALL be read and written with
its receiver evaluated once, then its offset, then the length, as C# evaluates them, whatever writes it
(an assignment, a null-conditional assignment, a compound assignment, an increment, `??=`, a deconstruction), and its offset SHALL be
one value whatever expression it is written as.

#### Scenario: A receiver made by a call

- **WHEN** `int[] Get() { calls++; return arr; }` and `Get()[^1] += 5` runs over `{ 1, 2, 3 }`
- **THEN** the array holds `1,2,8` and `Get` ran once, as in .NET; it ran twice

#### Scenario: An offset written as a sum

- **WHEN** `var a = new[] { 1, 2, 3, 4 }; int i = 1; return a[^(i + 1)];` runs
- **THEN** it answers 3, as .NET does

#### Scenario: An offset that changes the receiver's variable

- **WHEN** `a[^Swap()]` is read, where `Swap` assigns another array to `a` and answers 1
- **THEN** it reads the last element of the array `a` held before `Swap` ran, as in .NET

#### Scenario: An out argument

- **WHEN** `Set(out Get()[^1])` runs, `Set` assigning 9 to its parameter
- **THEN** the last element is 9 and `Get` ran once, before the call, as in .NET

#### Scenario: An await beside a receiver made by a call

- **WHEN** `Get()[^1] = await F()` and `Get()[^(await Offset())]` run in an async method
- **THEN** they answer as .NET does, the await suspending that method; the JavaScript did not parse

#### Scenario: A value that awaits and may not run

- **WHEN** `Get()[^1] ??= await F()` runs over an element that is not null
- **THEN** `F` does not run, as in .NET, and `Get()[^1] += await F()` reads the element before the await

#### Scenario: A Task read beside an await

- **WHEN** `var t = Get()[^(await Offset())]` reads a `Task` from an array
- **THEN** `t` is that Task, as in .NET, unawaited

#### Scenario: An out target after code

- **WHEN** `Put(Swap(), out a[^1])` runs, `Swap` assigning another array to `a`
- **THEN** the last element of the array `a` holds after `Swap` ran is written, as in .NET, since the element is taken
  after it; the build refused it

### Requirement: An explicit cast of a double or a float saturates as .NET does

An unchecked explicit conversion of a `double` or a `float` to an integer SHALL answer what .NET 9 and later
answer on every platform: an `int`, a `uint`, a `long` and a `ulong` take the whole part, the type's nearest
end past its range, and 0 for a NaN, and a `byte`, an `sbyte`, a `short`, a `ushort` and a `char` take the low
bits of that `int`. A checked conversion SHALL keep throwing, and a constant the compiler folds SHALL be the
compiler's value, which is no run-time conversion's.

#### Scenario: Past an int

- **WHEN** `double d = 1e12; return (int)d;` runs
- **THEN** it answers 2147483647, as .NET does; it answered -727379968

#### Scenario: A NaN

- **WHEN** `double d = double.NaN; return (ulong)d;` runs
- **THEN** it answers 0, as .NET does

#### Scenario: A width under an int

- **WHEN** `(byte)d` runs for a `d` of 300, of -1 and of 1e12
- **THEN** it answers 44, 255 and 255, as .NET does

#### Scenario: Below an unsigned width

- **WHEN** `double d = -1; return (ulong)d;` runs
- **THEN** it answers 0, as .NET does; it answered 2^64-1

#### Scenario: A constant the compiler folds

- **WHEN** `return unchecked((int)1e12);` runs
- **THEN** it answers 0, as .NET does, whose compiler folds the cast, where the same cast of a variable answers
  2147483647

### Requirement: A native integer is held as a 64-bit integer

An `nint` and an `nuint` SHALL be held as a `long` and a `ulong` are, whatever value they came from, an
`int`'s, a `long`'s or a constant's, and their arithmetic, comparisons, conversions, `MinValue`, `MaxValue`
and `Math` members SHALL answer at 64 bits, as .NET answers on every target this SDK ships to.

#### Scenario: An int and a long meeting

- **WHEN** `nint a = (nint)9007199254740993; int i = 5; nint b = i; return (a + b).ToString();` runs
- **THEN** it answers 9007199254740998, as .NET does; it threw a TypeError for mixing a number with a BigInt

### Requirement: An implicit conversion is applied whole

Every implicit conversion the bound tree wraps a value in SHALL be applied, inner first: a user-defined
conversion with the standard conversion before or after its operator, and a tuple into a tuple of other
element types, each element converted as C# converts it and the source read once, at an assignment, an
argument, a return and a branch alike.

#### Scenario: An operator then a widening

- **WHEN** `long l = new Count(5); return (l * 2).ToString();` runs, `Count` declaring an implicit operator to
  an `int`
- **THEN** it answers 10, as .NET does; it threw a TypeError

#### Scenario: A widening then an operator

- **WHEN** `Ticks t = 5;` runs, `Ticks` declaring an implicit operator from a `long`
- **THEN** `t` is a `Ticks`, as in .NET; it was the BigInt 5

#### Scenario: A tuple of wider elements

- **WHEN** `(int, int) u = (1, 2); (long, long) t = u; return (t.Item1 + 1L).ToString();` runs
- **THEN** it answers 2, as .NET does, and `t.Equals((object)(1L, 2L))` answers True

### Requirement: A call evaluates its arguments in the order they are written

A call SHALL evaluate its arguments in the order they are written and pass each to the parameter it
binds, wherever it stands (a statement, a concise body, a field's or a property's initializer) and
whichever path places them: an app's method, a vocabulary type's constructor and a twin's. A name an argument written after it changes SHALL be read where it is written.
A variable passed by reference (`ref`, `in`), or an element whose place the call took before it, SHALL be read
when the call is made, after every argument, as the callee reads what it refers to.
An `out` argument SHALL shift none of the arguments after it.
In a call read from its syntax (a method's, a vocabulary type's constructor, read from its arguments as written), an
argument that runs nothing and that nothing written after it changes SHALL be passed where it is written,
held in no temporary: a lambda, a compile-time constant, and a read of a `static readonly` field whose
type shows no initialization. A type of source shows none when the emitter keeps its statics as plain fields; a
type read from an assembly when it is `beforefieldinit` and its static constructor only builds values, which is
read from its IL: none of the types it builds declares a static constructor, and no constructor reads or writes an
object other than the one it builds. A reference assembly holds no static constructor to read, so none of its types
does. That is decided from the bound tree and the metadata, never from a name, on the argument the
call passes: through the implicit identity, numeric, reference, boxing and nullable conversions, and no other. An
argument SHALL keep its place when reading it runs code or can throw where it stands: a read of a field of a type
that declares a static constructor, which runs at the first read; of a type whose initializer is not a constant
(the twin runs it at the first read, and .NET never after the arguments written later); of a field that is not
read-only; a read inside the type's own initializers; and a value converted by a user-defined conversion, which
C# inserts at the parameter, by a tuple conversion, one to a nullable tuple included, or by an explicit conversion. A
constructor call read from the
bound tree (`new`, `: base(...)`, `: this(...)`) SHALL hold every argument that does something, as it does.

#### Scenario: Named arguments out of order

- **WHEN** `Pair(b: Log(2), a: Log(1))` runs, each argument logging what it returns
- **THEN** the call answers `1,2` and the log reads `21`, as in .NET

#### Scenario: An out argument before a named one

- **WHEN** `Try(out var found, b: 7)` runs, with `a` defaulting to 1
- **THEN** `found` holds what `a = 1, b = 7` make, as in .NET

#### Scenario: A name an argument written after it changes

- **WHEN** `var i = 1; Pair(b: i, a: ++i)` runs
- **THEN** the call answers `2,1`, as in .NET

#### Scenario: A variable passed by reference, which an argument written after it changes

- **WHEN** `var i = 1; RefPair(b: ref i, a: ++i)` runs, `RefPair` reading `a` and `b`
- **THEN** it reads `2,2`, as in .NET, where it read `2,1`

#### Scenario: In a field's initializer

- **WHEN** a class declares `public string Value = Pair(b: Log(2), a: Log(1));` and a property
  `public string Prop { get; } = Pair(b: Log(4), a: Log(3));`, and an instance is built
- **THEN** `Value` reads `1,2`, `Prop` reads `3,4`, and the log reads `2143`, as in .NET

#### Scenario: A static readonly field of a type with plain statics

- **WHEN** `Pair(b: Steps.Small, a: Log(1))` runs, `Steps` declaring `public static readonly int Small = 4;`
  and nothing else that runs
- **THEN** the call answers `1,4` and the log reads `1`, as in .NET, and the twin holds `Steps.Small` in no
  temporary

#### Scenario: A static readonly field of a type with a static constructor

- **WHEN** `Pair(b: Log(2), a: Guarded.Value)` runs, `Guarded` declaring a static constructor that logs `H`
- **THEN** the log reads `2H`, as in .NET, where the constructor ran at the field's read, after `Log(2)`

#### Scenario: A static readonly field whose initializer runs

- **WHEN** `Pair(b: Lazy.Small, a: Log(1))` runs, `Lazy` declaring `public static readonly int Small = Log(4);`
- **THEN** the log reads `41`, as in .NET, and the same where the initializer throws inside a `try`: `Log(1)` never runs

#### Scenario: A read in the type's own initializers

- **WHEN** a type declares `Small = 4` and `Label = Pair(b: Small, a: Small = 7)`
- **THEN** `Label` reads `7,4`, as in .NET

#### Scenario: A user-defined conversion at the parameter

- **WHEN** `Pay(b: Steps.Small, a: Log(1))` and `Pay(b: 5, a: Log(1))` run, `Pay` taking a `Money` that an implicit
  conversion from `int` builds and logs `M`
- **THEN** each logs `M1`, as in .NET: the conversion runs where the argument is written

#### Scenario: A static readonly field of a type read from an assembly

- **WHEN** `Pair(b: Lib.Small, a: Log(1))` runs, `Lib` read from an assembly where it is `beforefieldinit` and its
  static constructor builds values only
- **THEN** it is held in no temporary, and a type that declares a static constructor, calls a method in its
  initializer, or builds a value through a constructor that does something, keeps its place among the arguments

#### Scenario: A static readonly field of a type read from a reference assembly

- **WHEN** `Pair(b: Lib.Small, a: Log(1))` runs, `Lib` read from the reference assembly of a project the app references
- **THEN** it keeps its place among the arguments, whatever its initializer does

#### Scenario: A conversion that can throw

- **WHEN** `checked { Pair(b: (byte)Steps.Big, a: Log(1)) }` runs inside a `try`, `Big` holding 300
- **THEN** it throws before `Log` runs and the log reads nothing, as in .NET

### Requirement: A pattern reads each member it tests once

A member a property pattern reads SHALL be read once for each value in a pattern-matching operation (an `is`, a
switch expression, a switch statement), however many alternatives, conjuncts, bindings, arms or sections read
it, a member of a member and a null it answers included, and SHALL be read again by each evaluation of the
operation, as .NET's decision graph reads it: a property whose getter is the app's, and an abstract one, a
virtual one an override may answer for and an interface's, whoever declares it, so a class of the app's that
answers for a member of .NET's is asked once through .NET's type too, whether or not the build sees that class.
A member the operation mentions once, and one whose read runs none of the app's code (a field, an auto-property
the twin keeps under its own name, a property of another assembly's that no class can override), SHALL be written
where the pattern reads it.

#### Scenario: A getter through an or inside a property pattern

- **WHEN** `var c = new Counter(); var hit = c is { Value: 2 or 1 }; return c.Reads * 10 + (hit ? 1 : 0);` runs,
  `Value` a property whose getter counts its reads in `Reads` and answers 1
- **THEN** it answers 11, as .NET does, where the getter ran twice and the answer was 21

#### Scenario: A getter through the alternatives of a nested pattern

- **WHEN** `var c = new Counter(); var hit = c is { Corner: { X: 2 } or { Y: 2 } }; return c.Reads * 10 + (hit ? 1 : 0);`
  runs, `Corner` a getter that counts its reads and answers `new Pt(1, 2)`
- **THEN** it answers 11, as .NET does, where the getter ran four times and the answer was 41

#### Scenario: A getter through the arms of a switch expression

- **WHEN** `var c = new Counter(); var r = c switch { { Value: 2 } => 2, { Value: 1 } => 1, _ => 0 }; return c.Reads * 10 + r;` runs
- **THEN** it answers 11, as .NET does, where the answer was 21

#### Scenario: A getter through the sections of a switch statement

- **WHEN** `var c = new Counter(); switch (c) { case { Value: 2 }: return c.Reads * 10 + 2; case { Value: 1 }: return c.Reads * 10 + 1; default: return c.Reads * 10; }` runs
- **THEN** it answers 11, as .NET does, where the answer was 21

#### Scenario: A getter that answers null

- **WHEN** `var c = new Counter(); var hit = c is { Missing: "a" or "b" }; return c.Reads * 10 + (hit ? 1 : 0);`
  runs, `Missing` a getter that counts its reads and answers null
- **THEN** it answers 10, as .NET does, where the answer was 20

#### Scenario: Each evaluation reads it again

- **WHEN** `var c = new Counter(); var hits = 0; for (var i = 0; i < 3; i++) if (c is { Value: 2 or 1 }) hits++; return c.Reads * 10 + hits;` runs
- **THEN** it answers 33, as .NET does, where the answer was 63

#### Scenario: A member nobody can observe being read

- **WHEN** `var p = new Pt(1, 2); return p is { X: 1 or 2 };` is transpiled, `Pt` a positional record
- **THEN** the test reads `p.x` where it compares it, and holds nothing

#### Scenario: A member of .NET's an exception of the app's answers for

- **WHEN** `Exception x = new Loud(); var hit = x is { Message: "a" or "b" }; return Tally.N * 10 + (hit ? 1 : 0);`
  runs, `Loud` an exception of the app's whose `Message` counts its reads in `Tally.N` and answers "b"
- **THEN** it answers 11, as .NET does, where the answer was 21

#### Scenario: The count of a collection of the app's

- **WHEN** `IReadOnlyCollection<int> x = new Bag(); var hit = x is { Count: 1 or 3 }; return Tally.N * 10 + (hit ? 1 : 0);`
  runs, `Bag` a collection of the app's whose `Count` counts its reads in `Tally.N` and answers 3
- **THEN** it answers 11, as .NET does, where the answer was 41

#### Scenario: A member no class of the build answers for

- **WHEN** `IReadOnlyList<int> xs = new List<int> { 1 }; return xs is { Count: 1 or 3 };` is transpiled in a build where no
  class implements an interface of .NET's
- **THEN** the test holds the count it reads, since a build that comes after may hand it such a class

#### Scenario: A member mentioned once

- **WHEN** `return xs is { Count: > 0 };` over an `IReadOnlyList<int>`, and `return c is { Value: 2 };` over a `Counter` whose
  `Value` is a getter of the app's, are transpiled
- **THEN** each test reads the member where it compares it, and holds nothing

### Requirement: An app's Equals is asked every time .NET asks it

An `Equals` the app wrote SHALL run wherever .NET calls it, a value compared with itself included: an instance call through a base or `object`, a member compared inside a record's or a struct's twin, `EqualityComparer<T>.Default`, a collection's search (`List<T>.Contains`, `IndexOf`, `Remove`, an array's, a `HashSet<T>`'s and a `Dictionary<TKey, TValue>`'s key), `Distinct`, and a tuple's, an anonymous object's and a `KeyValuePair`'s member. Only a record's synthesized `Equals` SHALL answer a value compared with itself at its reference check, as .NET's does.

#### Scenario: A value compared with itself

- **WHEN** a program evaluates `object o = c; o.Equals(o)` over a class whose `Equals` counts its calls
- **THEN** the answer is True and the count is 1, as in .NET

#### Scenario: An Equals that refuses itself

- **WHEN** a program evaluates `new List<Refuses> { r }.Contains(r)` over a class whose `Equals` answers false
- **THEN** the answer is False, as in .NET

### Requirement: A call through IEquatable of another type reaches the method it binds

A call through `IEquatable<U>` in generic code SHALL reach the `Equals` the contract binds for the other value's type, where a class implements the interface for several types, its own among them. The class SHALL carry the test of each of its types, as `x is T` writes it, the narrower first, and the type no value tells SHALL be the one taken when no other matches. A class of the same assembly SHALL be asked by the name it declares, so that the module of the class that asks imports none for a test. Types whose values the browser holds alike SHALL be left to `Equals(object)`.

#### Scenario: A class that answers several types

- **WHEN** a program evaluates `Same<Multi, int>(m, 1)` and `Same<Multi, string>(m, "a")` through `static bool Same<T, U>(T a, U b) where T : IEquatable<U> => a.Equals(b)`
- **THEN** each answers what the method for its type answers, as in .NET

#### Scenario: A decimal, over the served runtime

- **WHEN** a class is `IEquatable<decimal>` and `IEquatable<string>`, and a program evaluates `Same(priced, 5m)` over the served set
- **THEN** its `Equals(decimal)` answers

#### Scenario: A class that answers its own type and others

- **WHEN** a record struct is `IEquatable<Tag>` and `IEquatable<decimal>`, and a program evaluates `Same(tag, 5m)` and `Same(tag, new Tag(5))`
- **THEN** each answers what the method for its type answers, as in .NET

#### Scenario: A record that is IEquatable of a string

- **WHEN** a record is `IEquatable<string>`, and a program hands it a record of its own type through `T : IEquatable<U>`
- **THEN** their members are compared, as in .NET

#### Scenario: A class and its base

- **WHEN** a class is `IEquatable<Plain>` and `IEquatable<Derived>`, and a program hands it a `Derived` held as one
- **THEN** its `Equals(Derived)` answers, as in .NET

#### Scenario: A base that answers for the classes derived from it

- **WHEN** `Figure` is `IEquatable<Figure>`, `IEquatable<Round>` and `IEquatable<Boxy>`, both derived from it, and a program hands it a `Round`
- **THEN** its `Equals(Round)` answers, as in .NET

#### Scenario: A test that names a class whose base reaches the one that asks

- **WHEN** a page enters by `Aspect`, whose module reaches `Badge`, and `Badge` is `IEquatable<Disc>` and `IEquatable<int>`, where `Disc` derives from `Aspect`
- **THEN** the page loads, and `Badge` answers a `Disc` by its `Equals(Disc)`

#### Scenario: Two forms of one generic type

- **WHEN** a class is `IEquatable<Slot<int>>`, `IEquatable<Slot<string>>` and `IEquatable<int>`, and generic code hands it a `Slot<string>`
- **THEN** its `Equals(object)` answers, and neither method is handed the other's value

### Requirement: Two delegates compare by target and method

Two delegates SHALL be equal when they have the same target and the same method, however they were made and whichever way C# names the method: `==`, `!=`, `Equals`, `object.Equals`, a collection's search and a dictionary's key SHALL find them equal, and `-=` SHALL remove a handler made from the same method group again. That holds for a method a twin carries, for one of .NET's own, an extension's and `base.M`, for a static method named bare or by its class, and for a handler written in an object initializer, which SHALL be the value its expression is, null included. Two overloads SHALL be two methods, and so SHALL one method of a generic interface an object implements for two types, and the `Deconstruct` of a record and of the record it derives from. A delegate over a value SHALL be one of its own each time it is made, as .NET boxes the value each time, a struct generic code knows by a type parameter included. In generic code, a group of a method whose type argument is a type parameter, or of a generic interface's method that names one, MAY be a delegate of its own each time, and a group of a member `object` declares MAY be a delegate of its own for each type its receiver is known by.

Two delegates of several handlers SHALL be equal when their handlers are, one by one and in order. `+` and `+=` of a delegate SHALL combine invocation lists as `Delegate.Combine` does, and `-` and `-=` SHALL take away the last run of handlers that is the whole list on the right, and nothing where that run is not there, as `Delegate.Remove` does. A delegate of several handlers that nothing holds SHALL be let go though its handlers live, and a target SHALL be let go though delegates were made over it.

#### Scenario: A method group made twice

- **WHEN** a program evaluates `Func<int> m1 = b.M; Func<int> m2 = b.M; m1 == m2`
- **THEN** the answer is True, as in .NET

#### Scenario: A handler removed by its method group

- **WHEN** a program adds `c.OnClick` to an event, removes `c.OnClick` again and raises the event
- **THEN** the handler does not run, as in .NET

#### Scenario: Two handlers removed by one delegate

- **WHEN** a program evaluates `Action all = a + b + c; all -= a + b; all();`
- **THEN** only `c` runs, as in .NET

#### Scenario: A run of handlers that is not there

- **WHEN** a program evaluates `Action all = a + b + c; all -= a + c; all();`
- **THEN** `a`, `b` and `c` run, as in .NET

#### Scenario: Two delegates of the same handlers

- **WHEN** a program evaluates `a + b == a + b`, `a + b == b + a` and `new HashSet<Action> { a + b, a + b }.Count`
- **THEN** the answers are True, False and 1, as in .NET

#### Scenario: A handler that is one of .NET's own methods

- **WHEN** a program evaluates `held += list.Clear; held -= list.Clear;` and runs what is held
- **THEN** `held` is null and the list keeps its items, as in .NET

#### Scenario: One interface of two types

- **WHEN** a program makes `n.Equals` and `s.Equals` of one object held as `IEquatable<int> n` and as `IEquatable<string> s`
- **THEN** each calls the method of its own type, and the two are not equal, as in .NET

#### Scenario: The parts of a record and of its base

- **WHEN** a program makes `b.Deconstruct` and `d.Deconstruct` of one object, held as the record `B(int X)` and as the record `D(int Y)` that derives from it
- **THEN** each hands out the member of its own record, as in .NET

#### Scenario: A struct in generic code

- **WHEN** `static bool Closes<T>(T item) where T : IDisposable` compares two delegates of `item.Dispose`, for a class and for a struct
- **THEN** the answers are True and False, as in .NET

#### Scenario: A static method by its class's name

- **WHEN** a class subscribes `Hear` to an event by its bare name and removes `Solo.Hear`
- **THEN** the handler does not run, as in .NET

#### Scenario: A handler in an object initializer

- **WHEN** a component builds `new ScrollView(child) { OnScrolled = Handle }` twice, and `{ OnScrolled = Given() }` where `Given()` answers null
- **THEN** the two handlers are equal, and the third setting is null, as in .NET

### Requirement: A ref or out argument's element is taken once

A place passed as a `ref`, an `out` or an `in` argument, an element of an array of any rank, a field or an item of a
tuple, with a `!` after it or none, SHALL have its receiver and its position evaluated once, where the argument is
written, and every read and write of the parameter SHALL go through that one receiver and position, whether an element is
counted from the end or from the start, and whatever the method, another argument or a function it reaches does to the
names the place is written with. What the call evaluates before it, the receiver, the delegate it calls and the arguments
written ahead of it, SHALL be evaluated before it where one of them runs code or reads what a later one changes, and what
an argument written after it writes in that place SHALL be what the method reads there. The position of an element of
an array SHALL be checked before the call, as .NET checks it.

#### Scenario: A ref element counted from the end

- **WHEN** `Twice(ref Get()[^1])` runs over `{ 1, 2 }`, `Twice` doubling its parameter
- **THEN** the array holds `1,4` and `Get` ran once, as in .NET; it ran twice

#### Scenario: A ref element whose position steps

- **WHEN** `Twice(ref a[i++])` runs over `{ 1, 2, 3 }` with `i` at 0
- **THEN** the array holds `2,2,3` and `i` is 1, as in .NET

#### Scenario: Two ref elements of calls

- **WHEN** `Swap(ref Get()[^1], ref Get()[0])` runs over `{ 1, 2, 3 }`
- **THEN** the array holds `3,2,1` and `Get` ran twice, in order, as in .NET

#### Scenario: A method that moves the index

- **WHEN** `Step(ref Line[N])` runs with `N` at 0, `Step` raising `N` and adding 5 to its parameter
- **THEN** `Line[0]` is 5, as in .NET; the call wrote `Line[1]`

#### Scenario: A method that replaces the object

- **WHEN** `Replace(ref Cell.V)` runs, `Replace` assigning another object to `Cell`
- **THEN** the object the call named is written, as in .NET; the new one was

#### Scenario: A call written before the place

- **WHEN** `Add(Next(), ref Line[N])` runs, `Next` raising `N`
- **THEN** the element at the raised `N` is written, as in .NET, and the same of `Put(Next(), out a[^1])` and of
  `Take(i, ref g[0, i--])` over a rectangular array, which failed the build with EQ1004

#### Scenario: A delegate an argument replaces

- **WHEN** `step(Next(), ref a[i])` runs, `Next` assigning another delegate to `step` and raising `i`
- **THEN** the delegate `step` held before `Next` ran is called, as in .NET, and the same of a delegate in a field or a
  property

#### Scenario: An item of a tuple

- **WHEN** `Step(ref Pairs[N].A)` runs with `N` at 0 over an array of `(int A, int B)`, `Step` raising `N`
- **THEN** the item of `Pairs[0]` is written, as in .NET; the one of `Pairs[1]` was

#### Scenario: An element said not to be null

- **WHEN** `named.TryGetValue("a", out names[0, 1]!)` runs over a `string[,]`
- **THEN** the element is written, as it is without the `!`

#### Scenario: A call written after a reference

- **WHEN** `AddTo(ref Line[1], Bump())` runs, `Bump` writing `Line[1]`
- **THEN** the method reads the value `Bump` wrote, as in .NET; it read the one before

#### Scenario: A place nothing moves

- **WHEN** `Swap(ref cells[i], ref cells[j])` runs over locals no other code writes
- **THEN** the call is one expression that evaluates each name once, and holds nothing before it

#### Scenario: An element past the array's end

- **WHEN** `Swap(ref cells[3], ref cells[0])` runs over an array of three
- **THEN** `IndexOutOfRangeException` is thrown and `Swap` does not run

### Requirement: A value held as object keeps the type its answers depend on

An enum member and a float boxed into `object`, `ValueType`, `Enum` or an interface SHALL keep their .NET type in the
browser: their `Equals`, `GetHashCode` and `ToString`, a type pattern, a constant pattern, a `switch` over the boxed
value, an unboxing cast, `Convert` and the `Enum` statics that take an `object` SHALL answer as .NET's do, and JSON
SHALL write the value as it was written before it was boxed. `HasFlag` and `CompareTo` on a member held as `Enum`, and
`HasFlag` with a flag held as `Enum`, SHALL answer as .NET's do, a value of another enum refused with .NET's
ArgumentException, and so SHALL `CompareTo` of a member or a float handed a boxed value. What a pattern binds, tests and
relates after it has narrowed a boxed value to an enum or a float SHALL be the value out of its box, and an order by a
boxed key SHALL be by its number. A spread SHALL convert each element to the collection's element type, a static that
starts as a constant SHALL be boxed as any other value is, and so SHALL the receiver of an extension over `Enum`,
`object` or an interface called through `?.`. A value held as `ValueType` or `Enum` SHALL equal a string or another
reference type's value, which the type of the argument says it is, only where an `Equals(object)` the app wrote for its
struct says so. `IComparable.CompareTo` SHALL be refused by the build, since a char and a string of one character are one
text in the browser and .NET orders them apart. A `List<T>` and a `T[]` held as `object` SHALL compare and hash by
reference, and a value tuple by its elements. An anonymous object SHALL never equal a value of another type that
has the same members.

#### Scenario: A boxed member is not a string of its name

- **WHEN** browser-side code runs `Enum.IsDefined(typeof(Status), (object)"pending")` and `(Status)(object)"pending"`
- **THEN** the first answers false and the second throws an InvalidCastException, as in .NET; they answered true and the member

#### Scenario: A boxed float and a boxed member print as .NET prints them

- **WHEN** browser-side code writes `object o = 0.1f;` and `object e = Tone.Warm;` into text
- **THEN** they print `0.1` and `Warm`, as in .NET; they printed `0.10000000149011612` and `warm`

#### Scenario: Two lists held as object

- **WHEN** browser-side code compares `object a = new List<int> { 1 }, b = new List<int> { 1 };` with `a.Equals(b)`
- **THEN** it answers false, as in .NET, and `new HashSet<object> { a, b }` holds two; it answered true and one

#### Scenario: A value held as data and an anonymous object

- **WHEN** browser-side code runs `Color.White.Equals((object)new { R = (byte)255, G = (byte)255, B = (byte)255, A = (byte)255 })`
- **THEN** it answers false, as in .NET; it answered true

#### Scenario: A member and a float held as an interface

- **WHEN** browser-side code writes `IFormattable f = Tone.Cool;` and `IFormattable g = 0.1f;` into text, and asks `f.ToString("D", null)`
- **THEN** they print `Cool`, `0.1` and `1`, as in .NET; they printed `cool`, `0.10000000149011612` and `cool`

#### Scenario: An unboxing from an interface

- **WHEN** browser-side code runs `(Tone)c` and `c is Other` over `IComparable c = Tone.Cool;`
- **THEN** the first gives `Cool` and the second false, as in .NET; the first threw an InvalidCastException and the second answered true

#### Scenario: A pattern that goes on after the type

- **WHEN** browser-side code asks `c is Tone { } t && t == Tone.Cool`, `c is Tone and Tone.Cool` and `c is > Tone.Warm` over `IComparable c = Tone.Cool;`
- **THEN** each is true, as in .NET

#### Scenario: A spread into an interface

- **WHEN** browser-side code runs `List<IComparable> all = [.. tones];` over a `Tone[]` and asks `all[0] is Tone`
- **THEN** the answer is true, as in .NET

#### Scenario: A static of an interface

- **WHEN** browser-side code asks `C is Tone` over `static readonly IComparable C = Tone.Cool;`
- **THEN** the answer is true, as in .NET

#### Scenario: An extension through a null-conditional

- **WHEN** browser-side code runs `t?.IsTone()` over `Tone? t = Tone.Cool` and `static bool IsTone(this Enum value) => value is Tone`
- **THEN** it answers true, as in .NET, and null for a `t` that is null

#### Scenario: A char held as ValueType beside a text

- **WHEN** browser-side code runs `v.Equals("a")` and `v.Equals('a')` over `ValueType v = 'a';`
- **THEN** the first answers false and the second true, as in .NET

#### Scenario: A struct whose Equals takes a text

- **WHEN** browser-side code runs `v.Equals("a")` over `ValueType v = new Code("a");`, where `Code` overrides `Equals(object)` and accepts a string of its text
- **THEN** it answers true, as in .NET: the struct's own `Equals` is asked

#### Scenario: A member held as Enum

- **WHEN** browser-side code runs `e.HasFlag(Perm.Write)`, `e.CompareTo(Perm.None)` and `e.HasFlag(Tone.Cool)` over `Enum e = Perm.Read | Perm.Write;`
- **THEN** the first answers true, the second a positive number, and the third throws an ArgumentException naming both enums, as in .NET; the build refused all three

### Requirement: An int and a long wrap in the default context as .NET wraps them

This requirement covers an `int`, `long`, `uint` and `ulong` result of `+`, `-`, `*` or `<<`, of a
negation, increment or decrement, and of a compound assignment.
- In C#'s default context such a result SHALL wrap to its type's width, as it does in `unchecked` and
  as .NET wraps it.
- In a `checked` context it SHALL throw `OverflowException`.
- A constant C#'s compiler folded outside `unchecked` SHALL be written as the operation, without a
  wrap, since it is in range.

#### Scenario: An int past its maximum

- **WHEN** `int m = int.MaxValue; return m + 1;` runs
- **THEN** it answers -2147483648, as .NET does; it answered 2147483648

#### Scenario: A hash written without unchecked

- **WHEN** `int h = 17; foreach (var c in "eQuantic") h = h * 31 + c; return h;` runs
- **THEN** it answers what .NET answers, the product's low bits included

#### Scenario: A long past its maximum

- **WHEN** `long l = long.MaxValue; return (l + 1).ToString();` runs
- **THEN** it answers "-9223372036854775808", as .NET does

#### Scenario: A step a void lambda holds

- **WHEN** `int c = int.MaxValue; Action step = () => c++; step(); return c;` runs
- **THEN** it answers -2147483648, and the module writes the step as an assignment

#### Scenario: A folded constant

- **WHEN** `var r = -5;` is compiled
- **THEN** the module writes `let r = -5;`

### Requirement: A function that reaches itself declares its return

A method or a local function whose body reaches itself through its calls, directly or through other functions, SHALL
declare in its twin the return C# declares: a task as the promise of its argument, and a reference C# lets be null as
one that may be. A function that returns nothing SHALL say so only when its body is an expression of no value. Every
other return SHALL be left to inference.

#### Scenario: A method that calls itself

- **WHEN** a method returning `int` calls itself in its body
- **THEN** its twin declares `: number`, and the runtime's `tsc` reads the module without TS7023 or TS7022

#### Scenario: Two methods that call each other

- **WHEN** `IsEven` calls `IsOdd` and `IsOdd` calls `IsEven`
- **THEN** both twins declare `: boolean`

#### Scenario: A method that does not reach itself

- **WHEN** a method calls no function that calls it back
- **THEN** its twin declares no return

### Requirement: A parameter its body never reads takes an underscore

A parameter of a method, a local function, a lambda or an anonymous method that its body never reads SHALL cross with an
underscore in front of its name, in its place, so the function keeps its arity. The name SHALL meet no other name the
function holds, and a name that starts with an underscore SHALL keep it when nothing else holds it. An anonymous
method's parameters SHALL say their types.

#### Scenario: A lambda that ignores its argument

- **WHEN** an app writes `Action<bool> hear = hasFocus => _heard++`
- **THEN** its twin is `(_hasFocus: boolean) => …`, the runtime's `tsc` reads it without TS6133, and it runs as C# does

#### Scenario: Two discards

- **WHEN** a lambda is written `(_, _) => 7`
- **THEN** its parameters cross as `_` and `__`, and the lambda answers 7 as C# does

### Requirement: An unboxing refuses a value of another type

An explicit unboxing conversion the bound tree shows SHALL refuse, with .NET's InvalidCastException and at the
point C# runs it, a value that cannot be a boxed value of its target type: for an integer, a value that is not
an integer of the target's kind inside its range; for a `double` and a `float`, a value that is not a number;
for a `decimal`, a value that is not a decimal; for a `char`, a value that is not one UTF-16 code unit; for a
`bool`, a value that is not a boolean; for an enum, a value that is not of its underlying type; and for a struct
or a record struct of the app's, a value that is not an instance of it. A nullable target SHALL let null
through and check a value as its underlying type is checked, and a target that is not nullable SHALL refuse
null with a NullReferenceException. A value the browser holds alike for two types SHALL pass: an int and a
double of one value are one number, and a char and a string of one character one string.

#### Scenario: An unboxing named before an argument written after it

- **WHEN** browser-side code runs `Calls.Pair(b: (int)o, a: Seq.Int(1))` over `object o = "text"`, inside a `try`
  that catches the InvalidCastException
- **THEN** the unboxing throws before `Seq.Int(1)` runs, as in .NET; the twin passed the string on and ran it

#### Scenario: A fraction is no int

- **WHEN** browser-side code unboxes `object o = 1.5;` with `(int)o`, `(int?)o` and `(Tone)o`
- **THEN** each throws an InvalidCastException, as in .NET; each handed `1.5` on

#### Scenario: A struct of the app's takes only itself

- **WHEN** browser-side code unboxes `object o = new Duo(1);` with `(Point)o`, and `object p = new Point(3);` with `(Point)p`
- **THEN** the first throws an InvalidCastException and the second gives the point, as in .NET

#### Scenario: What the browser holds alike

- **WHEN** browser-side code unboxes `object o = 2;` with `(double)o`
- **THEN** it gives `2`, where .NET throws: an int and a double of one value are one number in the browser, the
  limit the wiki states

### Requirement: A method group of a call lowered by its type argument is the delegate its call is

A method group of a method whose call the build lowers with what its type argument names, a read of a
theme's value (`Value<T>`, `Get<T>`) and a lookup of an inherited value (`DependOn<T>`, `Find<T>`),
SHALL be the delegate its call is: the call as the build translates it, made when the delegate is
called, on the receiver read once when the delegate was made. Where the call is refused, the group
SHALL be refused with the call's diagnostic, reported where the group is written.

#### Scenario: A group of a theme's read

- **WHEN** `Func<Inks> read = context.Theme.Value<Inks>` is made and called
- **THEN** the browser's call carries the record's full name and its twin, and answers what
  `context.Theme.Value<Inks>()` answers

#### Scenario: A group of an inherited lookup

- **WHEN** `Func<Theme?> scope = context.Find<Theme>` is made and called under a `Theme`
- **THEN** it answers that `Theme` in the browser, where it answered nothing: the call it made named
  no twin

#### Scenario: A group whose call is refused

- **WHEN** `Func<Tints> read = context.Theme.Value<Tints>` is made over a record of a package that
  carries no sources
- **THEN** the build fails with EQ2020 at the group

### Requirement: A rectangular array holds every element

A rectangular array, `T[,]` and every higher rank, SHALL hold one element for each place its dimensions name. Created by
its sizes, each element SHALL be its type's default, a struct's each its own. Created by its values, each SHALL be the
value written at its place, and a size written beside them SHALL be its dimension's length where no row says it. Every form C# reads or writes an element by SHALL reach that element alone, its receiver and
its indexes evaluated once: a read, an assignment, a compound one, a step, `??=`, `?[…]`, a deconstruction's target, and
a `ref` or an `out` argument. An index outside its own dimension SHALL throw `IndexOutOfRangeException`, and a negative
size `OverflowException`, in .NET's words.

#### Scenario: Created by its sizes, then written

- **WHEN** `var g = new int[2, 3]; g[1, 2] = 5; return g[1, 2] + "|" + g[0, 2];`
- **THEN** it answers `5|0`, as .NET does, where the write threw

#### Scenario: A size beside no row

- **WHEN** `var g = new int[0, 3] { }; return g.GetLength(0) + "|" + g.GetLength(1);`
- **THEN** it answers `0|3`, as .NET does

#### Scenario: An array of structs

- **WHEN** `var g = new Dot[2, 2]; g[0, 0].X = 4; return g[0, 0].X + "|" + g[0, 1].X;` over a struct `Dot`
- **THEN** it answers `4|0`

#### Scenario: Indexes that run code

- **WHEN** `g[Next(), Next()] += 10` over `{ { 1, 2, 3 }, { 4, 5, 6 } }`, `Next` answering 0 and then 1
- **THEN** `g[0, 1]` is 12, and `Next` ran twice

#### Scenario: An element handed by reference

- **WHEN** `int.TryParse("12", out g[0, 1])` and `Swap(ref g[0, 0], ref g[0, 1])`
- **THEN** each writes the element it names

#### Scenario: A column past its row

- **WHEN** `g[0, 3]` of a `new int[2, 3]`
- **THEN** it throws `IndexOutOfRangeException`, where a flat position alone would answer the next row's first element

### Requirement: A type test of a rectangular array asks what the value is held as

A type test of an array of more than one dimension, by `is`, `as`, a pattern or `OfType`, SHALL answer whether the value is
null where the type it is held as is that array's, or one C# converts to it by reference (`string[,]` asked for
`object[,]`), and SHALL never ask for a JavaScript array, which the runtime's class is not. Over any other value it SHALL
fail the build with EQ2004 naming the type, as a test of an array of one dimension does over a value that does not say what
its elements are.

#### Scenario: A member that may be null

- **WHEN** `Late is int[,] grid` over a member `int[,]? Late` that holds `{ { 1, 2 } }`
- **THEN** it is true and `grid[0, 1]` is 2, and it is false while the member holds null

#### Scenario: A test over an object

- **WHEN** a component writes `o is int[,]` or `o as int[,]` of an `object`
- **THEN** the build fails with EQ2004 naming the type and saying why no test can tell it, where the refusal named a package

### Requirement: A text added to a target that holds none starts from the empty text

A `+=` whose operator is C#'s concatenation SHALL leave its target holding the text .NET leaves there, whatever the target is
(a variable, a field, a property, an element, an entry, a `ref` parameter, a member behind `?.`, an `object`) and whatever is
added: a null target SHALL count as the empty text, and its receiver and its index SHALL be evaluated once, in a tuple's element, in
parentheses and at the end of a path behind `?.` alike. A target known to hold a text SHALL keep JavaScript's own `+=`.

A `string` SHALL be added, or read into a text, as it is only where the build proves it holds one, by what makes it, and SHALL be read as
itself or as the empty text everywhere else, whatever its type says and whatever C#'s flow analysis says of it. These are proofs:

- a constant that is not null, a concatenation and an interpolated string,
- what a member of .NET's declared to answer a `string` answers, unless a type of the app's may override it (`Exception.Message`) or it hands
  on what the app gave it, a `T` (`list[0]`) or a tuple's item,
- a method, a getter or a conversion of the app's that nothing overrides, each `return` of which hands back a proved text,
- a variable each of whose values is a proved text, an element of an array written in the loop or of one .NET answers (`text.Split(' ')`), what a
  pattern that takes no null named (`o is string s`), or a value C# says may be null where its flow analysis says the variable holds none, which
  a test of the variable settled. A `!` SHALL settle nothing, in the read (`s!`) or in a value the variable takes (`s = s!`), and nor SHALL a type
  that says a null never arrives, an array's (`new string[] { Find() }`) or a parameter's marked `[DisallowNull]`, or what an annotation says: a
  comparison with a value that may hold none (`s == parts[0]`) or by an operator the app writes, an `Equals`, a value that fills a parameter marked
  `[NotNull]` or `[NotNullWhen]`, a method of the app's marked `[DoesNotReturn]`, and a value that fills one marked `[DoesNotReturnIf]`,
  `Debug.Assert`'s among them. A value fills a parameter as an argument, as the receiver of an extension, as the operand of an operator or of a
  type's own conversion, in an `await` and in a loop, and a parameter of .NET's SHALL be believed only where no type of the app's may answer in its
  place (`IParsable<T>.TryParse`). A variable that a lambda or a local function shares and that is written after its declaration SHALL be proved by
  its values alone, and one held by reference, or that a `ref` local names, by nothing,
- a conditional, a `switch`, a `??`, a cast and an assignment, by the values they hand on, a type's own conversion on the left of a `??` among
  them. An `as` proves a text only of a text. A `throw` in the place of a value hands on none. A value a type's own conversion made SHALL be what
  that conversion answers, in an assignment, a deconstruction and a loop alike, and never the object it was made from.

An object added to a text, or read into one, SHALL be read as itself or as the empty text wherever nothing proves it is there, whatever its type says:
one the code makes, `this`, one a pattern named, one a `catch` caught and one a test of its variable settled are there.

A type's own conversion to a text SHALL be what is added, a class's and a struct's alike, and a null of a nullable struct
SHALL be converted to a null, with no call to the operator, which adds nothing. On the left of a `??` it SHALL run over the
value alone, once, and what it answers SHALL be the answer, a null included. A nullable number converted by a type's own
operator SHALL reach it as the type the operator takes, wherever C# writes no cast: a `foreach`, a tuple, a spread.

A write behind `?.` of a member of a value, a tuple or a struct, SHALL leave every other name of that value as it was,
whatever the path to it goes through, a property, a list or an index that is worked out, each read once. One that reaches
its object through a dictionary's entry or an indexer of the app's SHALL read it as .NET reads it, a key that is not there
throwing.

#### Scenario: A null text

- **WHEN** `string? s = null; s += "a";` runs
- **THEN** `s` is `a`, as in .NET; it was `nulla`

#### Scenario: A number added to a null text

- **WHEN** `string? s = null; s += 1; s += 2;` runs
- **THEN** `s` is the text `12`, as in .NET; it was the number 3

#### Scenario: An element nothing was written to

- **WHEN** `var parts = new string[2]; parts[0] += "a";` runs in code with nullable annotations on
- **THEN** `parts[0]` is `a`, as in .NET; it was `nulla`

#### Scenario: A field another method writes

- **WHEN** `_log = "x"; Clear(); _log += "a";` runs over a `string? _log` that `Clear` sets to null
- **THEN** `_log` is `a`, as in .NET, where C#'s flow analysis still takes it for a text

#### Scenario: A record held in a field that is replaced

- **WHEN** `if (_p.Nick is null) return ""; Swap(); return "x" + _p.Nick;` runs over a record whose `Nick` is a `string?`, and
  `Swap` puts another record, whose `Nick` is null, in `_p`
- **THEN** it answers `x`, as in .NET; it was `xnull`

#### Scenario: A null of a struct with a conversion to a text

- **WHEN** `Email? e = null; return "a" + e;` runs over a struct with an implicit conversion to `string`
- **THEN** it answers `a`, as in .NET, and the operator is not called

#### Scenario: A type's own conversion on the left of a `??`

- **WHEN** `Email? e = new Email("a"); return "x" + (e ?? "d");` runs over a struct with an implicit conversion to `string`
- **THEN** it answers what the conversion does; it was the struct's name

#### Scenario: A value of a property's object written behind a guard

- **WHEN** `var copy = b.Next.Pair; b?.Next.Pair.N = 5;` runs, `Next` a property and `Pair` a tuple
- **THEN** `copy.N` is as it was and `b.Next.Pair.N` is 5; the write was lost

#### Scenario: A pair written behind a guard

- **WHEN** `var copy = b.Pair; b?.Pair.Name += "a";` runs
- **THEN** `copy.Name` is what it was, as in .NET

#### Scenario: A target reached through a call

- **WHEN** `Get().Field += "a"` runs over a null field
- **THEN** the field is `a` and `Get` ran once, as in .NET

#### Scenario: A path behind a guard whose getter answers another object each time

- **WHEN** `b?.Current.Field += "a"` runs
- **THEN** `Current` is read once, and the text is added to the field of the object it answered

#### Scenario: A text built in a loop

- **WHEN** `var s = ""; foreach (var part in text.Split(' ')) s += part;` is written
- **THEN** the loop writes `s += part`, and over a `List<string>`, which may hold a null, `s += part ?? ''`

#### Scenario: A text its type says is never null

- **WHEN** `new Forgiven().Name + "a"` runs over `class Forgiven { public string Name = null!; }`, and `_first = parts[0]; _first += "a";` over
  `var parts = new string[2]` and a field `string _first`
- **THEN** each answers `a`, as .NET does; each answered `nulla`

#### Scenario: An element handed on by a member

- **WHEN** `One + "a" + this[1]` runs over `string One => _v[0]` and `string this[int i] => _v[i]`, `_v` a `new string[2]`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A null in a loop, a query and an `out`

- **WHEN** `foreach (var (a, i) in new[] { ("x", 1), (null!, 2) }) s += a + i;` runs, `Select(x => x + "a")` over a `new string[2]`, and a text
  added to what a local function wrote to an `out string` from an array's element
- **THEN** they answer `x12`, `a` twice and `a`, as .NET does

#### Scenario: A test that rests on an annotation

- **WHEN** `string? s = None(); var parts = new string[1]; if (s == parts[0]) return s + "a";` runs, over a `None` that answers null
- **THEN** it answers `a`, as .NET does, where C#'s flow analysis takes `s` for a text

#### Scenario: A receiver and an operand an annotation speaks of

- **WHEN** `s.HasWords() ? s + "a" : ""` runs over a null `s` and `extension([NotNullWhen(true)] string? s) { public bool HasWords() => true; }`, and
  `new Guard(s != null); return s + "a";` over a constructor whose parameter is marked `[DoesNotReturnIf(false)]` and that throws nothing
- **THEN** each answers `a`, as .NET does; each answered `nulla`

#### Scenario: A parameter that says no null is handed to it

- **WHEN** `static string Of([DisallowNull] string? s) => s + "a";` is called as `Of(null!)`
- **THEN** it answers `a`, as .NET does

#### Scenario: A type's own conversion that answers none

- **WHEN** `string x = shape; return x + "a";` runs, and `(string x, int n) = (shape, 1); return x + "a";`, over a class whose implicit conversion to
  `string` answers a null
- **THEN** each answers `a`, as .NET does

#### Scenario: An array written in a loop that says it holds no null

- **WHEN** `foreach (var x in new string[] { Find() }) s += x + "a";` runs over a `Find` that answers a null
- **THEN** `s` is `a`, as in .NET

#### Scenario: An object that is not there

- **WHEN** `xs[0] + "a" + $"{xs[0]}"` runs over `var xs = new Shape[1]`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: Another object read as a text

- **WHEN** `object o = 5; var s = o as string; return s + "a";` runs
- **THEN** it answers `a`, as .NET does

#### Scenario: A null forgiven

- **WHEN** `string? s = None(); s = s!; return s + "a";` runs, and `return s! + "a"`, over a `None` that answers null
- **THEN** each answers `a`, as .NET does

#### Scenario: A tuple's item

- **WHEN** `(parts[0], 1).Item1 + "a"` runs over `var parts = new string[1]`, and `t.Error + "a"` over `var t = (_state.Error, 2)`, whose `Error` holds null
- **THEN** each answers `a`, as .NET does

#### Scenario: A state replaced after it was asked

- **WHEN** `if (_state.Error is null) return ""; Load(); var s = _state; return "E:" + s.Error;` runs over a record whose `Error` is a `string?`, and
  `Load` puts another record, whose `Error` is null, in `_state`
- **THEN** it answers `E:`, as in .NET; it was `E:null`

#### Scenario: A member of the app's that always answers a text

- **WHEN** `Spoken(day) + "a"` is written over `static string Spoken(int day) => $"day {day}"`
- **THEN** it is JavaScript's own `+` of the two, with no guard

### Requirement: A static delegate called by its bare name is called on the type that declares it

A call of a delegate held in a static field or property, written by its bare name, SHALL be a call of that static on
the type that declares it, wherever C# lets the bare name reach it: an instance method, a lambda, a derived class, and a
class that names it by `using static`. A delegate held on the instance SHALL be called on the instance, and one in a
local or a parameter by its own name. A static event's bare name SHALL be read, raised and subscribed to on the type that
declares it, in the same places.

#### Scenario: A static field called from an instance method

- **WHEN** `class Tool { static Func<int, int> Twice = n => n * 2; public int Go(int n) => Twice(n); }`
- **THEN** `new Tool().Go(3)` answers 6, as in .NET, where the call was `this.twice(n)` and threw

#### Scenario: A static property reached by using static

- **WHEN** a class under `using static Shelf.Store.Cased` calls `Twice(4)`, a `Func<int, int>` property of `Cased`
- **THEN** it answers 8, as in .NET

#### Scenario: A static event raised from an instance method

- **WHEN** `class Bell { public static event Action<int>? Rang; public void Ring(int n) => Rang?.Invoke(n); }`, and code
  subscribes through `Bell.Rang += h`
- **THEN** `new Bell().Ring(3)` calls `h`, as in .NET, where the event was read off the instance and nothing heard it

### Requirement: An explicit Deconstruct call assigns every out

A call of a positional record's own `Deconstruct`, written with its outs, SHALL evaluate the record once and SHALL assign
each out the record's member of that part's name, reading a discarded part too, whether the record is the build's or the
SDK's. The record SHALL be taken first, then the place each out names, in the order they are written, and only then SHALL
the parts be read and assigned, in the order the record declares them, whatever order names them. A field of a struct or
of a tuple SHALL be written in the variable that holds the value when it is assigned, and SHALL change no other name that
holds the value, the record included. A `Deconstruct` the app wrote SHALL be called. A method group of a record's own `Deconstruct` SHALL fail the build with EQ2004.

#### Scenario: A record's own Deconstruct

- **WHEN** `pair.Deconstruct(out var a, out var b)` runs over `record Pair(int A, int B)` holding 1 and 2
- **THEN** `a` is 1 and `b` is 2, as in .NET, where the browser threw

#### Scenario: Outs named out of order

- **WHEN** `new Pair(1, 2).Deconstruct(B: out c, A: out c)` runs
- **THEN** `c` is 2, since `A` is read and assigned before `B`, as in .NET

#### Scenario: A place another out of the call moves

- **WHEN** `i` is 0 and `new Pair(3, 4).Deconstruct(B: out xs[i], A: out i)` runs
- **THEN** `xs[0]` is 4 and `i` is 3, since the element is taken before `i` is assigned, as in .NET

#### Scenario: Beside an overload the app wrote

- **WHEN** the record also declares `Deconstruct(out int sum)`, and both are called
- **THEN** each call assigns its own outs

#### Scenario: A null-conditional call

- **WHEN** `none?.Deconstruct(out a, out b)` runs over a null record
- **THEN** `a` and `b` keep their values

#### Scenario: A record of the vocabulary

- **WHEN** a page calls `token.Deconstruct(out var light, out var dark)` over a `ColorToken`
- **THEN** both colours are assigned

### Requirement: An out or a ref into a member of a value writes that variable's value alone

A call that takes an `out` or a `ref` naming a member of a mutable struct or of a tuple SHALL change the value of the
variable, field or array element it names, and SHALL leave every other name that holds the value as it was, as an
assignment to that member does.

#### Scenario: A value two variables hold

- **WHEN** `var b = a; Read(out a.X, out a.Y);` runs over a mutable struct
- **THEN** `b.X` and `b.Y` keep what they held, as in .NET, where the browser changed them too

#### Scenario: A value an earlier out of the call hands over

- **WHEN** `put.Deconstruct(out cell, out cell.Value)` runs over `record Put(Cell At, int Value)`
- **THEN** `cell.Value` is the record's `Value`, and `put.At.Value` keeps what it held

### Requirement: A method of the SDK's hands its outs back to an app

A call from an app's code of a method the SDK ships a twin of SHALL answer the method's own value and SHALL assign its
outs and refs, as a call of a method of the app's own does.

#### Scenario: A TryParse of the spreadsheet's

- **WHEN** a page calls `SheetReference.TryParse("??", 10, 10, out var range)`
- **THEN** it answers false, and for `"B2"` it answers true with the range assigned, where it was always true and the
  range had no value

### Requirement: A generic method's bare group is the group its plain name is

A method group written bare with its type arguments SHALL be written as the same method's group without them: the static
of its type, the function of a static class that crosses as functions, the static of a generic class's closed type, or
the instance's method bound to `this`.

#### Scenario: A static generic method

- **WHEN** `Func<int, int> pick = Pick<int>` is made inside the type that declares `static T Pick<T>(T value)`, and called
- **THEN** it answers what `Pick(3)` answers, where the module named `Pick`, which nothing declares

#### Scenario: An instance's generic method

- **WHEN** `Func<string, string> mine = Mine<string>` is made on an object and called
- **THEN** it runs on that object

### Requirement: An empty nullable's GetValueOrDefault is its type's zero

`GetValueOrDefault()` with no argument, over a nullable that holds nothing, SHALL answer the default of the value's type as
the `default` keyword answers it, for every type the browser has a zero of, and a new value each time for a struct that is
not readonly.

#### Scenario: A date, an identifier and a character

- **WHEN** `d.GetValueOrDefault().Year` runs over an empty `DateTime? d`, `g.GetValueOrDefault() == Guid.Empty` over an
  empty `Guid? g`, and `(int)c.GetValueOrDefault()` over an empty `char? c`
- **THEN** they answer 1, true and 0, as in .NET, where the browser threw or answered null

#### Scenario: A struct

- **WHEN** `s.GetValueOrDefault().Row` runs over an empty nullable of `struct Spot { public int Row; }`
- **THEN** it answers 0

#### Scenario: A type parameter

- **WHEN** `x.GetValueOrDefault()` runs over an empty `T? x` in a method generic over a struct `T`, called with an `int`, and
  1 is added to the answer
- **THEN** the sum is 1, though the method is not told what `T` is

### Requirement: What a call hands by reference is the caller's variable

A `ref` and an `out` parameter of a method, a constructor, a local function, a lambda and a delegate, of any type, and
the receiver of an extension over `ref`, a classic one's or an extension block's member's, SHALL be the caller's variable:
what the body writes, a member or the whole, SHALL be in that variable at once, whatever else names the variable while the
body runs and however the body ends, and what it reads SHALL be what the variable holds then. The receiver and the index
the variable is reached through SHALL be evaluated once, in the argument's place among the others. No other name that held
the variable's value SHALL change. A body that hands the parameter on SHALL hand on the same variable. An `out` of a
mutable struct or of a tuple SHALL start as its type's zero whatever the variable held. A static member of an extension
block SHALL take no receiver.

A mutable struct or a tuple the body of a call holds by another name than the reference SHALL be one variable with it: the
struct a method runs on and `this` handed by reference, where the reference names the same variable when the call runs, or
a member of it. What is written by one name SHALL be read by the other while
the body runs, and no name outside the call SHALL change. Two forms SHALL be a build error (EQ2008), each with a local to
hand instead: a reference to a variable the held value is a member of, as in `box.Cell.Both(ref box)`, and one handed to a
parameter whose type is a type parameter under a constraint, since the body may change the value through an interface.

#### Scenario: A number and a text

- **WHEN** `public Stepper(ref int n, int by) { n += by; n++; }` runs as `new Stepper(ref at, 4)` over an `at` of 1
- **THEN** `at` is 6, as in .NET, where the browser left it at 1

#### Scenario: A member written, with another name that held the value

- **WHEN** `var old = cell; Refs.Bump(ref cell);` runs a method that adds 5 to `c.Value`, over a `cell` whose `Value` is 1
- **THEN** `cell.Value` is 6 and `old.Value` is 1

#### Scenario: The whole and then a member of it

- **WHEN** a body runs `(c, c.Value) = (put.At, 5)` over its `ref Cell c` and a `put.At` whose `Value` is 1
- **THEN** the caller's `Value` is 5 and `put.At.Value` is 1

#### Scenario: One variable by two names

- **WHEN** `void Mirror(ref int a, ref int b) { a = 3; b += 1; }` runs as `Mirror(ref at, ref at)`
- **THEN** `at` is 4, in a method as in a constructor

#### Scenario: A variable the body reads by its own name

- **WHEN** `Bump(ref At)` runs a method that adds 5 to its `ref Cell c` and then reads the static `At.Value`, which was 1
- **THEN** it reads 6

#### Scenario: A body that throws after it wrote

- **WHEN** a method writes `c.Value = 5` through its `ref` and throws, and the caller catches
- **THEN** the caller's `cell.Value` is 5

#### Scenario: The struct the method runs on

- **WHEN** `void Both(ref Cell o) { Value++; o.Value += 10; Value++; }` runs as `cell.Both(ref cell)` over a `cell` whose
  `Value` is 1, with `old` declared as `var old = cell;`
- **THEN** `cell.Value` is 13 and `old.Value` is 1, where the browser gave `cell` a new value and left the method writing the
  one before it

#### Scenario: Two elements that may be one

- **WHEN** `cells[i].Take(ref cells[j])` runs, once with `i` and `j` at 1 and once with `j` at 0
- **THEN** the first writes one element by both names and the second two, as in .NET

#### Scenario: An in beside a ref of one variable

- **WHEN** `int RefIn(ref Cell a, in Cell b) { a.Value = 9; return b.Value; }` runs as `RefIn(ref cell, in cell)`
- **THEN** it answers 9

#### Scenario: This, and a body that throws

- **WHEN** a struct's method runs `try { Fail(ref this); } catch { }`, whose body writes `c.Value = 7` and throws
- **THEN** `Value` is 7 in the `catch` and after it

#### Scenario: This, and an argument after it that writes the struct

- **WHEN** a struct's method whose `Value` is 1 runs `Raise(ref this, Value++) * 10 + Value`, whose body adds its second
  argument to `c.Value` and answers it
- **THEN** it answers 33

#### Scenario: A value inside the variable handed

- **WHEN** a component runs `box.Cell.Both(ref box)`
- **THEN** the build fails with EQ2008 and says to hand a local

#### Scenario: Handed on

- **WHEN** a constructor hands its `ref Cell c` on to a method that swaps two of them, and another hands its own to its
  base's constructor, which writes `c.Value = 5`
- **THEN** the callers' variables hold what the method and the base's constructor wrote

#### Scenario: Parameters named otherwise

- **WHEN** `delegate void Handed(ref Cell cell, out int before)` holds the lambda `(ref Cell x, out int seen) => …`, and an
  interface's `Move(ref Cell c, out int n)` is answered by `Move(ref Cell cell, out int seen)`, inherited or not
- **THEN** both calls fill the caller's two variables

#### Scenario: A delegate over ref made of a method that only reads

- **WHEN** `delegate int Raised(ref Cell cell)` holds `static int Read(ref readonly Cell c) => c.Value` and is called over a
  `cell` whose `Value` is 3
- **THEN** it answers 3

#### Scenario: The receiver of an extension

- **WHEN** `var cell = put.At; cell.Add(4);` runs `static void Add(this ref Cell c, int by) { c.Value += by; }`, and
  `cells[i++].Add(4)` runs over an array's element
- **THEN** `cell` and the element hold 5, `put.At.Value` is 1, and `i` stepped once

#### Scenario: A property of an extension block that writes its receiver

- **WHEN** `extension(ref Cell c) { public int Stepped { get { c.Value++; return c.Value; } } }` is read as `cell.Stepped`
- **THEN** it answers the stepped value, and `cell` holds it

#### Scenario: A struct's own value

- **WHEN** `public void Go() { new Wrote(ref this); }` runs a constructor that writes `s.X = 4` through its `ref`
- **THEN** the value `Go` was called on holds 4, and another name that held it before does not

### Requirement: A parameter that is only read is the caller's variable too

An `in` and a `ref readonly` parameter of a method, a local function, a lambda and a delegate, and the receiver of an
extension over `in`, a classic one's or an extension block's member's, SHALL read what the caller's variable holds when it
is read, whoever wrote it since the call began: the body by a `ref` or by the variable's own name, a function it calls, or
an argument written after it. The receiver and the index the variable is reached through SHALL be evaluated once, in the
argument's place among the others. A variable in parentheses or in a `checked` or `unchecked` expression is still the
variable. An argument that names no variable (a literal, a constant, a sum, a call's or a property's answer, one a
conversion changes) and one left out, before a named argument too, SHALL be a value of the parameter's own, evaluated once,
when the call is made, and what a generic body writes on it SHALL NOT show in what it was read from. What the body keeps of
a mutable value, or calls a method that writes on, SHALL be a copy, one of a value inside it included. A delegate it holds
SHALL be called by the parameter's name as the one the variable holds then. The `in` of a constructor, an operator, a
conversion and an indexer SHALL take the value the variable holds when the call is made.

#### Scenario: A variable the call also writes

- **WHEN** `int Twice(ref int n, in int m) { n++; var was = m; n++; return was * 10 + m; }` runs as `Twice(ref n, in n)`,
  or as `Twice(ref n, n)`, over an `n` of 1
- **THEN** it answers 23, as in .NET; it answered 11

#### Scenario: A static the body writes by its own name

- **WHEN** `void Read(in Cell cell) { At.Value = 40; Seen = cell.Value; }` runs as `Read(in At)`
- **THEN** `Seen` is 40, as in .NET

#### Scenario: An argument written after it

- **WHEN** `Both(in i, ++i)` and `Both(i + 1, ++i)` run over an `i` of 1, `Both` answering its two parameters
- **THEN** the first answers 2 and 2, and the second 2 and 2, one because `i` is read when the method reads it and the
  other because the sum was made first

#### Scenario: An element whose index the body moves

- **WHEN** `Read(in a[i])` runs a function that steps `i`, writes `a[0]` and answers its parameter, over an `i` of 0
- **THEN** it answers what was written in `a[0]`

#### Scenario: An argument left out

- **WHEN** `int By(in int by = 5) => by * 2;` runs as `By()` and as `By(3)`
- **THEN** they answer 10 and 6

#### Scenario: Arguments left out before one that is named

- **WHEN** `int Mixed(in int a = 1, int b = 2, in int c = 3) => a * 100 + b * 10 + c;` runs as `Mixed(b: 5)` and as
  `Mixed(c: 9, b: 5)`
- **THEN** they answer 153 and 159, as in .NET

#### Scenario: A variable in a checked expression

- **WHEN** `Later(checked(n), () => n = 5)` runs `int Later(in int a, Action change) { change(); return a; }` over an `n` of 1
- **THEN** it answers 5, as in .NET

#### Scenario: A delegate the body calls

- **WHEN** `int Called(in Func<int, int> f, Action change)` calls `f(1)`, runs `change`, which gives the caller's variable
  another function, and calls `f(1)` again
- **THEN** the second call runs the other function, as in .NET

#### Scenario: What a generic body answers of a value no variable holds

- **WHEN** `var a = Same(all[0]); a.Up();` runs `T Same<T>(in T value) => value;` over a list of a mutable struct
- **THEN** the list's element is what it was, as in .NET

#### Scenario: A value kept by a generic body

- **WHEN** `T Kept<T>(in T value, Action change) { var kept = value; change(); return kept; }` runs over a mutable struct
  that `change` writes a member of
- **THEN** it answers the value from before the write, as in .NET

#### Scenario: An extension's receiver that is only read

- **WHEN** `cell.Asked(() => cell.Value = 4)` runs `static int Asked(this in Cell c, Action change) { change(); return c.Value; }`
- **THEN** it answers 4, and over a `new Cell { Value = 2 }` it answers 2

#### Scenario: A collection's Add that takes its element by in

- **WHEN** `new Bag { 1, 2 }` runs over a `Bag` whose `Add(in int item)` keeps the double of what it is given
- **THEN** the bag holds 2 and 4

### Requirement: Every operator a type declares is called where C# applies it

An operator a type declares in source SHALL be a static of its twin, whatever kind of type it is, a component included, and
whatever the operator, a shift, `&`, `|`, `^`, `true` and `false` included. The binary form, the compound form and the lifted
form SHALL call it. A value of a type that declares `operator true`
SHALL be asked it where C# asks a condition's truth. `a && b` over such a type SHALL answer `a` where `operator false` is
true of it, and `a & b` otherwise. `a || b` SHALL answer `a` where `operator true` is true of it, and `a | b` otherwise. `a` SHALL
be evaluated once, and `b` only where `a` does not decide. Over nullable values the tests SHALL take what is there, null
included, and `&` and `|` SHALL answer null where either value is absent. A compound assignment SHALL convert the value its target
holds to the type the operator takes, and the operator's answer back to the target's type. An operator the twin has no static for SHALL be refused
with EQ1004 where it is applied, and SHALL never be written as JavaScript's own operator. A default member of a generic interface
whose condition asks the interface's own `operator true` SHALL be refused with EQ1008, as one that names a static of it is.

#### Scenario: A component's own operator

- **WHEN** `class Badge : StatelessComponent` declares `public static int operator +(Badge a, int n) => a.Count + n;`, and
  browser-side code computes `new Badge { Count = 2 } + 1`
- **THEN** it is 3, as in .NET, where the twin had no such static and the call threw

#### Scenario: A shift and a bitwise operator

- **WHEN** browser-side code evaluates `a << 2` and `a & b` for a struct whose `operator <<` adds and whose `operator &` adds, over 3 and 2
- **THEN** they answer 5 and 5, as in .NET, where the browser answered 0

#### Scenario: A condition over a type that says when it is true

- **WHEN** `if (answer)` runs over an `Answer` whose `operator true` is false of it
- **THEN** the branch does not run, as in .NET, where every object was true

#### Scenario: The conditional logical operators

- **WHEN** browser-side code evaluates `Of("no") && Of("yes")` over a type whose `operator false` is true of "no"
- **THEN** it answers the first value, and the second is never evaluated, as in .NET

#### Scenario: A compound whose operator answers another type

- **WHEN** `c <<= 2` runs over a struct whose `operator <<` answers an `int` that converts to it implicitly
- **THEN** `c` is the struct the conversion answers, as in .NET, where the browser stored the number

#### Scenario: An operator that writes the value in place

- **WHEN** a page applies `c += 2` to a class that declares `public void operator +=(int n)`
- **THEN** the build fails with EQ1004 at the assignment

### Requirement: A compound assignment behind a null-conditional access computes as one without it

`a?.B op= v` and `a?[i] op= v` SHALL compute what `a.B op= v` and `a[i] op= v` compute over the receiver read once, whatever
the operator, the target's type and what the target is. The types are a type's own operator, a nullable one, a bool, a
fixed-width number, a decimal, an enum, a date and a delegate. The targets are a member of an object, a member of a value a
member holds, a tuple's item, an element of an array, of a rectangular array or of a list, one counted from the end, an entry
of a dictionary or of a type's own indexer, and an event, with accessors or with none, reached through a member or not. A `!`
on the way to the target SHALL change nothing. The receiver and the index SHALL be evaluated once, and nothing after a null
receiver SHALL be.

#### Scenario: A type's own operator behind a null-conditional access

- **WHEN** `h?.M <<= 2` runs over a `Mark` whose `operator <<` adds, and `none?.M <<= 2` over a null receiver
- **THEN** `h.M` is 5 over 3, as in .NET, where the browser stored 0, and the second does nothing

#### Scenario: A number behind a null-conditional access

- **WHEN** `a?[0] += 10` runs over a `byte[]` that holds 250, and `b?[0] /= 2` over an `int[]` that holds 5
- **THEN** they hold 4 and 2, as in .NET, where the browser held 260 and 2.5

#### Scenario: An entry behind a null-conditional access

- **WHEN** `m?["k"] += 5` runs over a dictionary that holds 1 under `k`, and `a?[^1] += 5` over an array that ends in 3
- **THEN** the entry holds 6 and the last element 8, as in .NET, where the build refused both

#### Scenario: A member of a value behind a null-conditional access

- **WHEN** `r?.M.V <<= 2` runs over a field `M` that holds a struct another name was copied from
- **THEN** `r.M.V` is written and the other name's value is as it was

### Requirement: A logical operator over a nullable bool is three-valued

`&`, `|` and `^` over a `bool?`, and their compound assignments, SHALL answer `true`, `false` or null as C# does: `|` true where
either side is true, `&` false where either side is false, and null where a side is absent and the other does not
decide. Both sides SHALL be evaluated, in order. `!` over a `bool?` that is absent SHALL answer null.

#### Scenario: The truth table

- **WHEN** browser-side code evaluates `null & false`, `null | true`, `null & true`, `null | false` and `null ^ true` over `bool?`
- **THEN** they answer False, True, null, null and null, as in .NET, where the browser answered 0 and 1

### Requirement: What names the storage of a write is evaluated once

A write into a member of a mutable value (a struct or a tuple) SHALL evaluate what names the value's storage once, in C#'s
order, and SHALL leave every other name that holds the value as it was, whatever the write is: an assignment, a compound, a step,
a `??=`, a deconstruction, a nested initializer, a key from the end over the value's own indexer, a method that writes the
value, and an `out` or a `ref`. What a call packs into a `params` array SHALL be evaluated element by element, in its turn. A `??=` SHALL evaluate what its target is reached through once,
over a value and over an object.

#### Scenario: An element named by an index that runs code

- **WHEN** `d.Dots[d.Next()].X = 9` runs, where `Next` answers 0 and counts its calls, and `b` was copied from `d.Dots[0]` first
- **THEN** `d.Dots[0].X` is 9, `b.X` is as it was, and `Next` ran once

#### Scenario: A coalescing write

- **WHEN** `a[i++].Name ??= "y"` runs over an array of two objects with no name and `i` at 0
- **THEN** the first object's name is `y`, the second has none, and `i` is 1

### Requirement: The value of a write runs before the storage is given its copy

Where evaluating the value of a write into a member of a mutable value changes the value's storage, or keeps the value it holds,
the write SHALL land in what the storage holds once the value was evaluated, and what was kept SHALL not change with the write.

#### Scenario: A compound whose value writes the same tuple

- **WHEN** `t[0].A += V()` runs, where `V` assigns `t[0].A` and answers `v1`, and `t[0].A` was empty
- **THEN** `t[0].A` is `v1`

#### Scenario: A value that writes a struct held inside the same local

- **WHEN** `p.Last = p.C.Advance()` runs over a local struct `p`, where `Advance` adds one to its own struct and answers it
- **THEN** `p.Last` is 1 and `p.C` moved by one

#### Scenario: A value that holds itself

- **WHEN** `p.Items = [p]` runs over a struct with a list of its own type
- **THEN** the list holds the value as it was before the write, with no list of its own

### Requirement: A write past an array's end is refused

A write to an element of a `T[]` whose position the array has not SHALL throw `IndexOutOfRangeException` and SHALL leave the array
as it was: an assignment, once its value ran, and a compound, a step, a `??=`, an `out`, a `ref`, a write to a member of the
element and a method of it, before anything they evaluate after the element. A deconstruction SHALL check each
element it writes before it evaluates its value, and write nothing, where the element's type is a value's or a sealed one's,
and at the write of that element anywhere else. The same write behind `?.` SHALL answer the same, and a list's behind `?.` SHALL
check the position and move the list's version as a plain one does.

#### Scenario: A compound past the end

- **WHEN** `a[1] += V()` runs over an array of one element
- **THEN** `IndexOutOfRangeException` is thrown, `V` did not run, and the array has one element

#### Scenario: A deconstruction past the end

- **WHEN** `(a[0], a[n]) = (a[n - 1], a[0])` runs over `{ 1, 2 }` with `n` at 2
- **THEN** `IndexOutOfRangeException` is thrown and `a[0]` is 1

#### Scenario: A guarded write in a loop over the list

- **WHEN** `foreach (var x in list) list?[1] = 5` runs over a list of two
- **THEN** the next step of the loop throws `InvalidOperationException`

### Requirement: A method that writes its value runs on storage or on a copy

A method of a mutable value that writes the value's state, a getter among them, SHALL run on what it is called on where that is storage the code may
write (a variable, a `foreach`'s, a `using`'s and one an arm of a `switch` binds among them, a field, an element of an array, what a `ref` refers to), and on a
copy of it anywhere else, a field of a `foreach`'s or a `using`'s variable among them. An iterator
and an async method that write the value SHALL start from a copy of it, whatever they are called on. An operator and a
text C# passes the value to, a record struct's `==` and an interpolation among them, SHALL run on a copy of any value.

#### Scenario: A choice between two variables

- **WHEN** `(c ? a : b).Move(4)` runs, where `Move` adds to the struct's `X`
- **THEN** `a.X` and `b.X` are as they were

#### Scenario: The variable of a loop

- **WHEN** `foreach (var t in tickers) read += t.Next + "|" + t.Next` runs over one struct whose getter adds one to its field and
  answers it
- **THEN** `read` is `1|2`, and the first `Next` of the array's own element answers 1

#### Scenario: A field of a loop's variable

- **WHEN** `foreach (var line in lines) line.From.Move(4)` runs, where `Move` adds to the `X` of the struct in the field
- **THEN** `line.From.X` is as it was

#### Scenario: A getter that counts its reads

- **WHEN** `t.Next` is read twice off a variable another name was copied from, and twice off a property, where the getter adds one
  to the struct's field and answers it
- **THEN** the variable's answer 1 and 2, the other name's first answers 1, and the property's answer 1 and 1

#### Scenario: A variable an arm binds

- **WHEN** `o switch { Dot d => d.Moved(4) + "|" + d.X, _ => "" }` runs over a boxed struct, where `Moved` adds to `X` and
  answers it, from 1
- **THEN** it answers `5|5`, and the boxed struct's `X` is still 1

#### Scenario: A parameter the struct keeps

- **WHEN** `struct Counter(int start)` has a `Next()` that answers `++start`, `b` is a copy of `a`, and `a.Next()` runs
- **THEN** `b.Next()` answers what `a.Next()` did the first time

#### Scenario: An iterator of a struct

- **WHEN** `p.Self().ToList()` runs over a struct whose iterator answers `X`, adds one to it and answers it again, from 1
- **THEN** the list is `1,2` and `p.X` is 1

#### Scenario: A nullable behind a guard

- **WHEN** `d.Maybe?.Plain(3)` runs over a nullable struct whose method adds to its own field and answers it
- **THEN** the answer is the sum, and `d.Maybe` holds what it held

#### Scenario: A field behind a guard

- **WHEN** `d.Root?.D.Move(4)` runs over a field `D` that another name was copied from
- **THEN** `d.Root.D.X` moved by 4 and the other name's did not

### Requirement: An argument a call leaves out is the one C# hands for it

C# fills an argument a call leaves out where the call is written, with the default the member the call is bound to
declares, whichever method runs. A call through an interface, a constrained type parameter's included, of a virtual, an
abstract or an overriding method a derived type may override, and of a delegate SHALL hand that default for each argument
it leaves out, in the parameter's type, a struct's zero included, so the method that runs answers as in .NET whatever
default it declares, or none. A call of a partial method SHALL hand the default of the half that defines it, and a call
that leaves out a caller-info parameter what C# fills it with, save the path of the caller's file (`[CallerFilePath]`),
which is the build machine's: that parameter SHALL take its own default, so no module a page serves names a folder of the
machine that built it. The zero of a type parameter that may be a value's, alone or inside a struct or a tuple, is
known by the closed type alone, which the browser does not carry, so a call in a generic body SHALL leave it to the
default of the method that runs. A method that closes the type as a reference's and declares a default other than null MAY
answer with that default. A call through `base`, and every other call, whose method
is the one that runs, MAY leave the argument to the method's own default. A call of a member of a .NET type SHALL hand what
it writes.

#### Scenario: An implementation of another default

- **WHEN** `interface IStep { string Go(int by = 1); }` is answered by `class Step : IStep` with
  `public string Go(int by = 2) => "" + by;`, and `IStep x = new Step(); return x.Go() + "|" + new Step().Go();` runs
- **THEN** it answers `1|2`, as in .NET, where it answered `2|2`

#### Scenario: An implementation of no default

- **WHEN** the class answers `IStep` with `public string Go(int by) => "n" + by;`, and `IStep x = new Step(); return x.Go();` runs
- **THEN** it answers `n1`, as in .NET, where it answered `n`

#### Scenario: An override of another default

- **WHEN** `virtual string Go(int by = 1)` of `B` is overridden by `D` with `string Go(int by = 2)`, and
  `B x = new D(); return x.Go() + "|" + new D().Go();` runs
- **THEN** `x.Go()` runs `D`'s method with 1, and `new D().Go()` with 2, as in .NET

#### Scenario: A delegate over a method of another default

- **WHEN** `delegate string Step(int by = 1);` holds `new C().Go`, whose own default is 5, and is called with nothing
- **THEN** `Go` runs with 1, as in .NET

#### Scenario: A partial method

- **WHEN** `public partial string Go(int by = 1);` is implemented by `public partial string Go(int by) => "p" + by;`, and
  `Go()` is called
- **THEN** it answers `p1`, as in .NET

#### Scenario: A caller-info parameter

- **WHEN** `Name([CallerMemberName] string name = "none")` answers `name`, and `Ask()` calls it with nothing
- **THEN** it answers `Ask`, as in .NET, where it answered `none`

#### Scenario: The zero of an open type parameter

- **WHEN** `string Put<T>(IBox<T> b) => b.Put();` runs over `IBox<T>.Put(T v = default)`, answered by a class that closes
  `T` as `long` and declares `long v = 0`
- **THEN** the method runs with its own 0, as in .NET

#### Scenario: The path of the caller's file

- **WHEN** `At([CallerFilePath] string path = "here")` is called with nothing, straight, through an interface, or as an
  indexer's key
- **THEN** the module holds `here`, and no path of the machine that built it

#### Scenario: A call of the method it names

- **WHEN** a method that is neither virtual nor an interface's is called with an optional argument left out
- **THEN** the call is written with the arguments it gives, and the method takes its own default

### Requirement: A cast to a reference type refuses a value of another one

An explicit reference conversion the bound tree shows SHALL refuse, with .NET's InvalidCastException and at the point C# runs
it, a value `x is T` says is not of the target type, and SHALL let null through. It SHALL hold for a cast expression, for the
element of a `foreach` that names its type, and for each element of `Cast<T>()` as the sequence is walked. The operand SHALL be evaluated once, before the check. A value the browser cannot tell apart SHALL pass:
one asked to be a type `x is T` has no answer for, and an object with no class of its own. An implicit reference conversion
SHALL write nothing. The twins the runtime carries SHALL write no check.

#### Scenario: A value that is no string

- **WHEN** browser-side code runs `(string)o` over `object o = 2.50m`, inside a `try` that catches the InvalidCastException
- **THEN** it catches `Unable to cast object of type 'System.Decimal' to type 'System.String'.`, as in .NET; the twin handed
  the decimal on

#### Scenario: A class to its heir

- **WHEN** browser-side code runs `(Dog)animal` over a `Dog`, over a class that derives from it, over a `Cat` and over null
- **THEN** the first two give the value, the third throws an InvalidCastException and the fourth gives null, as in .NET

#### Scenario: A loop that names its items' type

- **WHEN** browser-side code runs `foreach (Dog dog in animals)`, or walks `animals.Cast<Dog>()`, over two dogs and a cat
- **THEN** the body runs for the two dogs, and the cat throws an InvalidCastException, as in .NET

#### Scenario: A member written through a cast that fails

- **WHEN** browser-side code runs `((Dog)animal).Tag = "blue"` over a `Cat`
- **THEN** the cast throws and nothing is written, as in .NET; the twin gave the cat a tag

#### Scenario: What the server wrote as an object

- **WHEN** a value a Server Action answered as `object` is cast to a class of the app's
- **THEN** it passes: it arrives as its members alone, which say no class

### Requirement: The formatter is called by a format

The compiler SHALL write a value C# gives no format, in a hole, a concatenation, a `ToString()`, a tuple's or a record's text and an
argument of `string.Join`, as a call of the plain text, which says the number's type where the value cannot. It SHALL call the formatter
only where C# names a format. An alignment SHALL pad the text it is given. Each text SHALL be the one .NET writes in the culture in force.

#### Scenario: A count in a hole

- **WHEN** a page interpolates an `int` with no format
- **THEN** its module calls the plain text with `int32`, and nothing of the formatter

#### Scenario: A negative number in Swedish

- **WHEN** a program evaluates `$"{-5}|{-1.5}|{-2.50m}"` in `sv-SE`
- **THEN** the text is `−5|−1,5|−2,50`, with the culture's U+2212, as in .NET

#### Scenario: An aligned hole

- **WHEN** a program evaluates `$"[{none,4}][{pair,12}]"` with a null `int?` and a tuple
- **THEN** each is its own text, nothing included, in the width named, as in .NET

### Requirement: An operator of a compiled type is translated, or fails the build

An operator or a conversion declared by a type the compilation holds no source of and the runtime has no twin of, one of .NET's or
of a package's, SHALL be written only where the browser answers it as .NET does. Those it does answer SHALL be a list of
signatures, never of types, and each SHALL have a conformance row that runs on both sides. Any other SHALL fail the build with
EQ2004 where it is applied, naming the operator and what to write instead, and SHALL never be written as JavaScript's own operator
or as its operand alone. It SHALL be refused wherever C# applies it: an operator's token, a compound assignment, a step, a cast, an
implicit conversion, the element of a `foreach` or of a collection expression, and the equality of a tuple's items, whose operator
is the one C# applies to the two, a `!=` where the page writes one. A compound assignment over a type that only converts to a number and
back SHALL apply the two conversions around the number's operator, a shift of a number narrower than an int computed as an int. One over
a nullable of such a type or over one that converts to a text, and a step (`price++`), SHALL fail the build with EQ1004 and say to write
the assignment out, in a form that builds and computes the same. A tuple's item whose operator answers no bool SHALL be asked for its
truth as C# asks it. A comparison
with a null that stands for no value of the type SHALL be written for every type, a null item of a tuple included. The equality the C# compiler writes for a package's record SHALL compare the values.
An operator that the base library declares and that is on neither side SHALL fail the compiler's own tests.

#### Scenario: A number the browser has no type for

- **WHEN** a page computes `(Half)0.1 + (Half)0.2`, `(Int128)5 / 2` or `new BigInteger(5) / 2`
- **THEN** the build fails with EQ2004, naming the operator and the type to hold the value as, where the page showed
  0.30000000000000004, 2.5 and 2.5

#### Scenario: Values the server sent

- **WHEN** a page adds two `Vector2` a prefetch loaded, or asks whether one `Version` it loaded is under another
- **THEN** the build fails with EQ2004, where the page showed `[object Object][object Object]`, and compared two texts

#### Scenario: An operator the browser answers

- **WHEN** a page subtracts two dates, compares two `Guid` with `<`, or makes an `ArraySegment<int>` of an array
- **THEN** the build succeeds, and it answers as .NET does

#### Scenario: A value read out of JSON

- **WHEN** a page reads `(int)node["count"]` and `(string?)node["name"]` out of a `JsonNode` the server sent, and `(int)node["name"]`
- **THEN** it has the number and the text, and the last throws `InvalidOperationException` as in .NET, where the browser answered the
  text, and `(long)node["count"]` fails the build with EQ2004

#### Scenario: What JSON does not say of a value

- **WHEN** a page reads `(double)node` where it made the node from an `int`, or `(int)node["count"]` over `{"count":3.0}`
- **THEN** it has the number, where .NET throws: the browser holds the JSON, which says neither the C# type nor how the number was
  written

#### Scenario: Whether there is a value

- **WHEN** a page asks `uri == null`, `half != null` over a `Half?`, or `value == null` over a value of a type parameter
- **THEN** the build succeeds, and it answers whether there is a value

#### Scenario: A null item of a tuple

- **WHEN** a page asks `(uri, count) == ((Uri?)null, 1)`
- **THEN** the build succeeds, and it answers whether there is an address and the count is 1

#### Scenario: A null beside another item

- **WHEN** a page asks `(double.NaN, none) == (double.NaN, null)`, where `none` is an `int?` that holds nothing
- **THEN** the answer is false, as in .NET, a `NaN` being equal to none, where the browser answered true

#### Scenario: A number a type converts to

- **WHEN** a struct `Cents` converts to an int and back, both implicitly, and a page writes `price += 5`
- **THEN** `price` is a `Cents` of five more, as in .NET, where the page showed `[object Object]5`, and `price++` fails the build and
  says to write `price = price + 1`

#### Scenario: The time between two times of day

- **WHEN** a page computes `new TimeOnly(1, 0) - new TimeOnly(23, 0)`
- **THEN** it is two hours, as in .NET, where the browser answered `NaN`

#### Scenario: The next .NET

- **WHEN** a version of .NET brings an operator nobody has translated
- **THEN** a page that applies it fails to build, and no page shows what JavaScript answers for it

### Requirement: A var pattern of several names takes the value apart

A pattern `var (a, b)` SHALL match and bind as `(var a, var b)` does, whatever takes the value apart: a tuple's items, a record's members, a
type's own `Deconstruct` or an extension's, called once, and an `object`'s items where it holds a tuple. A designation inside one SHALL be
taken apart the same way, and a discard SHALL bind nothing. It SHALL NOT match a null.

#### Scenario: A tuple that holds a function

- **WHEN** `(Func<int, int> F, int N) t = (n => n + 4, 2); return t is var (f, k) ? f(k) : 0;` runs
- **THEN** it answers 6, as in .NET, where the browser threw

#### Scenario: A record in a switch

- **WHEN** `p switch { var (a, b) when a > 3 => b + a, var (_, b) => b, null => "null" }` runs over `P(4, "x")`, `P(1, "y")` and a null
- **THEN** it answers `x4`, `y` and `null`, as in .NET

### Requirement: A type named past an alias is the type it names

A type named past `global::` or an alias of the file's SHALL be read, called, written, tested and declared of as the type is with no alias,
whichever namespace holds it, the global one included. No annotation of a module SHALL hold the alias.

#### Scenario: A static of a type in no namespace

- **WHEN** `global::Kid.Count = 8; global::Kid.Count += 2; return global::Kid.Count;` runs
- **THEN** it answers 10, as in .NET, where the build failed with EQ1001

#### Scenario: A member typed past the alias

- **WHEN** a class declares `public global::Kid? Kid;` and `public List<global::Kid> All = new();`, in a module written with type annotations
- **THEN** the annotations say `Kid | null` and `Kid[]`, the module bundles, and each answers as in .NET, where `global::Kid` did not parse

### Requirement: A run of 32-bit operators settles once

An operand of a `uint`'s `&`, `|`, `^`, `>>` or `>>>`, and of a 32-bit `<<`, SHALL cross without the operation that settles it to its
type's width, since the operator reads its low 32 bits, and the result SHALL be settled as before. Of two statements, one after the
other, that assign the same `uint` field, local or parameter, the first SHALL leave the settling to the second where the second is
made of literals, locals and that variable under such operators alone, and where nothing runs to reach the variable: the variable by its
name, or a field of `this` or of a name. An operand of any other operator SHALL be settled, and so
SHALL what a property's setter is handed.

#### Scenario: A generator's steps

- **WHEN** `s ^= s << 13; s ^= s >> 17; s ^= s << 5;` runs forty times over a `uint`
- **THEN** the last statement alone settles `s`, which is what .NET answers

#### Scenario: A generator's step that is divided

- **WHEN** `_seed ^= _seed << 13; _seed = _seed / 2;` runs
- **THEN** the division reads the settled number, as in .NET

#### Scenario: A receiver that runs code

- **WHEN** `Next().Seed = s ^ 1u; Next().Seed = s & 3u;` runs, where `Next` answers another object each time
- **THEN** each object holds its settled number, as in .NET

#### Scenario: A comparison of a run

- **WHEN** `(s | 1) > 5` runs with `s` at 2147483648
- **THEN** it answers true, as in .NET, where a run left unsettled would answer false

### Requirement: An array of numbers checks a position where the write stands

A statement that writes an element of a `T[]` of numbers or booleans at an `int` or a `uint` SHALL check the position in the write
itself, once its value ran, and SHALL call the runtime only to refuse it. What it refuses, when, and what the array then holds SHALL be
what `A write past an array's end is refused` says.

#### Scenario: A sample written in a loop

- **WHEN** `for (var i = 0; i < block.Length; i++) block[i] = Next() * 0.5;` crosses, where `block` is a `double[]`
- **THEN** the loop calls nothing but `Next`, and the array holds what it holds in .NET

#### Scenario: A plain write past the end

- **WHEN** `a[2] = V()` runs over an array of two numbers
- **THEN** `V` ran, `IndexOutOfRangeException` is thrown, and the array has two elements

#### Scenario: An array that is not there

- **WHEN** `a[0] = V()` runs with `a` null
- **THEN** `V` ran and `NullReferenceException` is thrown, with the message .NET gives it

### Requirement: An element is added by the Add C# binds

An element of a collection initializer, of an object initializer's nested one and of a collection expression SHALL be added by the `Add` C# binds for it, an
extension method's or an extension block's included, handed what C# hands the call: an omitted argument's default, what a caller-info parameter is filled with
where the element is written (the text of its argument, of a spread too), save the path of the file, the tail a `params` packs, and each conversion. Each element SHALL be evaluated and added before the
next one is.

#### Scenario: The caller's name

- **WHEN** `Ask()` answers `new Bag { 1 }.Seen[0]` over `void Add(int x, [CallerMemberName] string by = "none") => Seen.Add(x + by)`
- **THEN** it answers `1Ask`, as in .NET, where it answered `1none`, and `new Bag { { 1, "me" } }.Seen[0]` answers `1me`

#### Scenario: An extension's Add

- **WHEN** `new Sack { 1, 2 }` runs over a `Sack` with no `Add` of its own and `static void Add(this Sack sack, int x)` in a static class
- **THEN** each element is added by the extension, as in .NET, where the page threw

### Requirement: A collection expression makes the type it is written for

A collection expression written for a class or a struct of the app's, of a referenced project's or of the vocabulary SHALL make that type: by the method its
`[CollectionBuilder]` names, handed the elements, or by its constructor, with the arguments a `with(…)` gives, and one `Add` for each element, a spread's among them.
An empty one SHALL make an empty one. One written for a type parameter SHALL fail the build with EQ2003.

#### Scenario: A type with its own Add

- **WHEN** `int[] a = [3, 4]; Bag b = [.. a, 1]; return b.Sum();` runs over a `Bag` whose `Add` keeps ten times what it is handed
- **THEN** it answers `80`, as in .NET, where `b` was an array and `Sum` threw

#### Scenario: A builder

- **WHEN** `Pouch p = [10, 20];` runs over `[CollectionBuilder(typeof(Pouches), nameof(Pouches.Create))] class Pouch`
- **THEN** `Pouches.Create` is handed the two values and `p` is what it answers, as in .NET

#### Scenario: A type parameter

- **WHEN** `static T Of<T>() where T : Bag, new() => [1, 2];` is built
- **THEN** the build fails with EQ2003 at the expression

### Requirement: An await goes through the GetAwaiter C# binds

An `await` over a type that is no task SHALL call the `GetAwaiter` C# binds for it, an extension's included, once. Where that answers a task's awaiter, it SHALL wait
for the task. Where it answers an awaiter the app writes, it SHALL ask `IsCompleted`, hand the rest of the method to `UnsafeOnCompleted` where the awaiter has one and to `OnCompleted`
otherwise when it is not complete, and answer `GetResult()`, whose exception is the `await`'s. An `await` over a type or an awaiter the browser has no form of SHALL fail
the build with EQ2004 at the `await`, and an `async` method, local function or lambda that answers a type of the app's, which C# makes through the type's
`[AsyncMethodBuilder]`, SHALL fail it at the function.

#### Scenario: An async method of the app's own task type

- **WHEN** a page declares `async Work Go()` over `[AsyncMethodBuilder(typeof(WorkBuilder))] class Work`
- **THEN** the build fails with one EQ2004 at the method, where the browser's function would answer a promise with none of `Work`'s members

#### Scenario: An awaiter of the app's

- **WHEN** `await new Wait() + 1` runs over a `GetAwaiter()` whose awaiter gives 5, the type's own or an extension's, complete or completed later
- **THEN** it answers `6`, as in .NET, where it answered text with the object in it

#### Scenario: A task's awaiter

- **WHEN** `GetAwaiter()` answers `Task.FromResult(5).GetAwaiter()`
- **THEN** `await new Wait() + 1` answers `6`, as in .NET, where the build failed

#### Scenario: A type of a package with no twin

- **WHEN** a page awaits a type of a compiled package that is no task
- **THEN** the build fails with one EQ2004 at the `await`, naming the type

### Requirement: A null a value answers is no text

A null SHALL add nothing to a text it is added to or written into, whichever way it arrives: from a `ToString` nothing proves to answer a text, the
type's, that of what the type derives from or that of a class of the app's that derives from the type, a library's type included, called or reached
through a concatenation, a hole, `string.Concat`, `string.Join` or `string.Format`, a `dynamic` that holds none, an interface that holds none, a
type's own conversion to a `string` and a null constant.

#### Scenario: A ToString that answers null

- **WHEN** `x + "a" + $"{x}"` runs over `class Quiet { public override string? ToString() => null; }`, held as itself and as an `object`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A class held as the one it derives from

- **WHEN** `Plain x = new Mute(); return x + "a";` runs over `class Plain { }` and `class Mute : Plain { public override string? ToString() => null; }`
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: A library's class an app derives from

- **WHEN** a library writes `shape + "!"` over its `class Shape { public override string? ToString() => "shape"; }`, and the app declares
  `class Quiet : Shape { public override string? ToString() => null; }`
- **THEN** the library's module asks the value for its text and adds nothing for a null, and a save that changes what `Quiet` answers writes it again

#### Scenario: A null dynamic

- **WHEN** `dynamic? d = null; d += "a"; return d;` runs
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: A ToString that hands on a member nobody wrote

- **WHEN** `new Unsaid() + "a"` runs over `class Unsaid { public string Name = null!; public override string ToString() => Name; }`
- **THEN** it answers `a`, as .NET does; it answered `nulla`

### Requirement: An object added to a dynamic is refused

A `+` or a `+=` of an `object`, or of a value held as an interface, a `ValueType` or an `Enum`, and a `dynamic`, in either order, SHALL fail the build with EQ1004
naming the sum: .NET binds it when it runs, a concatenation where the `dynamic` holds a string and a `RuntimeBinderException` where it holds anything else, and nothing at build tells which. A sum of two `dynamic`s, one
of either beside a `string`, one beside a sum that already adds a `string`, and one whose sides are cast to the types they hold SHALL build. What is added after
such a sum SHALL be written as text, as C#'s concatenation writes it.

#### Scenario: An object after a text

- **WHEN** `dynamic d = 1; object o = 2; return d + " " + o + true;` runs
- **THEN** it answers `1 2True`, as .NET does

#### Scenario: A number added to an object

- **WHEN** a page holds `object total = 1; dynamic step = 2; total += step;`
- **THEN** the build fails with one EQ1004 that names `total += step`; the browser answered `12`, where .NET throws

#### Scenario: A number added to a value held as an interface

- **WHEN** a page holds `IComparable total = 1; dynamic step = 2; total += step;`
- **THEN** the build fails with one EQ1004 that names `total += step`, where .NET throws
