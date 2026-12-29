## ADDED Requirements

### Requirement: A server-only member C# or .NET calls without its name is refused where the code makes the call

eqc SHALL fail the build with EQ2010, naming the member, at each expression of code that crosses which runs a `[ServerOnly]` member
without naming it: the `Equals` that `==` and `!=` run over two records, record structs, their nullables and the elements of two
tuples, that `object.Equals` runs, that a collection of .NET's finds a value by, a dictionary's key included, and that the `Equals` C#
writes for a record or a struct runs, for a record derived from the one that marks it and for one that holds a value of it. A comparison
with a `null` written there runs none. The `GetAwaiter` of an `await`, an extension's included, and the `GetResult` and `OnCompleted` of what
it answers. The `Slice` a range and a list pattern's `..` take a part through, unless the pattern discards it. The `Add` each element of an initializer is given to. The `Append` an interpolation runs on the handler it is written into. And what .NET's own code runs on a value it is handed: the
`GetEnumerator` of a sequence, the `CompareTo` or the comparer's `Compare` of what is ordered, and the
`IFormattable.ToString` of what is formatted. It SHALL be told once for each expression. An expression that runs no such member SHALL
build, whatever else the solution marks. A value typed as a base class, an interface or a type parameter constrained to one SHALL be asked
for each type of the solution it may be. One typed `object`, or by a type parameter constrained to nothing, SHALL NOT be refused for what
it may be, and a sequence that .NET's own code or C#'s makes, what a method of LINQ answers, a query, an array, an iterator or a collection
expression, SHALL NOT be refused for what the interface it is typed as may be.

#### Scenario: Two records compared

- **WHEN** a record that crosses marks its `Equals(R? other)` `[ServerOnly]`, and client code writes `a == b` over two of it
- **THEN** the build fails with EQ2010 at `a == b`, naming `R.Equals`, where the module compared the members the record's own method does not read

#### Scenario: A sequence handed to .NET's code

- **WHEN** a class marks its `GetEnumerator()`, and client code writes `string.Join(",", bag)`, or holds the bag in an `IEnumerable<int>` and hands that on
- **THEN** the build fails with EQ2010 at the sequence that is handed on

#### Scenario: A record that holds one that keeps its equality

- **WHEN** `Kind : Either` holds an `R` that marks its `Equals(R? other)`, and client code writes `a == b` over two `Either`, looks one up in a list or a dictionary of them, or compares two records that hold an `Either`
- **THEN** the build fails with EQ2010 at the comparison, naming `R.Equals`, where it built and the browser threw

#### Scenario: A sequence of .NET's own

- **WHEN** the solution holds a class that takes `IEnumerable<int>` and marks its `GetEnumerator()`, and client code writes `string.Join(",", list.Where(n => n > 1))`, `new List<int>(Enumerable.Range(1, 3))` or a spread of a query
- **THEN** the build succeeds, and answers in the browser what it answers in .NET

#### Scenario: An ordering

- **WHEN** a class marks its `CompareTo`, and client code sorts a list of it, orders a query by it, or keys a `SortedDictionary` with it
- **THEN** the build fails with EQ2010, and an ordering by another key, or by a comparison written there, builds

#### Scenario: An await

- **WHEN** a class marks its `GetAwaiter()`, or an extension's, and client code awaits a value of it
- **THEN** the build fails with EQ2010 at the `await`

#### Scenario: A text over a value of any type

- **WHEN** a class marks its `ToString(string?, IFormatProvider?)`, and a generic method of the app writes `$"{value}"` over its own `T`
- **THEN** the method builds, and `$"{amount}"` over the class itself is refused

#### Scenario: A comparison that reads no marked member

- **WHEN** a record writes an `Equals` of its own that reads neither its base's nor a member whose `Equals` is marked
- **THEN** `a == b` over two of it builds, and answers as .NET does
