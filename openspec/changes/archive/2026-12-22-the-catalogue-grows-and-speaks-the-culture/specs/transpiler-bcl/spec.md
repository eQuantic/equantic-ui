## ADDED Requirements

### Requirement: The shared random source crosses

`Random.Shared.NextDouble()` and `Random.Shared.Next()`, `Next(max)` and `Next(min, max)` SHALL answer a number of the
range .NET documents, from the browser's own source. A `Random` built by its constructor SHALL stay refused (EQ2004):
its sequence is .NET's.

#### Scenario: A number from zero up to one

- **WHEN** a component reads `Random.Shared.NextDouble()` a thousand times on both targets
- **THEN** every answer is at least 0 and below 1, and not all are equal
