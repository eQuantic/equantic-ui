## ADDED Requirements

### Requirement: A dictionary's members over a pair hold names of their own

The `Add` and the `Remove` that `ICollection<KeyValuePair<K, V>>` declares SHALL hold names of their own on the twin of a class that
is an `IDictionary<K, V>`, public or explicit, apart from the `Add` and the `Remove` over a key, so the class builds and each call
reaches the member C# binds.

#### Scenario: A class that implements IDictionary whole

- **WHEN** `class Both : IDictionary<string, int>` declares `Add(string, int)`, `Add(KeyValuePair<string, int>)`, `Remove(string)` and
  `Remove(KeyValuePair<string, int>)`, and each is called through `IDictionary<string, int>`
- **THEN** the build succeeds and each call reaches its own member, as in .NET, where the build failed with EQ1007

#### Scenario: A pair added through ICollection

- **WHEN** `ICollection<KeyValuePair<string, int>> pairs = both; pairs.Add(new("a", 1));` runs
- **THEN** `Add(KeyValuePair<string, int>)` runs, as in .NET
