## ADDED Requirements

### Requirement: A server-only member C# or .NET calls without its name is refused where the code makes the call

eqc SHALL fail the build with EQ2010, naming the member, at each expression of code that crosses which runs a `[ServerOnly]` member
without naming it: the `Equals` that `==` and `!=` run over two records, record structs, their nullables and the elements of two
tuples, that `object.Equals` runs, and that the `Equals` C# writes for a record runs, for a value typed `object` or its base record, and for a
record derived from the one that marks it. The `GetAwaiter` of an `await`, an extension's included. The `Slice` a range and a list pattern's `..`
take a part through. The `Add` each element of an initializer is given to. The `Append` an interpolation runs on the handler it is written into. And what .NET's own code runs on a value it is handed: the
`GetEnumerator` of a sequence, the `CompareTo` or the comparer's `Compare` of what is ordered, and the
`IFormattable.ToString` of what is formatted. It SHALL be told once for each expression. An expression that runs no such member SHALL
build, whatever else the solution marks. A value typed as a base class or an interface SHALL be asked for each type of the solution it may
be. One typed `object`, or by a type parameter that does not say it takes the contract, SHALL NOT be refused for what it may be.

#### Scenario: Two records compared

- **WHEN** a record that crosses marks its `Equals(R? other)` `[ServerOnly]`, and client code writes `a == b` over two of it
- **THEN** the build fails with EQ2010 at `a == b`, naming `R.Equals`, where the module compared the members the record's own method does not read

#### Scenario: A sequence handed to .NET's code

- **WHEN** a class marks its `GetEnumerator()`, and client code writes `string.Join(",", bag)`, or holds the bag in an `IEnumerable<int>` and hands that on
- **THEN** the build fails with EQ2010 at the sequence that is handed on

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
