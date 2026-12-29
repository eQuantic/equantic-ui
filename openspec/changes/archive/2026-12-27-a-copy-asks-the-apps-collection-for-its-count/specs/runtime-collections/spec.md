## MODIFIED Requirements

### Requirement: A collection's count is read once, where .NET reads it

`Count` read through an interface of .NET's, an index from the end included, SHALL ask the collection behind it for
its count once. A `HashSet<T>`, a `Queue<T>`, a `Stack<T>` and a `Dictionary<TKey, TValue>` built from a sequence, and a
`HashSet<T>` compared or intersected with one, SHALL ask the count of an `ICollection<T>` once, an empty one's
included. So SHALL a `List<T>` and a `SortedSet<T>` built from one, `AddRange`, `InsertRange`, a sorted set's `Overlaps`
and `SymmetricExceptWith`, and LINQ's `Count()` and `Any()` with no test, `ToList`, `ToArray`, `ToDictionary`, `SequenceEqual`
and an ordering's copy. They SHALL ask none of a sequence that is no `ICollection<T>`, which they only walk, and what a class
is SHALL decide it, never a member it happens to have, a `Size` or a `CopyTo` among them. `Count()` and `Any()` SHALL ask an
`ICollection` with no type argument too, and so SHALL a sorted set's `IsSupersetOf`, `IsProperSupersetOf` and, over an empty set,
`IsProperSubsetOf`. The `Count()` of a `Concat` SHALL count the elements of a projection among its first two sources without
projecting them, and count each source past those by itself, a projection run and an `ICollection<T>` asked once, as .NET does. Such a count may be a getter of the app's, whose reads .NET runs as many times. A collection held through a base type
of its elements, an `ICollection<string>` as an `IEnumerable<object>`, is asked once here, where .NET only walks it: the browser
carries no type argument to tell the two apart.

#### Scenario: A count read through an interface

- **WHEN** browser-side code reads `x.Count` and `x[^1]` over `IReadOnlyList<int> x` holding a list of the app's whose `Count`
  counts its reads
- **THEN** each reads it once, as in .NET, where each read it twice

#### Scenario: A collection built from the app's

- **WHEN** browser-side code builds a `HashSet<int>`, a `Queue<int>` and a `Stack<int>` from an `ICollection<int>` of the app's
  whose `Count` counts its reads
- **THEN** each reads it once, as in .NET, where each read it twice

#### Scenario: An empty collection of the app's

- **WHEN** browser-side code builds a `Queue<int>` from an empty `ICollection<int>` of the app's whose `Count` counts its reads
- **THEN** it reads it once, as in .NET, where it read none

#### Scenario: Three sequences in one

- **WHEN** browser-side code counts `a.Concat(b).Concat(list.Select(f))`, and `list.Select(f).Concat(a).Concat(b)`
- **THEN** the first runs `f` once an element of `list` and the second runs it for none, as in .NET

#### Scenario: A sequence that is no collection

- **WHEN** browser-side code builds a `HashSet<int>` from an `IReadOnlyCollection<int>` of the app's that is no
  `ICollection<int>` and whose `Count` counts its reads
- **THEN** it reads none, as in .NET, where it read one

#### Scenario: A copy and a count of the app's

- **WHEN** browser-side code writes `new List<int>(x)`, `list.AddRange(x)`, `x.Count()`, `x.Any()` and `x.ToList()` over an
  `ICollection<int>` of the app's whose `Count` counts its reads
- **THEN** each reads it once, as in .NET, where each read none, and `x.Count(item => item > 1)` and `x.Where(…)` read none

#### Scenario: A sequence with a Size of its own

- **WHEN** browser-side code writes `x.Count()`, `x.Any()` and `x.ToList()` over an `IEnumerable<int>` of the app's that is no
  collection and has a `Size`
- **THEN** each walks it, as in .NET, where each took the `Size` for its count
