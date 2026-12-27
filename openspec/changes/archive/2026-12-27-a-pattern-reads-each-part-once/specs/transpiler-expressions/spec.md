# transpiler-expressions

## ADDED Requirements

### Requirement: A list pattern asks the list it is given

A list pattern SHALL read the count, the elements and the slice of its value through the members C# binds the pattern to, as
an access of the same value reads them: the subscript and the length of an array, a `List<T>` and a string, the count, the
indexer and the `Slice` of a class of the app's, and what an interface holds when it runs. It SHALL answer false for a null,
SHALL count a value only where a pattern beside a `..` needs the count, and SHALL ask the pattern after a `..` of the slice it
leaves. Each SHALL be read once in a pattern-matching operation where reading it may run the app's code. An element counted
from the end through an indexer that takes a `System.Index`, and a slice taken through one that takes a `System.Range`, SHALL
be refused with EQ1004, as the access is.

#### Scenario: A class that counts and has an indexer

- **WHEN** `rack is [1, .., 3]` runs, `Rack` a class of the app's with a `Length` and a `this[int]` over `{ 1, 2, 3 }`
- **THEN** it answers True, as .NET does, where it answered False

#### Scenario: A list of the app's behind an interface

- **WHEN** `IList<int> s = new Sack(1, 2); return s is [1, 2];` runs, `Sack` a class of the app's
- **THEN** it answers True and reads the count, the first element and the second once each, as .NET does

#### Scenario: A string

- **WHEN** `"abc" is ['a', .., 'c']` runs
- **THEN** it answers True, as .NET does

#### Scenario: What a slice leaves

- **WHEN** `new[] { 1, 2, 3, 4 } is [1, .. [3, 3], 4]` runs
- **THEN** it answers False, as .NET does, where it answered True

#### Scenario: One element named from both ends

- **WHEN** `s switch { [1, 2, 4] => 1, [.., 3] => 2, _ => 3 }` runs over a class of the app's that holds `1, 2, 3`
- **THEN** it reads the third element once, since the first pattern told how many there are, as .NET does

#### Scenario: An element from the end by an Index

- **WHEN** browser-side code tests `shelf is [.., 3]`, `Shelf` a class whose indexer takes a `System.Index`
- **THEN** the build fails with EQ1004, as it fails for `shelf[^1]`

### Requirement: What a match read stands, whatever runs meanwhile

Where a guard of a pattern-matching operation, or a member its patterns read, may write, each part the operation reads, a
field, an automatic property, an element, a count and a struct among them, SHALL be read once, where the first pattern that
asks for it reads it, and every later test and binding of the operation SHALL have what that read answered. A part a pattern only names SHALL be read in its
place among the reads, and a record's own `Deconstruct` SHALL read each of its properties once. A piece of C# SHALL be taken
to write nothing only where every operation it holds is known to write nothing, a call the build sees whole followed into
its body.

#### Scenario: A guard that writes what a later arm tests

- **WHEN** `gate switch { { State: 1 } when gate.Move() => 10, { State: 1 } => 20, _ => 30 }` runs, `Move` a method that sets
  `State` to 2 and answers false
- **THEN** it answers 20, as .NET does, where it answered 30

#### Scenario: A name before a getter that writes it

- **WHEN** `c is { Value: var v, Next: 2 }` runs, `Next` a getter that adds one to `Value`, which holds 1, and answers it
- **THEN** `v` is 1, as in .NET, where it was 2

#### Scenario: A struct written after it was read

- **WHEN** `h switch { { Spot: { A: 1 } } when h.Write() => 10, { Spot: { A: 1, B: 2 } } => 20, _ => 30 }` runs, `Write` a method
  that writes both fields of the struct `h.Spot` holds and answers false
- **THEN** it answers 20, as .NET does

#### Scenario: A record's part that is not asked

- **WHEN** `p is (1, _)` runs over a record whose properties log each read
- **THEN** both properties are read, once each, as .NET reads them

#### Scenario: A guard that writes nothing

- **WHEN** `gate switch { { State: 1 } when gate.Field > 1 => 10, { State: 1 } => 20, _ => 30 }` is transpiled
- **THEN** each arm reads `gate.state` where it compares it, and nothing is held

### Requirement: Names in parentheses are the parts of the value

The pattern `var (a, b)` SHALL match and bind as `(var a, var b)` does, at any depth, a discard among its names included.

#### Scenario: A record taken apart

- **WHEN** `new Pair(1, 2) is var (a, b)` runs, `Pair` a positional record
- **THEN** `a` is 1 and `b` is 2, as in .NET, where neither was given a value

#### Scenario: A null

- **WHEN** `p is var (a, b)` runs over a null `Pair?`
- **THEN** it answers False, as .NET does

## MODIFIED Requirements

### Requirement: A pattern reads each member it tests once

A member a property pattern reads SHALL be read once for each value in a pattern-matching operation (an `is`, a
switch expression, a switch statement), however many alternatives, conjuncts, bindings, arms or sections read
it, a member of a member and a null it answers included, and SHALL be read again by each evaluation of the
operation, as .NET's decision graph reads it: a property whose getter is the app's, and an abstract one, a
virtual one an override may answer for and an interface's, whoever declares it, so a class of the app's that
answers for a member of .NET's is asked once through .NET's type too, whether or not the build sees that class.
A member the operation mentions once, and one whose read runs none of the app's code (a field, an auto-property
the twin keeps under its own name, a property of another assembly's that no class can override), SHALL be written
where the pattern reads it, unless something the operation runs between two reads may write
(see "What a match read stands, whatever runs meanwhile").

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
