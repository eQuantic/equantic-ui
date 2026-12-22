## ADDED Requirements

### Requirement: The shared random source crosses

`Random.Shared.NextDouble()` and `Random.Shared.Next()`, `Next(max)` and `Next(min, max)` SHALL answer a number of the
range .NET documents, from the browser's own source. A `Random` built by its constructor SHALL stay refused (EQ2004):
its sequence is .NET's. So SHALL a draw written inside an ordering's key, which the browser reads at every comparison.

#### Scenario: A number from zero up to one

- **WHEN** a component reads `Random.Shared.NextDouble()` a thousand times on both targets
- **THEN** every answer is at least 0 and below 1, and not all are equal

#### Scenario: A draw inside an ordering's key

- **WHEN** a component writes `items.OrderBy(_ => Random.Shared.Next())`
- **THEN** the build fails with EQ2004
