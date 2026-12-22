## ADDED Requirements

### Requirement: OfType keeps what is accepts, and Cast reads an element as a cast does

`source.OfType<T>()` SHALL keep exactly the elements `x is T` accepts, asked through the same type test, and SHALL hand
each one on as a `T`: a member of an enum or a float held in a box SHALL leave it. Where the source's element type says
the answer, it SHALL be the answer: a value type is no other type than its own. `source.Cast<T>()` SHALL hand each
element on as `(T)(object)x` reads it, and SHALL refuse one that cast refuses. `OfType` of an enum or a float over a
sequence that names no element type SHALL fail the build, since nothing says whether its elements are boxed, and so
SHALL `OfType` of a type the browser has no test for over elements whose type does not answer.
`Enum.GetValues(typeof(Tone))` SHALL be read as a sequence of boxed members. Over an array of an enum, that one included,
`OfType` of the number under it or of another enum over that number SHALL keep every element, as .NET does.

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

- **WHEN** browser-side code runs `OfType<Guid>()` over an `object[]`
- **THEN** the build fails with EQ1004

#### Scenario: An array of an enum

- **WHEN** browser-side code runs `OfType<int>()` over a `Tone[]` and over a `List<Tone>`
- **THEN** the first keeps every member as its number and the second none, as in .NET
