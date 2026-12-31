## ADDED Requirements

### Requirement: A composite format is read as .NET reads it

`string.Format`, `Console.Write` and `Console.WriteLine` with a format, and `StringBuilder.AppendFormat` SHALL read it left to right by
.NET's grammar: `{{` and `}}` as braces, and a hole as an index, a width after a comma and a specifier after a colon, with spaces
allowed after the comma and after either number. A format .NET cannot read SHALL throw, where the page runs it, the `FormatException`
.NET throws, with the offset and the reason it says, a constant one included, since the C# compiles and throws there too. A hole SHALL
be formatted before the ones after it are read, and `StringBuilder.AppendFormat` SHALL leave what it appended before one that throws.

#### Scenario: A space in a hole

- **WHEN** a page calls `string.Format("[{0, -5}]", 1)`
- **THEN** it answers `[1    ]`, where it answered `[{0, -5}]`

#### Scenario: A builder whose format throws

- **WHEN** a page calls `new StringBuilder("x").AppendFormat("a{0}b{", 1)` and catches the `FormatException`
- **THEN** the builder holds `xa1b`, as in .NET

#### Scenario: A format that ends inside a hole

- **WHEN** a page calls `string.Format("{0", 1)`
- **THEN** it throws a `FormatException` whose message is .NET's, with the offset 2, where it answered `{0`

### Requirement: The console prints the text .NET prints

`Console.WriteLine` and `Console.Write` SHALL hand the browser's console one text, the one .NET writes: a format through the lowering
`string.Format` has, with its diagnostics, and any other value as the text a concatenation writes of it. A null array of values SHALL
write each hole of a format as nothing. Each `Console.Write` SHALL be a line of its own, since the browser's console leaves none open.
An exception whose class writes no text of its own SHALL go as it is: .NET prints its stack, which the browser's tools show of the
exception and no text of it holds. One held as an `object`, or written by a format, is its text, without the stack. A list and an
array held as an `object` are the exception to the text .NET writes: nothing there says their type (#2883).

#### Scenario: A format is written with its values

- **WHEN** a page calls `Console.WriteLine("{0,5}|{1:N2}", 3, 7.5)`
- **THEN** the console shows `    3|7.50`

#### Scenario: A value is written as its text

- **WHEN** a page calls `Console.WriteLine` with a `bool`, a `DateTime`, an enum's member, a null and a `List<int>`
- **THEN** the console shows the text .NET prints for each, an empty line for the null and the type's name for the list

#### Scenario: A tuple with no type of its own

- **WHEN** a page calls `Console.WriteLine` with a switch whose arms are a tuple and a text, or with a tuple held as an `object`
- **THEN** the console shows `(1, a)`, where it showed `1,a`

#### Scenario: A value that converts

- **WHEN** a page calls `Console.WriteLine` with a value of the app's that converts to a text or to a `bool`, in a class derived from the
  one that declares the operator, and with an empty nullable value of such a struct
- **THEN** the console shows the text of what it converts to, and an empty line for the empty value

#### Scenario: An exception

- **WHEN** a page catches an `InvalidOperationException` and calls `Console.WriteLine(e)`
- **THEN** the console is handed the exception, whose name, message and stack the browser's tools show

#### Scenario: An exception that writes a text of its own

- **WHEN** a page catches, as an `Exception`, one whose class overrides `ToString`, and calls `Console.WriteLine(e)`
- **THEN** the console shows the text the override answers, as in .NET

#### Scenario: A null array of values

- **WHEN** a page calls `Console.WriteLine("[{0}{1}]", values)` and `values` is a null `object[]`
- **THEN** the console shows `[]`

#### Scenario: An overload .NET adds

- **WHEN** a release of .NET gives `Console.WriteLine` an overload no row of `ConsoleConformanceTests` calls
- **THEN** the suite fails naming it

## MODIFIED Requirements

### Requirement: A member reached through using static answers as its qualified spelling

A .NET member reached by its simple name through `using static` SHALL answer in the browser what
its qualified spelling answers: a `Math` and `MathF` member, a `string` static, an inlined constant, an
enum's member, `DateTime.Now`, `Guid.NewGuid()` and `Console.WriteLine(…)`. A platform member nothing
translates SHALL fail the build with EQ2004 rather than be emitted as a member of its class.

#### Scenario: Constants and methods

- **WHEN** browser-side code writes, under `using static System.Double;`, `using static System.Math;`
  and `using static System.String;`, `IsNaN(NaN)`, `Round(PI * 100) / 100` and
  `Join(",", parts) + Empty`
- **THEN** each answers what .NET answers: `true`, `3.14` and `a,b` for `parts` of `a` and `b`

#### Scenario: An enum's member

- **WHEN** browser-side code writes, under `using static System.DayOfWeek;`, `Monday == DayOfWeek.Monday`
- **THEN** the answer is `true`, as in .NET

#### Scenario: A member nothing translates

- **WHEN** a component calls `GetEnvironmentVariable("HOME")` under `using static System.Environment;`
- **THEN** the build fails with EQ2004 naming `System.Environment.GetEnvironmentVariable`
