# runtime-collections Specification Delta

## ADDED Requirements

### Requirement: A collection's count is read once, where .NET reads it

`Count` read through an interface of .NET's, an index from the end included, SHALL ask the collection behind it for
its count once. A `HashSet<T>`, a `Queue<T>`, a `Stack<T>` and a `Dictionary<TKey, TValue>` built from a sequence, and a
`HashSet<T>` compared or intersected with one, SHALL ask the count of an `ICollection<T>` once, an empty one's
included, and SHALL ask none of a sequence that is no `ICollection<T>`, which they only walk, nor any other member the
collection has, a `Size` of its own among them. Such a count may be a getter of the app's, whose reads .NET runs as
many times.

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

#### Scenario: A sequence that is no collection

- **WHEN** browser-side code builds a `HashSet<int>` from an `IReadOnlyCollection<int>` of the app's that is no
  `ICollection<int>` and whose `Count` counts its reads
- **THEN** it reads none, as in .NET, where it read one
