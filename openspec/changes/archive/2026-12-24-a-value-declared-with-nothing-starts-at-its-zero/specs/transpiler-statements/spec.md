# Spec delta

## MODIFIED Requirements

### Requirement: A local function's out parameter reaches its caller

A local function with an `out` or `ref` parameter SHALL take the variable its caller hands it, as a method's
and a lambda's do, and answer its own value.

#### Scenario: A measuring helper

- **WHEN** a local function `int Measure(string s, out int length)` sets `length = s.Length` and is
  called as `Measure("abc", out var n)`
- **THEN** `n` is `3`, as in .NET
