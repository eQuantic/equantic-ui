## MODIFIED Requirements

### Requirement: OfType keeps what is accepts, and Cast reads an element as a cast does

`source.OfType<T>()` SHALL keep exactly the elements `x is T` accepts, asked through the same type test, and SHALL hand
each one on as a `T`: a member of an enum or a float held in a box SHALL leave it. Where the source's element type says
the answer, it SHALL be the answer: a value type is no other type than its own, and a type C# converts to `T` in no way
holds none. A source that is a sequence of two types SHALL answer nothing, since .NET walks its enumerator of `object`.
An element type or a `T` that names a type parameter SHALL answer nothing: the element SHALL be asked, and a
`T` that is one SHALL be refused with EQ2016. `source.Cast<T>()` SHALL hand each
element on as `(T)(object)x` reads it, and SHALL refuse one that cast refuses. `OfType` of an enum, a float, a char or a `Guid` over a
sequence that names no element type SHALL fail the build with EQ1004, since nothing says whether its elements are boxed, and
`OfType` of a type the browser has no test for, over elements whose type does not answer, SHALL fail it with EQ2004, as `x is T`
does.
`Enum.GetValues(typeof(Tone))` SHALL be read as a sequence of boxed members. Over an array of an integer or of an enum,
that one included, `OfType` and `Cast` of an integer of the same width, signed or not, or of an enum over one, SHALL hand
every element on, as .NET does, and `OfType` of one over an interface, which may hold an array or a list, SHALL fail the
build. So SHALL `OfType` where each element is itself an array, or an interface an array implements, and `T` is one of
such another number, at any depth. A source that is null SHALL be refused by the call of `OfType`, whatever the types.

#### Scenario: A long among ints

- **WHEN** browser-side code runs `OfType<long>()` over `new object[] { 1L, 2, "x", 3L }`
- **THEN** it keeps `1` and `3`, as in .NET; it kept `2`

#### Scenario: An exception

- **WHEN** browser-side code runs `OfType<InvalidOperationException>()` over an `object[]` that holds one, an `ArgumentException` and a string
- **THEN** it keeps the one, as in .NET; it threw a ReferenceError

#### Scenario: A member leaves its box

- **WHEN** browser-side code runs `OfType<Tone>().First() == Tone.Cool` and `Cast<Tone>().First() == Tone.Cool` over `new object[] { Tone.Cool }`
- **THEN** both are true, as in .NET

#### Scenario: A list of ints holds no double

- **WHEN** browser-side code runs `OfType<double>()` over a `List<int>`
- **THEN** it is empty, as in .NET

#### Scenario: The numbers of an enum

- **WHEN** browser-side code writes `string.Join(",", Enum.GetValues<Tone>().Cast<int>())`, or the same over `Enum.GetValues(typeof(Tone))`
- **THEN** it is `0,1`, as in .NET; it was `warm,cool`

#### Scenario: A sequence with no element type

- **WHEN** browser-side code runs `OfType<Tone>()` over a `System.Collections.IEnumerable`
- **THEN** the build fails with EQ1004

#### Scenario: A type with no test

- **WHEN** browser-side code runs `OfType<Uri>()` over an `object[]`
- **THEN** the build fails with EQ2004, as `o is Uri` over an `object` does

#### Scenario: An array of an enum

- **WHEN** browser-side code runs `OfType<int>()` over a `Tone[]` and over a `List<Tone>`
- **THEN** the first keeps every member as its number and the second none, as in .NET

#### Scenario: An array of ints

- **WHEN** browser-side code runs `OfType<Tone>()` over `new[] { 1, 0 }` and `OfType<uint>()` over `new[] { -1 }`
- **THEN** the first keeps `Cool` and `Warm` and the second `4294967295`, as in .NET

#### Scenario: Arrays asked for as sequences of another number

- **WHEN** browser-side code runs `OfType<IEnumerable<uint>>()` over a `List<int[]>`, or `OfType<uint[][]>()` over a `List<int[][]>`
- **THEN** the build fails with EQ1004, since .NET keeps every array and the browser may hold the numbers another way

#### Scenario: A sequence of two types

- **WHEN** browser-side code runs `OfType<Group>()` over `match.Groups`, a sequence of groups and of pairs of a name and a group
- **THEN** it keeps every group, as in .NET, whichever of the two the assembly names first

#### Scenario: A null array

- **WHEN** browser-side code calls `OfType<int>()` or `OfType<Perm>()` on an `int[]` that is null
- **THEN** the call throws an ArgumentNullException, as in .NET, before anything is walked

#### Scenario: Texts asked for as chars

- **WHEN** browser-side code runs `OfType<char>()` over a `List<string>` that holds `"a"`
- **THEN** it is empty, as in .NET

#### Scenario: Elements of a type parameter

- **WHEN** a generic method runs `items.OfType<int>()` over an `IEnumerable<T>` handed two ints
- **THEN** it keeps both, as in .NET, and `OfType<T>()` over a `List<int>` fails the build with EQ2016

#### Scenario: A Guid among objects

- **WHEN** browser-side code runs `OfType<Guid>()` over `new object[] { id, id.ToString(), 1 }`
- **THEN** it keeps the first alone, as in .NET; the build refused it
