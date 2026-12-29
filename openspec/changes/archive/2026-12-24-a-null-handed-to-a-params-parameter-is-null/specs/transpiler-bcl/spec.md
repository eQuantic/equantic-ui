# transpiler-bcl

## MODIFIED Requirements

### Requirement: The class builder's functions are the runtime's

`ClassBuilderExtensions.JoinClasses` and `ClassBuilderExtensions.WhenClass` SHALL be written as the runtime's
functions of the same name, each argument in its parameter's place, the classes a call lists packed into one array and an
array handed whole passed as it is, with a `!` as without one. A null array handed to `JoinClasses` SHALL be refused with
`ArgumentNullException`, naming `source`, as in .NET. A null array handed to `ClassBuilder.When` SHALL add nothing where
the condition does not hold, as in .NET.

#### Scenario: Classes joined in a page

- **WHEN** a page writes `ClassBuilderExtensions.JoinClasses("a", "b")` or hands it one array
- **THEN** the module calls `$eq.css.joinClasses` with one array, where it called a member of
  `$eq.css.classBuilderExtensions`, which the runtime does not have

#### Scenario: Classes that may be none

- **WHEN** a page writes `ClassBuilder.Create("a").When(extra is not null, extra).Build()` and `extra` is null
- **THEN** it answers `a`

### Requirement: A params parameter is the array it is

A `params` parameter of a method, a local function, a delegate or a constructor SHALL be one array on every twin, the ones a build writes and the ones the runtime writes by hand: a call that lists its elements packs them, none being an empty array, and an array handed whole SHALL be passed as it is, the callee holding the caller's array, with no limit on its length. A null handed whole SHALL be null there, a literal or a variable that holds one. A constructor's overloads SHALL count it as one argument, always passed.

#### Scenario: A large array

- **WHEN** a program calls `Count(items)` over `int Count(params int[] xs)` with an array of a million elements
- **THEN** the call answers 1000000, as in .NET

#### Scenario: The caller's array

- **WHEN** a callee writes `xs[0] = 0` over an array handed whole
- **THEN** the caller's array holds the 0, as in .NET

#### Scenario: A constructor handed a large array

- **WHEN** a program builds `new Pack(items)` over `Pack(params int[] items)` with an array of a million elements
- **THEN** the constructor holds the caller's array, of a million elements, as in .NET; it threw RangeError

#### Scenario: A constructor's overloads

- **WHEN** a class declares `Chained(params int[] xs)` and `Chained(string s, int n) : this(1, 2, n)`
- **THEN** the build completes, `new Chained("s", 7)` holds three elements and `new Chained(5, 6)` two, as in .NET; the build refused it with EQ1009

#### Scenario: A null handed whole

- **WHEN** a page calls `ThemeValues.Of(null)`, and `int Count(params string[] xs) => xs is null ? -1 : xs.Length` with a variable that holds null
- **THEN** the first throws `ArgumentNullException` naming `records` and the second answers -1, as in .NET; JavaScript refused to spread the null, before the method ran

#### Scenario: A twin the runtime writes by hand

- **WHEN** a page builds `new FileFilter("Images", kept)` over an array it holds, and writes `kept[0]` after it
- **THEN** the filter's `Extensions` is the page's array, as in .NET; it was a copy

#### Scenario: A list class of the app's own handed whole to a type of the SDK's

- **WHEN** a page hands an instance of its own `class Held<T> : IReadOnlyList<T>` to `TypeScaling.Stops`, `TypeStyle.WithStops`, `FontFamily` or `theme.With(values: …)`
- **THEN** the table, the family's faces and the theme's records are the ones it holds, as in .NET: the twin walks it, since it has no length and no index in the browser

## ADDED Requirements

### Requirement: A null handed to .NET's own params parameter is refused by its name

`string.Concat`, `string.Format`, `string.Join` and `StringBuilder.AppendFormat` SHALL refuse a null array or sequence with `ArgumentNullException`, by the parameter's name and in .NET's words, a null template of `Format` before a null array. `string.Concat` of one argument SHALL follow the overload C# binds: a value handed as `object` is its text, a null one no text, and a sequence's values are each written as `string.Join` writes them.

#### Scenario: A null array

- **WHEN** a page runs `string.Concat(none)` over a null `string[]`, and `string.Format("a{0}", none)` over a null `object[]`
- **THEN** each throws `ArgumentNullException`, naming `values` and `args`, as in .NET; both threw JavaScript's TypeError

#### Scenario: One value handed to Concat

- **WHEN** `string.Concat(o)` runs over an `object` that holds null, 5 or true, and `string.Concat(new[] { true, false })`
- **THEN** they answer an empty text, `5`, `True` and `TrueFalse`, as in .NET
