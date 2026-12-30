## MODIFIED Requirements

### Requirement: A sequence its twin would walk otherwise is refused

A twin has one iteration, which LINQ, a spread, `string.Join` and a `foreach` over each interface of
the type walk, and one `Current`. eqc SHALL refuse with EQ1007 a type that implements `IEnumerable<T>`,
or `IEnumerator<T>`, over two types, and a non-generic `IEnumerable.GetEnumerator()` or a `Current` the
twin holds as one with the member it keeps, where that member does not hand back what the kept one
answers. One that returns what the kept member returns, through it, a cast to the interface included,
SHALL be held as one and SHALL NOT be refused, declared by the type or by an interface it takes, and
through a member that interface gives a body to, whose answer is the type's own. A type
whose generic `GetEnumerator()` is an interface's SHALL be walked as that says, and the first class that takes both members from interfaces SHALL be refused
where they disagree, and no class below it again.

#### Scenario: Two IEnumerable<T>

- **WHEN** `class Both : IEnumerable<int>, IEnumerable<string>` implements each explicitly
- **THEN** the build fails with EQ1007, naming both interfaces, where LINQ over one of them walked the
  other's sequence

#### Scenario: A non-generic GetEnumerator of its own

- **WHEN** `class Odd : IEnumerable<int>` yields 1 from its public `GetEnumerator()` and `"x"` from its
  explicit `IEnumerable.GetEnumerator()`
- **THEN** the build fails with EQ1007, where a `foreach` over it as `IEnumerable` walked 1 for .NET's `x`

#### Scenario: A Current of its own

- **WHEN** an enumerator's explicit `object IEnumerator.Current => "other";` stands beside its public
  `int Current`
- **THEN** the build fails with EQ1007, where a walk of it as `IEnumerable` read the public one

#### Scenario: Members that hand back the kept one's answer

- **WHEN** `IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();`,
  `IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<string>)this).GetEnumerator();` and
  `object IEnumerator.Current => Current;`
- **THEN** each is held as one with the member it hands back, and the type builds

#### Scenario: An interface that hands back the generic one's answer

- **WHEN** `interface ISeq : IEnumerable<int> { IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }` is taken by a class whose `GetEnumerator()` yields 1 and 2
- **THEN** the class builds, and a `foreach` and `Sum()` over it answer `3`, as in .NET, where the build failed with EQ1007

#### Scenario: An interface whose two enumerators disagree

- **WHEN** an interface over `IEnumerable<int>` yields 1 from `GetEnumerator()` and 9 from its `IEnumerable.GetEnumerator()`, a class takes it, and another derives from that class
- **THEN** the build fails with one EQ1007, at the first class, where a `foreach` over it as `IEnumerable` answered 1 for .NET's 9

#### Scenario: An interface that answers both

- **WHEN** an interface over `IEnumerable<int>` implements both `GetEnumerator()` and a class takes it with none of its own
- **THEN** a `foreach`, a spread and LINQ over the class walk the interface's sequence, as in .NET
