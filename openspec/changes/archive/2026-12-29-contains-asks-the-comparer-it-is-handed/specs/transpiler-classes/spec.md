## ADDED Requirements

### Requirement: The members of an equality comparer hold names of their own

An `Equals(T, T)` and a `GetHashCode(T)` that answer `IEqualityComparer<T>`, or the non-generic one, SHALL build, written as public
methods, as explicit members or in a base class, and SHALL hold names of their own on the twin. What the runtime asks a value for
its own equality and hash SHALL never reach them: a comparer is equal to itself alone, or by the `Equals(object)` it overrides.

#### Scenario: A comparer written as C# writes one

- **WHEN** an app declares `class Loose : IEqualityComparer<string>` with `public bool Equals(string? a, string? b)`
- **THEN** it builds, where the build refused it with EQ1007

#### Scenario: A comparer in a set

- **WHEN** browser-side code adds two `Loose` to a `HashSet<Loose>`
- **THEN** the set holds two, as in .NET
